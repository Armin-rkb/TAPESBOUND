using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// A cheat menu for testing. Nothing shows until it is opened:
/// - F1 or ` (backquote) on a keyboard,
/// - five quick taps in the top left corner of the screen (phones),
/// - or ?debug=1 in the page's address.
/// Up/down picks, A / Space / Enter does it, B / Shift / Esc goes back. Rows can be tapped or clicked.
/// The game waits while it is open. It also draws the overlay (scene, position, FPS, flags, colliders...).
/// </summary>
public class DebugMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private class Row
    {
        public string label;
        public Action action;
        public bool isHeader;
    }

    private class Page
    {
        public string title;
        public Func<List<Row>> rows;
        public int selected;
        public int first;
    }

    private static DebugMenu instance = null;

    private readonly Stack<Page> pages = new Stack<Page>();
    private List<Row> rows = new List<Row>();
    private DebugCatalog catalog = null;
    private Font font = null;

    // Taps in the corner that open the menu.
    private readonly List<float> cornerTaps = new List<float>();
    private const int TapsToOpen = 5;
    private const float TapWindow = 2f;

    // Overlay.
    private bool showLabel, showScene, showPosition, showFps, showFlags, showQuest, showColliders;
    private float fps = 0f;

    private Vector2 previousMove = Vector2.zero;
    private EventSystem pausedEventSystem = null;
    private PlayerController pausedPlayer = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        IsOpen = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null)
        {
            return;
        }

        GameObject menuObject = new GameObject("Debug Menu");
        menuObject.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(menuObject);
        instance = menuObject.AddComponent<DebugMenu>();
    }

    /// <summary>
    /// True when the page was opened with debug=1 in its address.
    /// </summary>
    public static bool AskedInUrl(string a_url)
    {
        if (string.IsNullOrEmpty(a_url) || !a_url.Contains("?"))
        {
            return false;
        }
        string query = a_url.Substring(a_url.IndexOf('?') + 1);
        return query.Split('&', '#').Any(a => a.Trim().Equals("debug=1", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Counts a tap at a_time and says whether it was the last of five quick taps.
    /// </summary>
    public static bool CountTap(List<float> a_taps, float a_time)
    {
        a_taps.RemoveAll(a => a_time - a > TapWindow);
        a_taps.Add(a_time);
        if (a_taps.Count >= TapsToOpen)
        {
            a_taps.Clear();
            return true;
        }
        return false;
    }

    private void Start()
    {
        catalog = DebugCatalog.Load();
        SceneManager.sceneLoaded += HandleSceneLoaded;
        if (AskedInUrl(Application.absoluteURL))
        {
            Open();
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene a_scene, LoadSceneMode a_mode)
    {
        DebugActions.ApplyWalkThroughWalls();
        if (IsOpen)
        {
            Pause(true);
        }
    }

    private void Update()
    {
        fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.1f);

        if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.BackQuote))
        {
            if (IsOpen) Close(); else Open();
            return;
        }

        if (!IsOpen)
        {
            CheckCornerTaps();
            return;
        }

        ReadMenuInput();
    }

    // Five taps (or clicks) within two seconds in the top left corner, an eighth of the screen wide.
    private void CheckCornerTaps()
    {
        Vector2? press = null;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began)
            {
                press = touch.position;
            }
        }
        if (press == null && Input.touchCount == 0 && Input.GetMouseButtonDown(0))
        {
            press = Input.mousePosition;
        }
        if (press == null)
        {
            return;
        }

        float corner = Mathf.Min(Screen.width, Screen.height) / 8f;
        bool inCorner = press.Value.x < corner && press.Value.y > Screen.height - corner;
        if (inCorner && CountTap(cornerTaps, Time.unscaledTime))
        {
            Open();
        }
        else if (!inCorner)
        {
            cornerTaps.Clear();
        }
    }

    private void ReadMenuInput()
    {
        PlayerInput input = FindAnyObjectByType<PlayerInput>();
        Vector2 move = input != null ? input.movementDirection : Vector2.zero;
        Vector2 step = PlayerController.NavigationStep(move, ref previousMove);

        bool up = step.y > 0f || Input.GetKeyDown(KeyCode.UpArrow);
        bool down = step.y < 0f || Input.GetKeyDown(KeyCode.DownArrow);
        bool ok = (input != null && input.interactKeyPressed) || Input.GetKeyDown(KeyCode.Return);
        bool back = (input != null && input.menuKeyPressed) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);

        Page page = pages.Peek();
        int count = rows.Count;
        if (count == 0)
        {
            return;
        }
        if (up || down)
        {
            int direction = up ? -1 : 1;
            int index = page.selected;
            for (int i = 0; i < count; i++)
            {
                index = (index + direction + count) % count;
                if (!rows[index].isHeader)
                {
                    break;
                }
            }
            page.selected = index;
        }
        else if (ok)
        {
            Activate(page.selected);
        }
        else if (back)
        {
            Back();
        }
    }

    // ---------------------------------------------------------------- open, close, pages

    public void Open()
    {
        if (IsOpen)
        {
            return;
        }
        IsOpen = true;
        pages.Clear();
        Push("DEBUG", MainRows);
        Pause(true);
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }
        IsOpen = false;
        pages.Clear();
        Pause(false);
    }

    // The game doesn't react to input while the menu is open.
    private void Pause(bool a_isPaused)
    {
        if (a_isPaused)
        {
            pausedEventSystem = EventSystem.current;
            if (pausedEventSystem != null)
            {
                pausedEventSystem.enabled = false;
            }
            pausedPlayer = FindAnyObjectByType<PlayerController>();
            if (pausedPlayer != null && pausedPlayer.currentPlayerState == PlayerState.normal)
            {
                pausedPlayer.LockMovement();
            }
            return;
        }

        if (pausedEventSystem != null)
        {
            pausedEventSystem.enabled = true;
        }
        if (pausedPlayer != null && pausedPlayer.currentPlayerState == PlayerState.normal)
        {
            pausedPlayer.UnlockMovement();
        }
        pausedEventSystem = null;
        pausedPlayer = null;
    }

    private void Push(string a_title, Func<List<Row>> a_rows)
    {
        pages.Push(new Page { title = a_title, rows = a_rows });
        Refresh();
        SelectFirst();
    }

    private void Back()
    {
        if (pages.Count <= 1)
        {
            Close();
            return;
        }
        pages.Pop();
        Refresh();
    }

    private void Refresh()
    {
        rows = pages.Count > 0 ? pages.Peek().rows() : new List<Row>();
        Page page = pages.Count > 0 ? pages.Peek() : null;
        if (page != null)
        {
            page.selected = Mathf.Clamp(page.selected, 0, Mathf.Max(0, rows.Count - 1));
        }
    }

    private void SelectFirst()
    {
        Page page = pages.Peek();
        page.selected = Mathf.Max(0, rows.FindIndex(a => !a.isHeader));
        page.first = 0;
    }

    private void Activate(int a_index)
    {
        if (a_index < 0 || a_index >= rows.Count || rows[a_index].isHeader || rows[a_index].action == null)
        {
            return;
        }

        int depth = pages.Count;
        try
        {
            rows[a_index].action();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        if (IsOpen && pages.Count == depth)
        {
            Refresh();
        }
    }

    private static Row Entry(string a_label, Action a_action) => new Row { label = a_label, action = a_action };
    private static Row Header(string a_label) => new Row { label = a_label, isHeader = true };
    private static string OnOff(bool a_value) => a_value ? "on" : "off";

    // ---------------------------------------------------------------- the pages

    private List<Row> MainRows()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        return new List<Row>
        {
            Entry("Jump to an act >", () => Push("JUMP TO AN ACT", ActRows)),
            Entry("Jump to a checkpoint >", () => Push("JUMP TO A CHECKPOINT", CheckpointRows)),
            Entry("Jump to a scene >", () => Push("JUMP TO A SCENE", SceneRows)),
            Entry("Flags >", () => Push("FLAGS", FlagRows)),
            Entry("Quests >", () => Push("QUESTS", QuestRows)),
            Entry("Items and money >", () => Push("ITEMS AND MONEY", ItemRows)),
            Entry("Party >", () => Push("PARTY", PartyRows)),
            Entry("Outfit: " + (player != null ? player.currentOutfit.ToString() : "-"), () =>
            {
                if (player != null)
                {
                    PlayerController.SetOutfit(DebugActions.NextOutfit(player.currentOutfit));
                }
            }),
            Entry("Skip cutscene", () => { DebugActions.SkipCutscene(); Close(); }),
            Entry("Skip dialogue", () => { DebugActions.SkipDialogue(); Close(); }),
            Entry("Fast text: " + OnOff(DebugActions.FastText), () => DebugActions.SetFastText(!DebugActions.FastText)),
            Entry("Game speed: " + Time.timeScale + "x", () => DebugActions.SetGameSpeed(DebugActions.NextGameSpeed(Time.timeScale))),
            Entry("Walk through walls: " + OnOff(DebugActions.WalkThroughWalls), () => DebugActions.SetWalkThroughWalls(!DebugActions.WalkThroughWalls)),
            Entry("Fast walk: " + OnOff(DebugActions.FastWalk), () => DebugActions.SetFastWalk(!DebugActions.FastWalk)),
            Entry("Save now", () => SaveGame.Save()),
            Entry("Delete save", () => SaveGame.Delete()),
            Entry("Restart act", RestartAct),
            Entry("Overlay >", () => Push("OVERLAY", OverlayRows)),
            Entry("Sound: " + (DebugActions.Muted ? "muted" : "on"), () => DebugActions.SetMuted(!DebugActions.Muted)),
            Entry("Close", Close)
        };
    }

    private List<Row> ActRows()
    {
        List<Row> list = new List<Row>();
        ActList acts = ActList.Load();
        if (acts != null)
        {
            foreach (ActList.Act act in acts.acts)
            {
                list.Add(Entry(act.title, () => { Close(); ActSelect.Begin(act); }));
            }
        }
        list.Add(Entry("< Back", Back));
        return list;
    }

    private List<Row> CheckpointRows()
    {
        List<Row> list = new List<Row>();
        ActList checkpoints = ActList.LoadCheckpoints();
        if (checkpoints != null)
        {
            foreach (ActList.Act checkpoint in checkpoints.acts)
            {
                list.Add(Entry(checkpoint.title, () => { Close(); ActSelect.Begin(checkpoint); }));
            }
        }
        list.Add(Entry("< Back", Back));
        return list;
    }

    private static List<string> BuildScenes()
    {
        List<string> scenes = new List<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            scenes.Add(System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)));
        }
        return scenes;
    }

    private List<Row> SceneRows()
    {
        List<Row> list = BuildScenes().Select(scene => Entry(scene + " >", () => Push(scene.ToUpperInvariant(), () => ArrivalRows(scene)))).ToList();
        list.Add(Entry("< Back", Back));
        return list;
    }

    private List<Row> ArrivalRows(string a_scene)
    {
        List<Row> list = new List<Row> { Entry("Where the scene starts", () => Jump(a_scene, null)) };
        DebugCatalog.SceneInfo info = catalog != null ? catalog.Find(a_scene) : null;
        if (info != null)
        {
            list.AddRange(info.arrivals.Select(arrival => Entry("At " + arrival, () => Jump(a_scene, arrival))));
        }
        list.Add(Entry("< Back", Back));
        return list;
    }

    private void Jump(string a_scene, string a_arrival)
    {
        Close();
        ScreenTransition.LoadScene(a_scene, a_arrival);
    }

    private List<Row> FlagRows()
    {
        List<Row> list = DebugActions.KnownFlags(catalog != null ? catalog.flags : null)
            .Select(flag => Entry((GameFlags.IsSet(flag) ? "[x] " : "[ ] ") + flag, () => DebugActions.ToggleFlag(flag))).ToList();
        list.Add(Entry("< Back", Back));
        return list;
    }

    private static IEnumerable<T> CatalogAssets<T>() where T : ScriptableObject
    {
        SaveCatalog saveCatalog = SaveCatalog.Instance;
        return saveCatalog != null ? saveCatalog.Entries.Select(a => a.asset).OfType<T>() : Enumerable.Empty<T>();
    }

    private List<Row> QuestRows()
    {
        List<Row> list = CatalogAssets<Quest>().Select(quest => Entry(quest.Title + ": " + QuestManager.GetState(quest) + " >", () => Push(quest.Title.ToUpperInvariant(), () => OneQuestRows(quest)))).ToList();
        list.Add(Entry("< Back", Back));
        return list;
    }

    private List<Row> OneQuestRows(Quest a_quest)
    {
        QuestProgress progress = QuestManager.GetProgress(a_quest);
        string step = progress != null ? QuestUI.CurrentStep(progress) : null;
        return new List<Row>
        {
            Header("State: " + QuestManager.GetState(a_quest)),
            Header("Step: " + (step ?? "-")),
            Entry("Start", () => DebugActions.StartQuest(a_quest)),
            Entry("Advance one step", () => DebugActions.AdvanceQuest(a_quest)),
            Entry("Complete", () => DebugActions.CompleteQuest(a_quest)),
            Entry("Reset (never started)", () => DebugActions.ResetQuest(a_quest)),
            Entry("< Back", Back)
        };
    }

    private List<Row> ItemRows()
    {
        PlayerInventory inventory = PlayerInventory.Current;
        List<Row> list = new List<Row>
        {
            Header("Money: $" + (inventory != null ? inventory.Money : 0)),
            Entry("Money +100", () => DebugActions.ChangeMoney(100)),
            Entry("Money -100", () => DebugActions.ChangeMoney(-100))
        };
        foreach (Item item in CatalogAssets<Item>())
        {
            int count = inventory != null ? inventory.CountItem(item) : 0;
            list.Add(Entry(item.DisplayName + " x" + count + " >", () => Push(item.DisplayName.ToUpperInvariant(), () => new List<Row>
            {
                Header("Carried: " + (PlayerInventory.Current != null ? PlayerInventory.Current.CountItem(item) : 0)),
                Entry("Give one", () => DebugActions.GiveItem(item)),
                Entry("Take one", () => DebugActions.TakeItem(item)),
                Entry("< Back", Back)
            })));
        }
        list.Add(Entry("< Back", Back));
        return list;
    }

    private List<Row> PartyRows()
    {
        List<Row> list = CatalogAssets<CharacterProfile>()
            .Select(character => Entry((PartyManager.IsInParty(character) ? "[x] " : "[ ] ") + (string.IsNullOrEmpty(character.characterName) ? character.name : character.characterName), () => DebugActions.ToggleParty(character))).ToList();
        list.Add(Entry("< Back", Back));
        return list;
    }

    private List<Row> OverlayRows()
    {
        return new List<Row>
        {
            Entry("Build label: " + OnOff(showLabel), () => showLabel = !showLabel),
            Entry("Scene: " + OnOff(showScene), () => showScene = !showScene),
            Entry("Player position: " + OnOff(showPosition), () => showPosition = !showPosition),
            Entry("FPS: " + OnOff(showFps), () => showFps = !showFps),
            Entry("Flags that are set: " + OnOff(showFlags), () => showFlags = !showFlags),
            Entry("Quest step: " + OnOff(showQuest), () => showQuest = !showQuest),
            Entry("Colliders and triggers: " + OnOff(showColliders), () => showColliders = !showColliders),
            Entry("< Back", Back)
        };
    }

    private void RestartAct()
    {
        ActList acts = ActList.Load();
        ActList.Act act = acts != null ? DebugActions.ActOfScene(acts.acts, BuildScenes(), SceneManager.GetActiveScene().name) : null;
        if (act != null)
        {
            Close();
            ActSelect.Begin(act);
        }
    }

    // ---------------------------------------------------------------- drawing

    private GUIStyle Style(int a_size, Color a_color)
    {
        if (font == null && DialogueManager.instance != null && DialogueManager.instance.dialogueText != null)
        {
            font = DialogueManager.instance.dialogueText.font;
        }
        GUIStyle style = new GUIStyle(GUI.skin.label) { font = font, fontSize = a_size, wordWrap = false, clipping = TextClipping.Clip };
        style.normal.textColor = a_color;
        return style;
    }

    // The 16 px font drawn letter by letter from its own texture, each font pixel a_scale screen pixels.
    // GUI.Label draws text with smoothed (distance field) letters, which looked blurry and spaced oddly.
    private void Label(Rect a_rect, string a_text, int a_scale, Color a_color)
    {
        Style(16, a_color);
        if (font == null)
        {
            GUI.Label(a_rect, a_text, Style(16 * a_scale, a_color));
            return;
        }
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(a_text))
        {
            return;
        }

        const int size = 16;
        font.RequestCharactersInTexture(a_text, size);
        PixelFonts.Sharpen(font);
        // Centred in the row: the letters are 11 pixels (8 above the line, 3 below).
        float baseline = Mathf.Floor(a_rect.y + (a_rect.height / a_scale - 11f) / 2f * a_scale) + 8 * a_scale;
        float pen = Mathf.Floor(a_rect.x);
        float right = a_rect.xMax;

        font.material.SetPass(0);
        GL.PushMatrix();
        // The whole screen, in GUI pixels (y down). During OnGUI the viewport can still be the camera's
        // picture, which squeezed and moved the letters.
        GL.Viewport(new Rect(0f, 0f, Screen.width, Screen.height));
        GL.LoadPixelMatrix(0f, Screen.width, Screen.height, 0f);
        GL.Begin(GL.QUADS);
        GL.Color(a_color);
        foreach (char character in a_text)
        {
            if (!font.GetCharacterInfo(character, out CharacterInfo glyph, size))
            {
                continue;
            }
            float left = pen + glyph.minX * a_scale;
            if (left >= right)
            {
                break;
            }
            float glyphRight = pen + glyph.maxX * a_scale;
            float top = baseline - glyph.maxY * a_scale;
            float bottom = baseline - glyph.minY * a_scale;
            GL.TexCoord(glyph.uvTopLeft);
            GL.Vertex3(left, top, 0f);
            GL.TexCoord(glyph.uvTopRight);
            GL.Vertex3(glyphRight, top, 0f);
            GL.TexCoord(glyph.uvBottomRight);
            GL.Vertex3(glyphRight, bottom, 0f);
            GL.TexCoord(glyph.uvBottomLeft);
            GL.Vertex3(left, bottom, 0f);
            pen += glyph.advance * a_scale;
        }
        GL.End();
        GL.PopMatrix();
    }

    // Whole-number scale of the 16 px font, like the game's picture.
    private static int Scale => PixelScale.Whole(Screen.width, Screen.height);

    private void OnGUI()
    {
        DrawOverlay();
        if (IsOpen && pages.Count > 0)
        {
            DrawMenu();
        }
    }

    private static readonly Color Back_ = new Color(0f, 0.08f, 0.04f, 0.92f);
    private static readonly Color Text = new Color(0.55f, 1f, 0.6f);
    private static readonly Color Selected = new Color(1f, 0.9f, 0.3f);
    private static readonly Color Dim = new Color(0.45f, 0.7f, 0.5f);

    private void DrawMenu()
    {
        int scale = Scale;
        int size = 16 * scale;
        float rowHeight = size + 6 * scale;
        float width = Mathf.Min(Screen.width - 8 * scale, 300 * scale);
        // Whole pixels: half a pixel blurs every letter.
        Rect panel = new Rect(Mathf.Floor((Screen.width - width) / 2f), 4 * scale, width, Screen.height - 8 * scale);
        DrawRect(panel, Back_);
        DrawFrame(panel, Text, scale);

        Page page = pages.Peek();
        Label(new Rect(panel.x + 8 * scale, panel.y + 4 * scale, panel.width - 16 * scale, rowHeight), page.title + "   (F1 / B: back)", scale, Dim);

        // Long lists show a part around the selected row, with arrows to page through them by touch.
        float top = panel.y + rowHeight + 6 * scale;
        int visible = Mathf.Max(3, Mathf.FloorToInt((panel.yMax - top - rowHeight) / rowHeight));
        if (page.selected < page.first) page.first = page.selected;
        if (page.selected >= page.first + visible) page.first = page.selected - visible + 1;
        page.first = Mathf.Clamp(page.first, 0, Mathf.Max(0, rows.Count - visible));

        for (int i = page.first; i < Mathf.Min(rows.Count, page.first + visible); i++)
        {
            Rect rowRect = new Rect(panel.x + 8 * scale, top + (i - page.first) * rowHeight, panel.width - 16 * scale, rowHeight);
            Row row = rows[i];
            bool isSelected = i == page.selected && !row.isHeader;
            if (isSelected)
            {
                DrawRect(rowRect, new Color(1f, 1f, 1f, 0.08f));
            }
            Label(rowRect, (isSelected ? "> " : "  ") + row.label, scale, row.isHeader ? Dim : isSelected ? Selected : Text);
            if (!row.isHeader && GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
            {
                page.selected = i;
                Activate(i);
                return;
            }
        }

        Rect pager = new Rect(panel.x + 8 * scale, panel.yMax - rowHeight - 2 * scale, panel.width - 16 * scale, rowHeight);
        if (rows.Count > visible)
        {
            Rect upRect = new Rect(pager.x, pager.y, pager.width / 2f, pager.height);
            Rect downRect = new Rect(pager.x + pager.width / 2f, pager.y, pager.width / 2f, pager.height);
            Label(upRect, "  ^ more", scale, Dim);
            Label(downRect, "  v more", scale, Dim);
            if (GUI.Button(upRect, GUIContent.none, GUIStyle.none)) page.selected = Mathf.Max(0, page.first - visible);
            if (GUI.Button(downRect, GUIContent.none, GUIStyle.none)) page.selected = Mathf.Min(rows.Count - 1, page.first + visible);
        }
    }

    private void DrawOverlay()
    {
        if (showColliders)
        {
            DrawColliders();
        }

        List<string> lines = new List<string>();
        if (showLabel) lines.Add(catalog != null && !string.IsNullOrEmpty(catalog.buildLabel) ? catalog.buildLabel : "dev");
        if (showScene) lines.Add(SceneManager.GetActiveScene().name);
        PlayerController player = showPosition ? FindAnyObjectByType<PlayerController>() : null;
        if (player != null) lines.Add(player.transform.position.ToString("0.00") + " " + player.currentPlayerState);
        if (showFps) lines.Add(Mathf.RoundToInt(fps) + " fps, " + Time.timeScale + "x");
        if (showQuest)
        {
            QuestProgress progress = QuestManager.Quests.FirstOrDefault(a => a.State != QuestState.Completed);
            lines.Add(progress != null ? progress.Quest.Title + ": " + (QuestUI.CurrentStep(progress) ?? "-") : "no quest");
        }
        if (showFlags) lines.AddRange(GameFlags.All.OrderBy(a => a));
        if (lines.Count == 0)
        {
            return;
        }

        int scale = Mathf.Max(1, Scale / 2);
        int size = 16 * scale;
        float y = Screen.height - (lines.Count * (size + 2 * scale)) - 4 * scale;
        foreach (string line in lines)
        {
            Rect rect = new Rect(4 * scale, y, Screen.width, size + 2 * scale);
            Label(new Rect(rect.x + scale, rect.y + scale, rect.width, rect.height), line, scale, Color.black);
            Label(rect, line, scale, Text);
            y += size + 2 * scale;
        }
    }

    private static void DrawColliders()
    {
        Camera view = Camera.main;
        if (view == null)
        {
            return;
        }
        foreach (Collider2D collider in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (!collider.enabled)
            {
                continue;
            }
            Bounds bounds = collider.bounds;
            Vector3 min = view.WorldToScreenPoint(bounds.min);
            Vector3 max = view.WorldToScreenPoint(bounds.max);
            Rect rect = Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
            DrawFrame(rect, collider.isTrigger ? new Color(1f, 0.85f, 0.2f) : new Color(0.3f, 1f, 0.4f), 1);
        }
    }

    private static void DrawRect(Rect a_rect, Color a_color)
    {
        Color previous = GUI.color;
        GUI.color = a_color;
        GUI.DrawTexture(a_rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private static void DrawFrame(Rect a_rect, Color a_color, int a_width)
    {
        DrawRect(new Rect(a_rect.x, a_rect.y, a_rect.width, a_width), a_color);
        DrawRect(new Rect(a_rect.x, a_rect.yMax - a_width, a_rect.width, a_width), a_color);
        DrawRect(new Rect(a_rect.x, a_rect.y, a_width, a_rect.height), a_color);
        DrawRect(new Rect(a_rect.xMax - a_width, a_rect.y, a_width, a_rect.height), a_color);
    }
}
