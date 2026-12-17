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
    public void TextsMoveToTheNearestWholePixel()
    {
        Assert.AreEqual(0.5f, PixelSnapText.SnapDelta(127.5f), 0.0001f, "Centred text of an odd width");
        Assert.AreEqual(0f, PixelSnapText.SnapDelta(128f), 0.0001f);
        Assert.AreEqual(-0.25f, PixelSnapText.SnapDelta(10.25f), 0.0001f);
        Assert.AreEqual(0.25f, PixelSnapText.SnapDelta(-3.25f), 0.0001f);
        Assert.AreEqual(0.5f, PixelSnapText.SnapDelta(-0.5f), 0.0001f, "Halves always go the same way");
    }

    [Test]
    public void ACentredTextOfOddWidthIsMovedOntoThePixelGrid()
    {
        GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
        try
        {
            RectTransform canvasRect = (RectTransform)canvasObject.transform;
            canvasRect.sizeDelta = new Vector2(256f, 224f);
            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            textObject.transform.SetParent(canvasObject.transform, false);
            ((RectTransform)textObject.transform).anchoredPosition = new Vector2(0.5f, 0.25f);
            UnityEngine.UI.Text text = textObject.GetComponent<UnityEngine.UI.Text>();
            text.font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            text.fontSize = 16;
            text.text = "Click or tap to start";
            textObject.AddComponent<PixelSnapText>();

            UnityEngine.UI.VertexHelper vertices = new UnityEngine.UI.VertexHelper();
            vertices.AddVert(new Vector3(-20.5f, 3.25f, 0f), Color.white, Vector2.zero);
            vertices.AddVert(new Vector3(-10.5f, 3.25f, 0f), Color.white, Vector2.zero);
            PixelSnapText.Snap(vertices, textObject.transform, canvasRect);
            UIVertex first = default;
            vertices.PopulateUIVertex(ref first, 0);
            UIVertex second = default;
            vertices.PopulateUIVertex(ref second, 1);
            // Measured from the canvas corner, as the pixels of the picture are.
            Vector3 inCanvas = canvasRect.InverseTransformPoint(textObject.transform.TransformPoint(first.position));
            float x = inCanvas.x - canvasRect.rect.xMin;
            float y = inCanvas.y - canvasRect.rect.yMin;
            Assert.AreEqual(Mathf.Round(x), x, 0.001f, "On a whole pixel across");
            Assert.AreEqual(Mathf.Round(y), y, 0.001f, "On a whole pixel down");
            Assert.AreEqual(10f, second.position.x - first.position.x, 0.001f, "The text keeps its shape");
            vertices.Dispose();
        }
        finally
        {
            Object.DestroyImmediate(canvasObject);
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
