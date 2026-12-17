using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Act 1 after the house: Schleep Studios, the Banana, MBK's house and the end of the demo.
/// Checks the story data is wired as the script says.
/// </summary>
public class Act1Round2Tests
{
    private const string Dialogues = "Assets/Dialogues/Act1/";

    [SetUp]
    public void SetUp()
    {
        Reset();
    }

    [TearDown]
    public void TearDown()
    {
        Reset();
    }

    private static void Reset()
    {
        GameFlags.ClearAll();
        QuestManager.ResetAll();
        PartyManager.ResetAll();
        PlayerInventory.ResetAll();
        PlayerController.ResetOutfit();
    }

    private static T Load<T>(string a_path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(a_path);
        Assert.IsNotNull(asset, a_path);
        return asset;
    }

    [Test]
    public void Dad_GivesCash_StartsPrayToBanana_AndRemembersIt()
    {
        DialogueTimeline talk = Load<DialogueTimeline>(Dialogues + "Studio/Dad Office Talk.asset");
        Assert.AreEqual("Son!", talk.dialogueInfo.First().text);
        Assert.AreEqual(7, talk.dialogueInfo.Length);
        Assert.IsTrue(talk.dialogueInfo[5].commands.Any(a => a.type == DialogueCommandType.GiveMoney && a.amount > 0));
        DialogueBase.Info last = talk.dialogueInfo.Last();
        Assert.IsTrue(last.commands.Any(a => a.type == DialogueCommandType.SetFlag && a.key == "dad_office_talked"));
        Assert.IsTrue(last.commands.Any(a => a.type == DialogueCommandType.StartQuest && a.quest != null && a.quest.Title == "Pray to Banana"));

        DialogueOptions later = Load<DialogueOptions>(Dialogues + "Studio/Dad Office.asset");
        Assert.AreEqual("(His head seems to be on fire. Tell him?)", later.dialogueInfo.Last().text);
        Assert.AreEqual("Oh. Thanks.", later.optionsInfo[0].nextDialogue.dialogueInfo.Single().text);
    }

    [Test]
    public void Banana_TipTakesTheCash_PlaysTheSax_AndBlesses()
    {
        DialogueOptions banana = Load<DialogueOptions>(Dialogues + "Studio/Banana.asset");
        DialogueBase yes = banana.optionsInfo[0].nextDialogue;
        Assert.IsTrue(yes.dialogueInfo[0].commands.Any(a => a.type == DialogueCommandType.TakeMoney));
        Assert.IsTrue(yes.dialogueInfo[0].commands.Any(a => a.type == DialogueCommandType.PlaySound && a.sound != null));
        Assert.IsTrue(yes.dialogueInfo.Last().commands.Any(a => a.type == DialogueCommandType.SetFlag && a.key == "banana_blessed"));
        Assert.AreEqual("(You feel bad by doing so.)", banana.optionsInfo[1].nextDialogue.dialogueInfo.Last().text);
    }

    [Test]
    public void PrayToBanana_CompletesWithTheBlessing()
    {
        Quest pray = Load<Quest>("Assets/Quests/Pray to Banana.asset");
        QuestManager.StartQuest(pray, false);
        Assert.AreEqual(QuestState.Active, QuestManager.GetState(pray));
        GameFlags.Set("banana_blessed");
        Assert.AreEqual(QuestState.Completed, QuestManager.GetState(pray));
        Assert.AreEqual("Completed 'Pray to Banana' Quest.", pray.CompleteDialogue.dialogueInfo.Single().text);
    }

    [Test]
    public void MissingUnderwear_FollowsTheStory()
    {
        Quest missing = Load<Quest>("Assets/Quests/Missing Underwear.asset");
        QuestManager.StartQuest(missing, false);
        QuestProgress progress = QuestManager.GetProgress(missing);
        StringAssert.Contains("Schleep Studios", QuestUI.CurrentStep(progress));
        GameFlags.Set("dad_office_talked");
        StringAssert.Contains("Banana", QuestUI.CurrentStep(progress), "The same step as Pray to Banana, so the tracker agrees.");
        GameFlags.Set("banana_blessed");
        StringAssert.Contains("Shoenice", QuestUI.CurrentStep(progress));
        GameFlags.Set("scanner_obtained");
        StringAssert.Contains("sewers", QuestUI.CurrentStep(progress));
    }

    [Test]
    public void Pillow_GivesTheScanner_AndMbkGoesHome()
    {
        DialogueOptions pillow = Load<DialogueOptions>(Dialogues + "MBK Room/Pillow.asset");
        Assert.AreEqual("(Take it?)", pillow.dialogueInfo.Last().text);
        DialogueBase yes = pillow.optionsInfo[0].nextDialogue;
        Assert.AreEqual("(Received the Sewer Scanner).", yes.dialogueInfo[0].text);
        Assert.IsTrue(yes.dialogueInfo[0].commands.Any(a => a.type == DialogueCommandType.GiveItem && a.item != null && a.item.DisplayName == "Sewer Scanner"));
        DialogueBase.Info last = yes.dialogueInfo.Last();
        Assert.IsTrue(last.commands.Any(a => a.type == DialogueCommandType.LeaveParty && a.character != null));
        Assert.IsTrue(last.commands.Any(a => a.type == DialogueCommandType.SetFlag && a.key == "scanner_obtained"));
        Assert.AreEqual("C'mon ... just take it ...", pillow.optionsInfo[1].nextDialogue.dialogueInfo.Single().text);
    }

    [Test]
    public void Mbk_JoinsOutsideTheStudio()
    {
        DialogueTimeline joins = Load<DialogueTimeline>(Dialogues + "City/MBK Joins.asset");
        Assert.AreEqual("Hey man ...", joins.dialogueInfo.First().text);
        Assert.IsTrue(joins.dialogueInfo.Last().commands.Any(a => a.type == DialogueCommandType.JoinParty && a.character != null));
    }

    [Test]
    public void Sumo_EndsTheDemo_OnlyWithTheScanner()
    {
        DialogueEvent end = Load<DialogueEvent>(Dialogues + "City/Sumo End.asset");
        Assert.AreEqual("(The Sumo Wrestler had a menacing look to it.)", end.dialogueInfo.Single().text);
        Assert.AreEqual("EndDemo", end.dialogueEvents.Single().myEvent.GetPersistentMethodName(0));
        Assert.IsEmpty(Load<DialogueBase>(Dialogues + "City/Sumo.asset").dialogueInfo.Single().commands);
    }

    [Test]
    public void Checkpoints_StartWhereTheyShould()
    {
        ActList checkpoints = ActList.LoadCheckpoints();
        Assert.IsNotNull(checkpoints);
        string[] scenes = EditorBuildSettings.scenes.Where(a => a.enabled).Select(a => System.IO.Path.GetFileNameWithoutExtension(a.path)).ToArray();
        foreach (ActList.Act checkpoint in checkpoints.acts)
        {
            CollectionAssert.Contains(scenes, checkpoint.scene, checkpoint.title);
        }

        ActList.Act banana = checkpoints.acts.First(a => a.scene == "Banana Room");
        ActSelect.Begin(banana, false);
        Assert.IsTrue(GameFlags.IsSet("dad_office_talked"));
        Assert.AreEqual(QuestState.Active, QuestManager.GetState(banana.quests.First(a => a.Title == "Pray to Banana")));
        Assert.Greater(PlayerInventory.CarriedMoney, 0, "Dad's cash for the tip.");

        ActList.Act mbkHouse = checkpoints.acts.First(a => a.arrival == "FromMBKHouse");
        ActSelect.Begin(mbkHouse, false);
        Assert.AreEqual(1, PartyManager.Members.Count, "MBK walks along.");
        Assert.AreEqual(QuestState.Completed, QuestManager.GetState(mbkHouse.quests.First(a => a.Title == "Pray to Banana")));
    }
}
