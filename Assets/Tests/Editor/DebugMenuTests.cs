using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// The debug menu's actions and the little bits of logic behind opening it.
/// </summary>
public class DebugMenuTests
{
    private readonly List<Object> created = new List<Object>();

    [SetUp]
    public void SetUp()
    {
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
    }

    [Test]
    public void Flags_ListsTheCatalogAndWhatIsSet_AndToggles()
    {
        GameFlags.Set("met_dad");
        List<string> flags = DebugActions.KnownFlags(new[] { "used_toilet", "changed_clothes" });
        Assert.AreEqual(new[] { "changed_clothes", "met_dad", "used_toilet" }, flags.ToArray());

        DebugActions.ToggleFlag("used_toilet");
        Assert.IsTrue(GameFlags.IsSet("used_toilet"));
        DebugActions.ToggleFlag("used_toilet");
        Assert.IsFalse(GameFlags.IsSet("used_toilet"));
    }

    [Test]
    public void Quest_StartsAdvancesCompletesAndResets()
    {
        Quest quest = Track(ScriptableObject.CreateInstance<Quest>());
        SetField(quest, "objectives", new List<QuestObjective>
        {
            new QuestObjective { type = QuestObjectiveType.Custom, target = "a" },
            new QuestObjective { type = QuestObjectiveType.Flag, target = "b_done" },
            new QuestObjective { type = QuestObjectiveType.Custom, target = "c" }
        });

        DebugActions.AdvanceQuest(quest);
        Assert.AreEqual(QuestState.Active, QuestManager.GetState(quest), "Advancing starts it first.");
        Assert.IsTrue(QuestManager.GetProgress(quest).IsObjectiveComplete(0));

        DebugActions.AdvanceQuest(quest);
        Assert.IsTrue(GameFlags.IsSet("b_done"), "A flag step is done by setting its flag.");

        DebugActions.CompleteQuest(quest);
        Assert.AreEqual(QuestState.Completed, QuestManager.GetState(quest));

        DebugActions.ResetQuest(quest);
        Assert.AreEqual(QuestState.NotStarted, QuestManager.GetState(quest));
        Assert.IsEmpty(QuestManager.Quests.ToArray());

        DebugActions.StartQuest(quest);
        Assert.AreEqual(QuestState.Active, QuestManager.GetState(quest));
    }

    [Test]
    public void Party_TogglesAMember()
    {
        CharacterProfile banana = Track(ScriptableObject.CreateInstance<CharacterProfile>());
        DebugActions.ToggleParty(banana);
        Assert.IsTrue(PartyManager.IsInParty(banana));
        DebugActions.ToggleParty(banana);
        Assert.IsFalse(PartyManager.IsInParty(banana));
    }

    [Test]
    public void Outfit_SwitchesBetweenPajamasAndDayClothes()
    {
        Assert.AreEqual(PlayerOutfit.Default, DebugActions.NextOutfit(PlayerOutfit.Pajama));
        Assert.AreEqual(PlayerOutfit.Pajama, DebugActions.NextOutfit(PlayerOutfit.Default));
    }

    [Test]
    public void Speeds_GoRoundAndToggle()
    {
        Assert.AreEqual(2f, DebugActions.NextGameSpeed(1f));
        Assert.AreEqual(4f, DebugActions.NextGameSpeed(2f));
        Assert.AreEqual(1f, DebugActions.NextGameSpeed(4f));
        Assert.AreEqual(1f, DebugActions.NextGameSpeed(0.5f), "Anything else goes back to 1x.");

        DebugActions.SetFastText(true);
        Assert.IsTrue(DebugActions.FastText);
        DebugActions.SetFastWalk(true);
        Assert.IsTrue(DebugActions.FastWalk);
        DebugActions.SetMuted(true);
        Assert.IsTrue(DebugActions.Muted);

        DebugActions.ResetAll();
        Assert.IsFalse(DebugActions.FastText);
        Assert.IsFalse(DebugActions.FastWalk);
        Assert.IsFalse(DebugActions.Muted);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [Test]
    public void RestartAct_FindsTheActOfAScene()
    {
        List<ActList.Act> acts = new List<ActList.Act>
        {
            new ActList.Act { scene = "Underwhere Train" },
            new ActList.Act { scene = "MC Bedroom" }
        };
        List<string> build = new List<string> { "Underwhere Train", "MC Bedroom", "MC Livingroom", "City" };

        Assert.AreSame(acts[0], DebugActions.ActOfScene(acts, build, "Underwhere Train"));
        Assert.AreSame(acts[1], DebugActions.ActOfScene(acts, build, "City"));
        Assert.IsNull(DebugActions.ActOfScene(acts, build, "Not in the build"));
    }

    [Test]
    public void Opening_OnlyWithDebug1InTheAddress_OrFiveQuickTaps()
    {
        Assert.IsTrue(DebugMenu.AskedInUrl("https://armin-rkb.github.io/TAPESBOUND/?debug=1"));
        Assert.IsTrue(DebugMenu.AskedInUrl("http://localhost:8090/?a=2&debug=1#x"));
        Assert.IsFalse(DebugMenu.AskedInUrl("https://armin-rkb.github.io/TAPESBOUND/"));
        Assert.IsFalse(DebugMenu.AskedInUrl("https://example.com/?debug=10"));

        List<float> taps = new List<float>();
        for (int i = 0; i < 4; i++)
        {
            Assert.IsFalse(DebugMenu.CountTap(taps, i * 0.3f));
        }
        Assert.IsTrue(DebugMenu.CountTap(taps, 1.3f), "The fifth quick tap opens it.");

        taps.Clear();
        for (int i = 0; i < 5; i++)
        {
            Assert.IsFalse(DebugMenu.CountTap(taps, i * 1.5f), "Slow taps never open it.");
        }
    }

    [Test]
    public void Catalog_FindsFlagsInDialogueQuestsScenesAndTimelines()
    {
        string text = string.Join("\n",
            "  - type: 1",
            "    flag: changed_clothes",
            "  onceFlag: ''",
            "      - type: 8",
            "        item: {fileID: 0}",
            "        quest: {fileID: 0}",
            "        key: used_toilet",
            "    type: 2",
            "    target: met_banana",
            "          m_MethodName: SetFlag",
            "          m_Mode: 5",
            "          m_Arguments:",
            "            m_StringArgument: kid_intro_done");
        CollectionAssert.AreEquivalent(new[] { "changed_clothes", "used_toilet", "met_banana", "kid_intro_done" }, DebugCatalogBuilder.ExtractFlags(text).Distinct().ToArray());
    }

    private T Track<T>(T a_asset) where T : Object
    {
        created.Add(a_asset);
        return a_asset;
    }

    private static void SetField(object a_target, string a_field, object a_value)
    {
        a_target.GetType().GetField(a_field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(a_target, a_value);
    }

    private static void ResetGame()
    {
        GameFlags.ClearAll();
        QuestManager.ResetAll();
        PartyManager.ResetAll();
        DebugActions.ResetAll();
    }
}
