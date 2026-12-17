using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Going to an act, the transition between areas, menu navigation and the quest tracker line.
/// </summary>
public class ActSelectTests
{
    private readonly List<Object> created = new List<Object>();
    private string savedBeforeTest;

    [SetUp]
    public void SetUp()
    {
        savedBeforeTest = PlayerPrefs.GetString(SaveGame.PrefsKey, null);
        ResetGame();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Object asset in created)
        {
            Object.DestroyImmediate(asset);
        }
        created.Clear();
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
    public void Begin_StartsTheActWithItsOwnStateOnly()
    {
        Item scanner = Track(ScriptableObject.CreateInstance<Item>());
        CharacterProfile banana = Track(ScriptableObject.CreateInstance<CharacterProfile>());
        Quest old = Track(ScriptableObject.CreateInstance<Quest>());

        // Whatever was going on before.
        GameFlags.Set("kid_intro_done");
        QuestManager.StartQuest(old, false);
        PlayerController.SetOutfit(PlayerOutfit.Default);
        PlayerInventory.Restore(new Item[0], 99);

        ActList.Act act = new ActList.Act
        {
            title = "Act 2", scene = "Somewhere", flags = new List<string> { "act2_started" },
            items = new List<Item> { scanner }, money = 5, party = new List<CharacterProfile> { banana },
            setOutfit = true, outfit = PlayerOutfit.Scuba
        };
        ActSelect.Begin(act, false);

        Assert.IsFalse(GameFlags.IsSet("kid_intro_done"), "Flags from before are gone.");
        Assert.IsTrue(GameFlags.IsSet("act2_started"));
        Assert.AreEqual(QuestState.NotStarted, QuestManager.GetState(old));
        CollectionAssert.AreEqual(new[] { scanner }, PlayerInventory.CarriedItems.ToArray());
        Assert.AreEqual(5, PlayerInventory.CarriedMoney);
        CollectionAssert.AreEqual(new[] { banana }, PartyManager.Members.ToArray());
        Assert.AreEqual(PlayerOutfit.Scuba, PlayerController.CarriedOutfit);
    }

    [Test]
    public void Begin_WithAnEmptyAct_LeavesTheScenesToDecide()
    {
        PlayerController.SetOutfit(PlayerOutfit.Default);
        GameFlags.Set("changed_clothes");

        ActSelect.Begin(new ActList.Act { title = "Act 1", scene = "MC Bedroom" }, false);

        Assert.IsNull(PlayerController.CarriedOutfit, "The bedroom's pajamas, not the outfit from before.");
        Assert.IsFalse(GameFlags.IsSet("changed_clothes"));
        Assert.IsEmpty(PartyManager.Members.ToArray());
    }

    [Test]
    public void ActList_HasThePrologueAndAct1_InTheBuild()
    {
        ActList list = ActList.Load();
        Assert.IsNotNull(list, "Assets/Resources/Acts.asset");
        string[] scenes = EditorBuildSettings.scenes.Where(a => a.enabled).Select(a => System.IO.Path.GetFileNameWithoutExtension(a.path)).ToArray();

        Assert.AreEqual(new[] { "Underwhere Train", "MC Bedroom" }, list.acts.Select(a => a.scene).ToArray());
        foreach (ActList.Act act in list.acts)
        {
            CollectionAssert.Contains(scenes, act.scene);
            Assert.IsNotEmpty(act.buttonName);
            Assert.IsNotEmpty(act.title);
        }
    }

    [Test]
    public void Question_AsksForEachAct_ThenConfirms()
    {
        ActList list = Track(ScriptableObject.CreateInstance<ActList>());
        list.acts.Add(new ActList.Act { buttonName = "Prologue", title = "Prologue: the train", scene = "Underwhere Train" });
        list.acts.Add(new ActList.Act { buttonName = "Act 1", title = "Act 1: Bald & Beautiful", scene = "MC Bedroom" });

        DialogueOptions question = Track(ActSelect.Create(list.acts));
        Assert.AreEqual(new[] { "Prologue", "Act 1" }, question.optionsInfo.Select(a => a.buttonName).ToArray());

        DialogueBase confirm = Track(question.optionsInfo[1].nextDialogue);
        Assert.AreEqual("Go to Act 1: Bald & Beautiful?", confirm.dialogueInfo[0].text);
        Assert.AreEqual(new[] { "Yes", "No" }, ((DialogueOptions)confirm).optionsInfo.Select(a => a.buttonName).ToArray());
    }

    [Test]
    public void FirstScreen_OffersActs_WithAndWithoutASave()
    {
        DialogueOptions withSave = Track(ContinuePrompt.Create(() => { }, () => { }, () => { }));
        Assert.AreEqual(new[] { "Continue", "New game", "Acts" }, withSave.optionsInfo.Select(a => a.buttonName).ToArray());

        DialogueOptions withoutSave = Track(ContinuePrompt.CreateWithoutSave(() => { }, () => { }));
        Assert.AreEqual(new[] { "New game", "Acts" }, withoutSave.optionsInfo.Select(a => a.buttonName).ToArray());
    }

    [Test]
    public void Transition_DarkensInEvenSteps_AndThePixelsDouble()
    {
        ScreenTransition.GetStep(0, 4, out float darkness, out int size);
        Assert.AreEqual(0f, darkness);
        Assert.AreEqual(1, size);

        ScreenTransition.GetStep(2, 4, out darkness, out size);
        Assert.AreEqual(0.5f, darkness);
        Assert.AreEqual(4, size);

        ScreenTransition.GetStep(4, 4, out darkness, out size);
        Assert.AreEqual(1f, darkness);
        Assert.AreEqual(16, size);
    }

    [Test]
    public void Transition_PixelsAlwaysFitTheGrid()
    {
        Assert.AreEqual(16, ScreenTransition.FitPixelSize(16, 256, 224, 32));
        Assert.AreEqual(8, ScreenTransition.FitPixelSize(16, 256, 200, 32), "200 / 16 isn't whole, 200 / 8 is.");
        Assert.AreEqual(1, ScreenTransition.FitPixelSize(0, 256, 224, 32));
    }

    [Test]
    public void MenuCursor_MovesOncePerPush()
    {
        Vector2 previous = Vector2.zero;
        Assert.AreEqual(Vector2.right, PlayerController.NavigationStep(new Vector2(1f, 0.2f), ref previous));
        Assert.AreEqual(Vector2.zero, PlayerController.NavigationStep(new Vector2(1f, 0.2f), ref previous), "Holding doesn't repeat.");
        Assert.AreEqual(Vector2.zero, PlayerController.NavigationStep(Vector2.zero, ref previous));
        Assert.AreEqual(Vector2.down, PlayerController.NavigationStep(new Vector2(0.1f, -0.9f), ref previous));
        Assert.AreEqual(Vector2.zero, PlayerController.NavigationStep(new Vector2(0.2f, 0.2f), ref previous), "A light touch does nothing.");
    }

    [Test]
    public void TrackerLine_ShowsTheStepToDoNow()
    {
        Quest quest = Track(ScriptableObject.CreateInstance<Quest>());
        typeof(Quest).GetField("name", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(quest, "Missing Underwear");
        typeof(Quest).GetField("objectives", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(quest, new List<QuestObjective>
        {
            new QuestObjective { type = QuestObjectiveType.Custom, target = "dad", description = "Visit Dad at work" },
            new QuestObjective { type = QuestObjectiveType.Custom, target = "ask", description = "Ask around" }
        });
        QuestManager.StartQuest(quest, false);
        QuestProgress progress = QuestManager.GetProgress(quest);

        Assert.AreEqual("Visit Dad at work", QuestUI.CurrentStep(progress));
        string line = QuestUI.BuildTrackerLine(progress, "New quest:", Color.yellow, Color.white);
        StringAssert.Contains("New quest:", line);
        StringAssert.Contains("Visit Dad at work", line);

        QuestManager.AdvanceObjective(quest, "dad");
        Assert.AreEqual("Ask around", QuestUI.CurrentStep(progress));
    }

    [Test]
    public void BuildLabel_ShowsCommitAndDate()
    {
        System.DateTime date = new System.DateTime(2026, 12, 17);
        Assert.AreEqual("ec67d61 2026-12-17", WebBuild.BuildLabel("ec67d61", false, date));
        Assert.AreEqual("ec67d61+ 2026-12-17", WebBuild.BuildLabel("ec67d61", true, date), "Built with changes that aren't committed.");
        Assert.AreEqual("dev 2026-12-17", WebBuild.BuildLabel(null, false, date));
    }

    [Test]
    public void Options_StayInOneRow_AndFitTheBox()
    {
        for (int count = 1; count <= DialogueOptions.MaxOptions; count++)
        {
            Vector2 last = DialogueManager.OptionSlot(count - 1, count);
            Assert.LessOrEqual(last.x + last.y / 2f, 200f, count + " options fit the 200 wide options area.");
        }
        Assert.AreEqual(DialogueManager.OptionSlot(1, 3).x - DialogueManager.OptionSlot(0, 3).x, 62f, 0.01f);
    }

    [Test]
    public void Camera_SnapsToWholePixels()
    {
        Vector3 snapped = PixelSnapCamera.Snap(new Vector3(1.01f, -2.49f, -10f), 32f);
        Assert.AreEqual(32f / 32f, snapped.x, 0.0001f);
        Assert.AreEqual(-80f / 32f, snapped.y, 0.0001f);
        Assert.AreEqual(-10f, snapped.z, "Depth stays.");
        Assert.AreEqual(0f, snapped.x * 32f - Mathf.Round(snapped.x * 32f), 0.0001f);
    }

    private T Track<T>(T a_asset) where T : Object
    {
        created.Add(a_asset);
        return a_asset;
    }

    private static void ResetGame()
    {
        GameFlags.ClearAll();
        QuestManager.ResetAll();
        PartyManager.ResetAll();
        PlayerInventory.ResetAll();
        PlayerController.ResetOutfit();
        SaveGame.AutosaveBlocked = false;
    }
}
