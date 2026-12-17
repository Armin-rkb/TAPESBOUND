using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class QuestLogLayoutTests
{
    // Every letter 5 pixels wide, a space too.
    private static float Measure(string a_text)
    {
        return a_text.Length * 5f;
    }

    [Test]
    public void LongTitlesWrapInsteadOfBeingCut()
    {
        List<string> lines = RuledPaper.Wrap("Missing Underwear", 50f, Measure);
        CollectionAssert.AreEqual(new[] { "Missing", "Underwear" }, lines);
        Assert.IsFalse(lines.Exists(a_line => a_line.Contains("..")));
    }

    [Test]
    public void WordsStayTogetherWhenTheyFit()
    {
        CollectionAssert.AreEqual(new[] { "Ask around", "town." }, RuledPaper.Wrap("Ask around town.", 50f, Measure));
        CollectionAssert.AreEqual(new[] { "Ask around town." }, RuledPaper.Wrap("Ask around town.", 80f, Measure));
    }

    [Test]
    public void AWordWiderThanTheLineIsSplit()
    {
        List<string> lines = RuledPaper.Wrap("Supercalifragilistic", 40f, Measure);
        Assert.Greater(lines.Count, 1);
        foreach (string line in lines)
        {
            Assert.LessOrEqual(Measure(line), 40f);
        }
        Assert.AreEqual("Supercalifragilistic", string.Concat(lines));
    }

    [Test]
    public void NewLinesAndEmptyTextKeepTheirRows()
    {
        CollectionAssert.AreEqual(new[] { "One", "Two" }, RuledPaper.Wrap("One\nTwo", 100f, Measure));
        CollectionAssert.AreEqual(new[] { "" }, RuledPaper.Wrap("", 100f, Measure));
    }

    [Test]
    public void WrappedObjectivesHangAfterTheirBullet()
    {
        RuledPaper.Paragraph objective = new RuledPaper.Paragraph
        {
            text = "Go with the kid to his house, next to Shoenice's house",
            color = Color.black,
            bullet = true,
            tag = -1,
        };
        RuledPaper.Paragraph description = new RuledPaper.Paragraph { text = "Ask around town.", color = Color.black, tag = -1 };
        List<RuledPaper.Row> rows = RuledPaper.Layout(new[] { description, objective }, 100, 6, Measure);

        Assert.AreEqual(0, rows[0].indent, "Text without a bullet starts at the margin");
        Assert.IsFalse(rows[0].bullet);

        List<RuledPaper.Row> objectiveRows = rows.FindAll(a_row => a_row.indent > 0);
        Assert.Greater(objectiveRows.Count, 1, "The objective wraps");
        Assert.IsTrue(objectiveRows[0].bullet, "Bullet on the first row");
        for (int i = 0; i < objectiveRows.Count; i++)
        {
            Assert.AreEqual(6, objectiveRows[i].indent, "Every row of the objective starts after the bullet");
            Assert.LessOrEqual(Measure(objectiveRows[i].text), 100 - 6);
            if (i > 0)
            {
                Assert.IsFalse(objectiveRows[i].bullet, "Only one bullet per objective");
            }
        }
    }

    [Test]
    public void EveryQuestOfTheListHasABullet()
    {
        List<RuledPaper.Paragraph> quests = new List<RuledPaper.Paragraph>
        {
            new RuledPaper.Paragraph { text = "Missing Underwear", bullet = true, cursor = true, tag = 0 },
            new RuledPaper.Paragraph { text = "Shoenice wants his shoes", bullet = true, tag = 1 },
            new RuledPaper.Paragraph { text = "Pray to Banana", bullet = true, tag = 2 },
        };
        List<RuledPaper.Row> rows = RuledPaper.Layout(quests, 60, 6, Measure);
        for (int quest = 0; quest < quests.Count; quest++)
        {
            List<RuledPaper.Row> questRows = rows.FindAll(a_row => a_row.tag == quest);
            Assert.Greater(questRows.Count, 0);
            Assert.IsTrue(questRows[0].bullet, quests[quest].text + " has a bullet");
            Assert.AreEqual(quest == 0, questRows[0].cursor, "Only the selected quest has the cursor");
        }
    }

    [Test]
    public void TheApplekidFontSitsBetweenTheRules()
    {
        Font font = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/apple_kid.ttf");
        Assert.IsNotNull(font);
        RuledPaper.FontMetrics metrics = RuledPaper.Measure(font, 16);
        int pitch = RuledPaper.GetPitch(metrics);
        Assert.AreEqual(16, pitch, "One row every 16 pixels at the 16 px font");
        Assert.GreaterOrEqual(metrics.glyphTop, 0, "Letters start inside their row");

        // The rule of a row is below the lowest letter pixel, and above the tallest letter of the next row.
        int rule = metrics.glyphBottom + 2;
        Assert.Greater(rule, metrics.glyphBottom, "No rule through descenders");
        Assert.Less(rule, pitch + metrics.glyphTop, "No rule through the next row's letters");
        Assert.Less(metrics.xHeightTop, metrics.baseline);
    }
}
