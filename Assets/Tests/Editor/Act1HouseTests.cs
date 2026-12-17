using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Act 1, the house: the new commands and helpers, and the story data they are wired up with.
/// </summary>
public class Act1HouseTests
{
    private const string Dialogues = "Assets/Dialogues/Act1/";

    [SetUp]
    public void SetUp()
    {
        GameFlags.ClearAll();
        PlayerController.ResetOutfit();
    }

    [TearDown]
    public void TearDown()
    {
        GameFlags.ClearAll();
        PlayerController.ResetOutfit();
    }

    [Test]
    public void SetOutfit_IsWornInTheNextScenes_UntilANewGame()
    {
        Assert.IsNull(PlayerController.CarriedOutfit, "Every scene starts with its own outfit.");

        new DialogueCommand { type = DialogueCommandType.SetOutfit, outfit = PlayerOutfit.Default }.Execute();
        Assert.AreEqual(PlayerOutfit.Default, PlayerController.CarriedOutfit);

        PlayerController.ResetOutfit();
        Assert.IsNull(PlayerController.CarriedOutfit);
    }

    [Test]
    public void FadeOutAndIn_WithoutAFader_StillSetsTheFlag()
    {
        ScreenFader.FadeOutAndIn("used_toilet");
        Assert.IsTrue(GameFlags.IsSet("used_toilet"));
    }

    [Test]
    public void ShakeNowAndThen_WaitsBetweenTheTwoTimes()
    {
        Vector2 interval = new Vector2(6f, 12f);
        Assert.AreEqual(6f, ShakeNowAndThen.NextInterval(interval, 0f), 0.001f);
        Assert.AreEqual(12f, ShakeNowAndThen.NextInterval(interval, 1f), 0.001f);
        Assert.AreEqual(9f, ShakeNowAndThen.NextInterval(new Vector2(12f, 6f), 0.5f), 0.001f, "The order of the two times doesn't matter.");
        Assert.Greater(ShakeNowAndThen.NextInterval(Vector2.zero, 0f), 0f, "Never every frame.");
    }

    [Test]
    public void PortraitFill_OnlyWhenTheScreenIsUpright()
    {
        Assert.IsFalse(PortraitFill.ShouldFill(1170, 2532, true, true), "4x fills 88% of an iPhone held upright: stays sharp.");
        Assert.IsFalse(PortraitFill.ShouldFill(1080, 2400, true, true), "4x fills 95% of a 1080 px phone.");
        Assert.IsFalse(PortraitFill.ShouldFill(720, 1560, true, true), "2x fills 71% of a 360 point phone at 2x: stays sharp.");
        Assert.IsTrue(PortraitFill.ShouldFill(750, 1334, true, true), "2x would fill only 68%: stretched.");
        Assert.IsFalse(PortraitFill.ShouldFill(2532, 1170, true, true), "Held sideways the picture keeps whole number scaling.");
        Assert.IsFalse(PortraitFill.ShouldFill(1170, 2532, false, true), "Only when the picture is cropped on both sides.");
    }

    [Test]
    public void Closet_ChangesClothes_AndThenMissesTheUnderwear()
    {
        DialogueOptions closet = Load<DialogueOptions>("Bedroom/Closet Change.asset");
        Assert.AreEqual("Change?", closet.dialogueInfo.Single().text);

        DialogueOptions.Options yes = closet.optionsInfo[0];
        Assert.AreEqual("Yes", yes.buttonName);
        Assert.IsTrue(yes.commands.Any(a => a.type == DialogueCommandType.SetOutfit && a.outfit == PlayerOutfit.Default));
        Assert.IsTrue(yes.commands.Any(a => a.type == DialogueCommandType.SetFlag && a.key == "changed_clothes"));
        StringAssert.StartsWith("Strange. MC changed all of his clothing", yes.nextDialogue.dialogueInfo[0].text);

        DialogueOptions.Options no = closet.optionsInfo[1];
        Assert.AreEqual("No", no.buttonName);
        Assert.IsNull(no.nextDialogue);
        Assert.IsEmpty(no.commands);
    }

    [Test]
    public void Toilet_FadesOut_AndLetsTheKidAppear()
    {
        DialogueOptions toilet = Load<DialogueOptions>("Bathroom/Toilet.asset");
        Assert.AreEqual("Take a schleep?", toilet.dialogueInfo.Single().text);

        DialogueOptions.Options yes = toilet.optionsInfo[0];
        Assert.AreEqual(1, yes.buttonEvent.GetPersistentEventCount());
        Assert.AreEqual("FadeOutAndIn", yes.buttonEvent.GetPersistentMethodName(0));
        Assert.AreEqual("No. Not now.", toilet.optionsInfo[1].nextDialogue.dialogueInfo.Single().text);
    }

    [Test]
    public void KidOutside_TalksInTwoParts_AndTheQuestPointsToDad()
    {
        DialogueTimeline talk = Load<DialogueTimeline>("City/MBK Outside Talk.asset");
        Assert.AreEqual("H-Hey ...", talk.dialogueInfo.First().text);
        Assert.AreEqual("Just don't tell my dad! He might ground me ...", talk.dialogueInfo.Last().text);
        Assert.AreEqual(8, talk.dialogueInfo.Length);
        Assert.AreEqual("OK. Bye.. hehe ..", Load<DialogueTimeline>("City/MBK Outside Bye.asset").dialogueInfo.Single().text);

        Quest quest = AssetDatabase.LoadAssetAtPath<Quest>("Assets/Quests/Missing Underwear.asset");
        Assert.IsNotNull(quest);
        StringAssert.Contains("Schleep Studios, fifth floor", quest.Objectives[0].GetDescription());
    }

    [Test]
    public void BuildList_HasTheNewRoomsAfterTheLivingRoom()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(a => a.enabled).Select(a => System.IO.Path.GetFileNameWithoutExtension(a.path)).ToArray();
        int livingroom = System.Array.IndexOf(scenes, "MC Livingroom");
        Assert.GreaterOrEqual(livingroom, 0);
        Assert.AreEqual("MC Dad Room", scenes[livingroom + 1]);
        Assert.AreEqual("MC Bathroom", scenes[livingroom + 2]);
        Assert.AreEqual("City", scenes.Last());
    }

    private static T Load<T>(string a_path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(Dialogues + a_path);
        Assert.IsNotNull(asset, a_path);
        return asset;
    }
}
