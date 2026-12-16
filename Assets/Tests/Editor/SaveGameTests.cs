using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class SaveGameTests
{
    private readonly List<Object> createdObjects = new List<Object>();
    private SaveCatalog catalog;
    private string savedBeforeTest;

    [SetUp]
    public void SetUp()
    {
        ResetGame();
        catalog = Track(ScriptableObject.CreateInstance<SaveCatalog>());
        catalog.SetEntries(new List<SaveCatalog.Entry>());

        // Don't lose a save made while playing in the editor.
        savedBeforeTest = PlayerPrefs.GetString(SaveGame.PrefsKey, null);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Object createdObject in createdObjects)
        {
            Object.DestroyImmediate(createdObject);
        }
        createdObjects.Clear();
        ResetGame();

        if (savedBeforeTest != null)
        {
            PlayerPrefs.SetString(SaveGame.PrefsKey, savedBeforeTest);
        }
        else
        {
            PlayerPrefs.DeleteKey(SaveGame.PrefsKey);
        }
    }

    [Test]
    public void SaveAndRestore_BringsBackFlagsQuestsPartyAndInventory()
    {
        Item liquor = Add(CreateItem("Liquor"));
        Item scanner = Add(CreateItem("Sewer Scanner"));
        CharacterProfile banana = Add(CreateCharacter("Banana"));
        CharacterProfile dad = Add(CreateCharacter("Dad"));
        Quest wakeUp = Add(CreateQuest(new QuestObjective { type = QuestObjectiveType.Custom, target = "stretch", requiredAmount = 3 },
                                       new QuestObjective { type = QuestObjectiveType.Custom, target = "brush" }));
        Quest finished = Add(CreateQuest(new QuestObjective { type = QuestObjectiveType.Custom, target = "done" }));

        GameFlags.Set("met_dad");
        GameFlags.Set("door_unlocked");
        QuestManager.StartQuest(wakeUp, false);
        QuestManager.AdvanceObjective(wakeUp, "stretch", 2);
        QuestManager.CompleteQuest(finished, false);
        PartyManager.Join(banana, false);
        PartyManager.Join(dad, false);
        PartyManager.Leave(dad, false);
        PlayerInventory.Restore(new[] { liquor, liquor, scanner }, 42);

        string json = SaveGame.ToJson(SaveGame.Capture(catalog));
        ResetGame();
        Assert.IsFalse(GameFlags.IsSet("met_dad"), "The reset worked.");

        SaveGame.Apply(SaveGame.FromJson(json), catalog);

        Assert.IsTrue(GameFlags.IsSet("met_dad"));
        Assert.IsTrue(GameFlags.IsSet("door_unlocked"));

        Assert.AreEqual(QuestState.Active, QuestManager.GetState(wakeUp));
        Assert.AreEqual(2, QuestManager.GetProgress(wakeUp).GetProgress(0));
        Assert.AreEqual(0, QuestManager.GetProgress(wakeUp).GetProgress(1));
        Assert.AreEqual(QuestState.Completed, QuestManager.GetState(finished));
        Assert.AreEqual(new[] { wakeUp, finished }, ToQuests(QuestManager.Quests), "The quest log keeps its order.");

        CollectionAssert.AreEqual(new[] { banana }, PartyManager.Members);
        CollectionAssert.Contains(new List<CharacterProfile>(PartyManager.JoinedBefore), dad, "Dad left, but doesn't join again as a starting member.");

        CollectionAssert.AreEqual(new[] { liquor, liquor, scanner }, PlayerInventory.CarriedItems);
        Assert.AreEqual(42, PlayerInventory.CarriedMoney);
    }

    [Test]
    public void RestoredQuest_KeepsProgressing()
    {
        Quest quest = Add(CreateQuest(new QuestObjective { type = QuestObjectiveType.Custom, target = "step", requiredAmount = 2 }));
        QuestManager.StartQuest(quest, false);
        QuestManager.AdvanceObjective(quest, "step");

        SaveData data = SaveGame.Capture(catalog);
        ResetGame();
        SaveGame.Apply(data, catalog);

        QuestManager.AdvanceObjective(quest, "step");
        Assert.AreEqual(QuestState.Completed, QuestManager.GetState(quest));
    }

    [Test]
    public void Save_KeepsThePlayersSceneSpotAndOutfit()
    {
        PlayerController player = Track(new GameObject("Player")).AddComponent<PlayerController>();
        player.transform.position = new Vector3(1.5f, -2f, 0f);
        player.currentOutfit = PlayerOutfit.Pajama;

        SaveData data = SaveGame.FromJson(SaveGame.ToJson(SaveGame.Capture(catalog)));

        Assert.IsTrue(data.hasPosition);
        Assert.AreEqual(new Vector2(1.5f, -2f), data.position);
        Assert.AreEqual(PlayerOutfit.Pajama, data.outfit);
        Assert.AreEqual(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, data.scene);
    }

    [Test]
    public void SaveHasAndDelete_UsePlayerPrefs()
    {
        Track(new GameObject("Player")).AddComponent<PlayerController>();
        GameFlags.Set("saved");

        Assert.IsTrue(SaveGame.Save());
        Assert.IsTrue(SaveGame.HasSave);
        CollectionAssert.Contains(SaveGame.Load().flags, "saved");

        SaveGame.Delete();
        Assert.IsFalse(SaveGame.HasSave);
        Assert.IsNull(SaveGame.Load());
    }

    [Test]
    public void Save_DoesNothingWhileBlocked()
    {
        Track(new GameObject("Player")).AddComponent<PlayerController>();
        SaveGame.Delete();
        SaveGame.AutosaveBlocked = true;

        Assert.IsFalse(SaveGame.Save());
        Assert.IsFalse(SaveGame.HasSave);
    }

    [Test]
    public void AssetsMissingFromTheCatalog_AreSkipped()
    {
        Item known = Add(CreateItem("Known"));
        Item unknown = CreateItem("Unknown");
        Assert.IsNull(catalog.GetKey(unknown));
        PlayerInventory.Restore(new[] { known, unknown }, 0);

        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        SaveData data = SaveGame.Capture(catalog);
        data.items.Add("not-a-key");
        ResetGame();
        SaveGame.Apply(data, catalog);
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;

        CollectionAssert.AreEqual(new[] { known }, PlayerInventory.CarriedItems);
    }

    [Test]
    public void FromJson_ReturnsNullForSomethingElse()
    {
        Assert.IsNull(SaveGame.FromJson(""));
        Assert.IsNull(SaveGame.FromJson(null));
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        Assert.IsNull(SaveGame.FromJson("{ not json"));
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
    }

    [Test]
    public void Inventory_CarriesOverToTheNextScene()
    {
        Item liquor = CreateItem("Liquor");
        PlayerInventory first = Track(new GameObject("Player")).AddComponent<PlayerInventory>();
        CallAwake(first);
        first.TryAddItem(liquor);
        first.AddMoney(15);

        // The next scene's player starts with nothing in the inspector.
        PlayerInventory next = Track(new GameObject("Player")).AddComponent<PlayerInventory>();
        CallAwake(next);

        Assert.IsTrue(next.HasItem(liquor));
        Assert.AreEqual(15, next.Money);
    }

    [Test]
    public void FirstInventory_StartsWithItsInspectorItems()
    {
        Item gift = CreateItem("Gift");
        PlayerInventory first = Track(new GameObject("Player")).AddComponent<PlayerInventory>();
        SetField(first, "inventoryItems", new List<Item> { gift });
        SetField(first, "money", 7);
        CallAwake(first);

        CollectionAssert.AreEqual(new[] { gift }, PlayerInventory.CarriedItems);
        Assert.AreEqual(7, PlayerInventory.CarriedMoney);
    }

    [Test]
    public void ContinuePrompt_OffersContinueAndNewGame()
    {
        bool picked = false;
        DialogueOptions prompt = Track(ContinuePrompt.Create(() => picked = true, () => { }));

        Assert.AreEqual(2, prompt.optionsInfo.Length);
        Assert.AreEqual(ContinuePrompt.ContinueOption, prompt.optionsInfo[0].buttonName);
        Assert.AreEqual(ContinuePrompt.NewGameOption, prompt.optionsInfo[1].buttonName);
        Assert.AreEqual(ContinuePrompt.Question, prompt.dialogueInfo[0].text);

        prompt.optionsInfo[0].buttonEvent.Invoke();
        Assert.IsTrue(picked);
    }

    [Test]
    public void Catalog_FindsAssetsByKeyAndKeysByAsset()
    {
        Item liquor = Add(CreateItem("Liquor"));
        string key = catalog.GetKey(liquor);

        Assert.IsNotNull(key);
        Assert.AreSame(liquor, catalog.Find<Item>(key));
        Assert.IsNull(catalog.Find<Quest>(key), "Wrong type.");
        Assert.IsNull(catalog.Find<Item>("missing"));
    }

    private static void ResetGame()
    {
        GameFlags.ClearAll();
        QuestManager.ResetAll();
        PartyManager.ResetAll();
        PlayerInventory.ResetAll();
        SaveGame.AutosaveBlocked = false;
    }

    // Put an asset in the test catalog.
    private T Add<T>(T a_asset) where T : ScriptableObject
    {
        List<SaveCatalog.Entry> entries = new List<SaveCatalog.Entry>(catalog.Entries);
        entries.Add(new SaveCatalog.Entry { key = "key-" + entries.Count, asset = a_asset });
        catalog.SetEntries(entries);
        return a_asset;
    }

    private Item CreateItem(string a_name)
    {
        Item item = Track(ScriptableObject.CreateInstance<Item>());
        item.name = a_name;
        return item;
    }

    private CharacterProfile CreateCharacter(string a_name)
    {
        CharacterProfile character = Track(ScriptableObject.CreateInstance<CharacterProfile>());
        character.name = a_name;
        character.characterName = a_name;
        return character;
    }

    private int questCount = 0;

    private Quest CreateQuest(params QuestObjective[] a_objectives)
    {
        Quest quest = Track(ScriptableObject.CreateInstance<Quest>());
        quest.name = "Quest " + questCount++;
        SetField(quest, "requiresTurnIn", false);
        SetField(quest, "objectives", new List<QuestObjective>(a_objectives));
        return quest;
    }

    private static Quest[] ToQuests(IReadOnlyList<QuestProgress> a_progress)
    {
        Quest[] quests = new Quest[a_progress.Count];
        for (int i = 0; i < quests.Length; i++)
        {
            quests[i] = a_progress[i].Quest;
        }
        return quests;
    }

    private static void CallAwake(PlayerInventory a_inventory)
    {
        typeof(PlayerInventory).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(a_inventory, null);
    }

    private T Track<T>(T a_object) where T : Object
    {
        createdObjects.Add(a_object);
        return a_object;
    }

    private static void SetField(object a_target, string a_field, object a_value)
    {
        FieldInfo field = null;
        for (System.Type type = a_target.GetType(); field == null && type != null; type = type.BaseType)
        {
            field = type.GetField(a_field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }
        Assert.IsNotNull(field, "Missing field " + a_field);
        field.SetValue(a_target, a_value);
    }
}
