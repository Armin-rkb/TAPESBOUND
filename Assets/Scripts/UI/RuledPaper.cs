using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A sheet of ruled note paper that writes text on its lines: every line of text sits in its own row,
/// just above a rule, and no rule runs through the letters. Long text wraps onto the next rows, with a
/// hanging indent after a bullet. When there is more text than rows, the middle rows scroll.
/// Rows are laid out by hand on whole pixels (one Text per row), so nothing depends on the font's own
/// line height.
/// </summary>
public class RuledPaper
{
    /// <summary>
    /// One paragraph: wrapped onto as many rows as it needs.
    /// </summary>
    public struct Paragraph
    {
        public string text;
        public Color color;
        // A square in front of the first row, the wrapped rows line up after it.
        public bool bullet;
        public Color bulletColor;
        // A ">" in the margin in front of the first row (the selected quest).
        public bool cursor;
        // Rows of this paragraph get this index back (e.g. the quest of a list entry), -1 for none.
        public int tag;
    }

    /// <summary>
    /// One row of text after wrapping.
    /// </summary>
    public struct Row
    {
        public string text;
        public Color color;
        public int indent;
        public bool bullet;
        public Color bulletColor;
        public bool cursor;
        public int tag;
    }

    public const int BulletSize = 3;
    // Room the UI leaves around every letter of a font.
    private const int GlyphPadding = 1;

    public RectTransform Rect { get; private set; }
    public int RowCount => slots.Count;
    // Rows of the scrolling part (between the fixed rows at the top and bottom).
    public int ScrollRows => Mathf.Max(0, slots.Count - fixedTop - fixedBottom);
    public int TextWidth => width - margin.x - rightMargin;
    public int FirstVisible => scroll;
    public int ContentRows => content.Count;

    private class Slot
    {
        public Text text;
        public Image bullet;
        public Text cursor;
    }

    private readonly List<Slot> slots = new List<Slot>();
    private readonly List<Row> content = new List<Row>();
    private readonly List<Row> top = new List<Row>();
    private readonly List<Row> bottom = new List<Row>();
    private Text moreAbove = null;
    private Text moreBelow = null;

    private readonly Font font;
    private readonly int fontSize;
    private readonly int width;
    private readonly Vector2Int margin;
    private readonly int rightMargin = 6;
    private readonly int fixedTop;
    private readonly int fixedBottom;
    private readonly int pitch;
    private readonly int firstRowTop;
    private readonly FontMetrics metrics;
    private int scroll = 0;

    /// <summary>
    /// Where the letters of a font sit in a row, in pixels down from the top of its Text at scale 1.
    /// </summary>
    public struct FontMetrics
    {
        public int glyphTop;      // highest pixel of a tall letter (d, l, H)
        public int baseline;      // bottom of the H
        public int glyphBottom;   // lowest pixel row of a descender (g, y, p); the rule goes one free row below it
        public int xHeightTop;    // top of the x, for the bullet

        public int Height => glyphBottom - glyphTop + 1;
    }

    /// <summary>
    /// The rows a paper of a_rowCount rows takes, a_fixedTop and a_fixedBottom of them never scroll.
    /// </summary>
    public RuledPaper(string a_name, Transform a_parent, Vector2 a_corner, int a_width, int a_rowCount, int a_fixedTop, int a_fixedBottom,
                      Font a_font, int a_fontSize, Vector2Int a_margin, Color a_paperColor, Color a_edgeColor, Color a_ruleColor)
    {
        font = a_font;
        fontSize = a_fontSize;
        width = a_width;
        margin = a_margin;
        fixedTop = a_fixedTop;
        fixedBottom = a_fixedBottom;
        metrics = Measure(a_font, a_fontSize);
        pitch = GetPitch(metrics);
        firstRowTop = Mathf.Max(0, a_margin.y - metrics.glyphTop);

        RectTransform paper = new GameObject(a_name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        paper.SetParent(a_parent, false);
        paper.anchorMin = paper.anchorMax = paper.pivot = a_corner;
        paper.anchoredPosition = Vector2.zero;
        paper.sizeDelta = new Vector2(a_width, GetHeight(a_rowCount));
        Image image = paper.GetComponent<Image>();
        image.color = a_paperColor;
        image.raycastTarget = false;
        Outline edge = paper.gameObject.AddComponent<Outline>();
        edge.effectColor = a_edgeColor;
        edge.effectDistance = new Vector2(1f, -1f);
        Rect = paper;

        for (int i = 0; i < a_rowCount; i++)
        {
            int rowTop = firstRowTop + i * pitch;

            RectTransform rule = new GameObject("Rule", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rule.SetParent(paper, false);
            rule.anchorMin = rule.anchorMax = rule.pivot = new Vector2(0f, 1f);
            rule.anchoredPosition = new Vector2(2f, -GetRuleY(rowTop));
            rule.sizeDelta = new Vector2(a_width - 4f, 1f);
            Image ruleImage = rule.GetComponent<Image>();
            ruleImage.color = a_ruleColor;
            ruleImage.raycastTarget = false;

            Slot slot = new Slot
            {
                text = CreateText(paper, rowTop),
                bullet = CreateBullet(paper, rowTop),
                cursor = CreateText(paper, rowTop),
            };
            slot.cursor.text = ">";
            slot.cursor.rectTransform.anchoredPosition = new Vector2(1f, -rowTop);
            slots.Add(slot);
        }

        moreAbove = CreateText(paper, firstRowTop + fixedTop * pitch);
        moreAbove.text = "^";
        moreBelow = CreateText(paper, firstRowTop + (a_rowCount - fixedBottom - 1) * pitch);
        moreBelow.text = "v";
        foreach (Text arrow in new[] { moreAbove, moreBelow })
        {
            RectTransform arrowRect = arrow.rectTransform;
            arrowRect.anchorMin = arrowRect.anchorMax = arrowRect.pivot = new Vector2(1f, 1f);
            arrowRect.anchoredPosition = new Vector2(-1f, arrowRect.anchoredPosition.y);
            arrowRect.sizeDelta = new Vector2(rightMargin, pitch);
            arrow.alignment = TextAnchor.UpperRight;
        }
    }

    /// <summary>
    /// Height of a paper with a_rows rows: margins plus whole rows, even so it centres on a whole pixel.
    /// </summary>
    public int GetHeight(int a_rows)
    {
        int height = firstRowTop + a_rows * pitch + 2;
        return height + (height & 1);
    }

    public static int GetPitch(FontMetrics a_metrics)
    {
        // 2 free pixels above the letters, the letters, a free pixel and the rule. 16 for the 16 px font.
        return Mathf.Max(16, a_metrics.Height + 4);
    }

    // The rule of a row: one free pixel under the lowest descender.
    public int GetRuleY(int a_rowTop)
    {
        return a_rowTop + metrics.glyphBottom + 2;
    }

    public int GetRowTop(int a_row)
    {
        return firstRowTop + a_row * pitch;
    }

    public int Pitch => pitch;
    public FontMetrics Metrics => metrics;

    public void SetFixedTop(List<Row> a_rows)
    {
        top.Clear();
        top.AddRange(a_rows);
        Redraw();
    }

    public void SetFixedBottom(List<Row> a_rows)
    {
        bottom.Clear();
        bottom.AddRange(a_rows);
        Redraw();
    }

    public void SetContent(List<Row> a_rows, bool a_keepScroll = false)
    {
        content.Clear();
        content.AddRange(a_rows);
        scroll = a_keepScroll ? ClampScroll(scroll) : 0;
        Redraw();
    }

    public void Scroll(int a_rows)
    {
        int next = ClampScroll(scroll + a_rows);
        if (next != scroll)
        {
            scroll = next;
            Redraw();
        }
    }

    /// <summary>
    /// Scroll as little as possible so rows a_first to a_last (of the content) show.
    /// </summary>
    public void ScrollToShow(int a_first, int a_last)
    {
        int rows = ScrollRows;
        int next = scroll;
        if (a_last >= next + rows)
        {
            next = a_last - rows + 1;
        }
        if (a_first < next)
        {
            next = a_first;
        }
        next = ClampScroll(next);
        if (next != scroll)
        {
            scroll = next;
            Redraw();
        }
    }

    private int ClampScroll(int a_scroll)
    {
        return Mathf.Clamp(a_scroll, 0, Mathf.Max(0, content.Count - ScrollRows));
    }

    /// <summary>
    /// Wrap paragraphs onto rows that fit this paper.
    /// </summary>
    public List<Row> Layout(IEnumerable<Paragraph> a_paragraphs)
    {
        return Layout(a_paragraphs, TextWidth, BulletIndent, MeasureWidth);
    }

    // Text after a bullet starts here (bullet, then a few pixels of room).
    public static int BulletIndent => BulletSize + 3;

    public static List<Row> Layout(IEnumerable<Paragraph> a_paragraphs, int a_width, int a_bulletIndent, Func<string, float> a_measure)
    {
        List<Row> rows = new List<Row>();
        foreach (Paragraph paragraph in a_paragraphs)
        {
            int indent = paragraph.bullet ? a_bulletIndent : 0;
            List<string> lines = Wrap(paragraph.text ?? "", a_width - indent, a_measure);
            for (int i = 0; i < lines.Count; i++)
            {
                rows.Add(new Row
                {
                    text = lines[i],
                    color = paragraph.color,
                    indent = indent,
                    bullet = paragraph.bullet && i == 0,
                    bulletColor = paragraph.bulletColor,
                    cursor = paragraph.cursor && i == 0,
                    tag = paragraph.tag,
                });
            }
        }
        return rows;
    }

    /// <summary>
    /// Break a_text into lines no wider than a_width, at spaces (and inside a word only when the word
    /// alone is too wide). New lines in the text start a new line. An empty text is one empty line.
    /// </summary>
    public static List<string> Wrap(string a_text, float a_width, Func<string, float> a_measure)
    {
        List<string> lines = new List<string>();
        foreach (string hardLine in a_text.Replace("\r", "").Split('\n'))
        {
            string current = "";
            foreach (string word in hardLine.Split(' '))
            {
                if (word.Length == 0)
                {
                    continue;
                }

                string candidate = current.Length == 0 ? word : current + " " + word;
                if (a_measure(candidate) <= a_width)
                {
                    current = candidate;
                    continue;
                }

                if (current.Length > 0)
                {
                    lines.Add(current);
                    current = "";
                }

                // A word wider than the line: as many letters as fit on each line.
                string rest = word;
                while (a_measure(rest) > a_width && rest.Length > 1)
                {
                    int fit = 1;
                    while (fit < rest.Length && a_measure(rest.Substring(0, fit + 1)) <= a_width)
                    {
                        fit++;
                    }
                    lines.Add(rest.Substring(0, fit));
                    rest = rest.Substring(fit);
                }
                current = rest;
            }
            lines.Add(current);
        }
        return lines;
    }

    private void Redraw()
    {
        int rows = slots.Count;
        int scrollRows = ScrollRows;
        for (int i = 0; i < rows; i++)
        {
            Row? row = null;
            if (i < fixedTop)
            {
                row = i < top.Count ? top[i] : (Row?)null;
            }
            else if (i >= rows - fixedBottom)
            {
                int index = i - (rows - fixedBottom);
                row = index < bottom.Count ? bottom[index] : (Row?)null;
            }
            else
            {
                int index = scroll + i - fixedTop;
                row = index < content.Count ? content[index] : (Row?)null;
            }
            Fill(slots[i], row);
        }

        moreAbove.gameObject.SetActive(scroll > 0);
        moreBelow.gameObject.SetActive(scroll + scrollRows < content.Count);
    }

    private void Fill(Slot a_slot, Row? a_row)
    {
        bool hasRow = a_row.HasValue;
        Row row = a_row.GetValueOrDefault();
        a_slot.text.gameObject.SetActive(hasRow && !string.IsNullOrEmpty(row.text));
        a_slot.bullet.gameObject.SetActive(hasRow && row.bullet);
        a_slot.cursor.gameObject.SetActive(hasRow && row.cursor);
        if (!hasRow)
        {
            return;
        }

        a_slot.text.text = row.text;
        a_slot.text.color = row.color;
        RectTransform textRect = a_slot.text.rectTransform;
        textRect.anchoredPosition = new Vector2(margin.x + row.indent, textRect.anchoredPosition.y);
        textRect.sizeDelta = new Vector2(width - margin.x - row.indent, pitch);
        a_slot.bullet.color = row.bulletColor;
        a_slot.cursor.color = row.color;
    }

    public void SetArrowColor(Color a_color)
    {
        moreAbove.color = a_color;
        moreBelow.color = a_color;
    }

    private Text CreateText(RectTransform a_paper, int a_rowTop)
    {
        RectTransform rect = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
        rect.SetParent(a_paper, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(margin.x, -a_rowTop);
        rect.sizeDelta = new Vector2(width - margin.x, pitch);

        Text text = rect.GetComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.UpperLeft;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    // A small square, centred on the middle of the small letters.
    private Image CreateBullet(RectTransform a_paper, int a_rowTop)
    {
        RectTransform rect = new GameObject("Bullet", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(a_paper, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        int middle = (metrics.xHeightTop + metrics.baseline) / 2;
        rect.anchoredPosition = new Vector2(margin.x, -(a_rowTop + middle - BulletSize / 2));
        rect.sizeDelta = new Vector2(BulletSize, BulletSize);
        Image image = rect.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    public float MeasureWidth(string a_text)
    {
        TextGenerationSettings settings = GetSettings(font, fontSize);
        return Generator.GetPreferredWidth(a_text, settings);
    }

    private static TextGenerator generator = null;
    private static TextGenerator Generator => generator ??= new TextGenerator();

    private static TextGenerationSettings GetSettings(Font a_font, int a_fontSize)
    {
        return new TextGenerationSettings
        {
            font = a_font,
            fontSize = a_fontSize,
            fontStyle = FontStyle.Normal,
            color = Color.white,
            lineSpacing = 1f,
            richText = false,
            scaleFactor = 1f,
            textAnchor = TextAnchor.UpperLeft,
            alignByGeometry = false,
            resizeTextForBestFit = false,
            updateBounds = true,
            verticalOverflow = VerticalWrapMode.Overflow,
            horizontalOverflow = HorizontalWrapMode.Overflow,
            generationExtents = new Vector2(1000f, 100f),
            pivot = new Vector2(0f, 1f),
            generateOutOfBounds = true,
        };
    }

    /// <summary>
    /// Where the letters of a_font at a_fontSize land in a row, measured from the text the UI makes.
    /// </summary>
    public static FontMetrics Measure(Font a_font, int a_fontSize)
    {
        FontMetrics result = new FontMetrics { glyphTop = 2, baseline = 10, glyphBottom = 13, xHeightTop = 5 };
        if (a_font == null)
        {
            return result;
        }

        TextGenerationSettings settings = GetSettings(a_font, a_fontSize);
        if (TryGetBounds("Hdlbk", settings, out float tallTop, out float baseline)
            && TryGetBounds("gjpqy", settings, out _, out float descender)
            && TryGetBounds("xvwz", settings, out float xTop, out _))
        {
            // Vertices go down from the top of the text, y is negative. Each letter's quad has a pixel of
            // room around the letter (seen in the game: the letters of the 16 px font are 11 pixels tall,
            // their quads 13), so the letters start a pixel lower and end a pixel higher.
            result.glyphTop = Mathf.RoundToInt(-tallTop) + GlyphPadding;
            result.baseline = Mathf.RoundToInt(-baseline) - GlyphPadding;
            result.glyphBottom = Mathf.RoundToInt(-descender) - 1 - GlyphPadding;
            result.xHeightTop = Mathf.RoundToInt(-xTop) + GlyphPadding;
        }
        return result;
    }

    private static bool TryGetBounds(string a_text, TextGenerationSettings a_settings, out float a_top, out float a_bottom)
    {
        a_top = float.MinValue;
        a_bottom = float.MaxValue;
        TextGenerator textGenerator = Generator;
        if (!textGenerator.Populate(a_text, a_settings))
        {
            return false;
        }
        IList<UIVertex> vertices = textGenerator.verts;
        for (int i = 0; i < vertices.Count; i++)
        {
            a_top = Mathf.Max(a_top, vertices[i].position.y);
            a_bottom = Mathf.Min(a_bottom, vertices[i].position.y);
        }
        return vertices.Count > 0;
    }
}
