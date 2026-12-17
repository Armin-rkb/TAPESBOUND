using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class TextSharpnessTests
{
    private const string FontPath = "Assets/Fonts/apple_kid.ttf";

    [Test]
    public void ThePixelFontIsDrawnWithoutSmoothing()
    {
        TrueTypeFontImporter importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(FontPath);
        Assert.AreEqual(FontRenderingMode.HintedRaster, importer.fontRenderingMode, "Letters are whole pixels, never grey edges");
        Assert.AreEqual(16, importer.fontSize, "The font's own size");
    }

    [Test]
    public void EveryTextInTheGameUsesAWholeMultipleOfSixteen()
    {
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (!scene.enabled)
            {
                continue;
            }
            string yaml = File.ReadAllText(scene.path);
            foreach (Match match in Regex.Matches(yaml, @"m_FontSize: (\d+)|propertyPath: m_FontData\.m_FontSize\s+value: (\d+)"))
            {
                int size = int.Parse(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
                Assert.AreEqual(0, size % 16, scene.path + " has text at size " + size);
            }
        }
    }

    [Test]
    public void ScreenUiScalesByWholeNumbers()
    {
        foreach (Vector2 screen in new[] { new Vector2(1374, 792), new Vector2(1920, 1080), new Vector2(1536, 864), new Vector2(1280, 720), new Vector2(1170, 2532), new Vector2(2532, 1170), new Vector2(1081, 2402) })
        {
            int scale = PixelScale.Whole(screen.x, screen.y);
            Assert.GreaterOrEqual(scale, 1);
            Assert.LessOrEqual(scale * 256, Mathf.Max(256, screen.x));
            Assert.LessOrEqual(scale * 224, Mathf.Max(224, screen.y));
        }
    }

    [Test]
    public void ThePageNeverStretchesTheCanvas()
    {
        string page = File.ReadAllText("Assets/WebGLTemplates/Phone/index.html");
        StringAssert.Contains("matchWebGLToCanvasSize: false", page, "The page sizes the canvas in device pixels itself");
        StringAssert.Contains("image-rendering: pixelated", page);
        StringAssert.Contains("devicePixelRatio", page);
        Assert.IsFalse(page.Contains("devicePixelRatio: window.devicePixelRatio"), "A ratio fixed at load goes wrong after zooming");
    }
}
