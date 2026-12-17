using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The quest HUD: a quiet line with the current step in a corner (in the black bar above the picture when
/// there is one), and a quest log on a paper note (opened with the quest log key or the ! button).
/// The line shows at full strength for a few seconds when a quest starts or moves on, then dims.
/// Builds its own UI and copies the font of the dialogue box.
/// </summary>
public class QuestUI : MonoBehaviour
{
    public static QuestUI instance;

    [Header("Style (empty = copied from the dialogue box)")]
    [SerializeField] private Font font = null;
    [SerializeField] private int fontSize = 0;
    [SerializeField] private Sprite windowSprite = null;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color highlightColor = new Color(1f, 0.85f, 0.35f);
    [SerializeField] private Color doneColor = new Color(0.55f, 0.55f, 0.55f);

    [Header("Tracker look")]
    [Tooltip("Behind the tracker line, for reading it on any background.")]
    [SerializeField] private Color trackerStripColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Color trackerOutlineColor = new Color(0f, 0f, 0f, 0.9f);
    [Tooltip("How visible the tracker stays after its few seconds at full strength (0 hides it).")]
    [Range(0f, 1f)] [SerializeField] private float trackerDimAlpha = 0.45f;

    [Header("Quest log look (a paper note)")]
    [SerializeField] private Color paperColor = new Color(0.89f, 0.85f, 0.74f);
    [SerializeField] private Color paperEdgeColor = new Color(0.36f, 0.27f, 0.2f);
    [SerializeField] private Color paperLineColor = new Color(0.8f, 0.75f, 0.63f);
    [SerializeField] private Color inkColor = new Color(0.27f, 0.2f, 0.16f);
    [SerializeField] private Color inkHighlightColor = new Color(0.6f, 0.16f, 0.12f);
    [SerializeField] private Color inkDoneColor = new Color(0.55f, 0.5f, 0.42f);

    [Header("Layout (canvas units)")]
    [SerializeField] private int sortingOrder = 10;
    [Tooltip("The tracker wraps to at most two lines of this width.")]
    [SerializeField] private float trackerWidth = 200;
    [SerializeField] private Vector2 logSize = new Vector2(244, 200);
    [SerializeField] private float listWidth = 96;
    [SerializeField] private Vector2 padding = new Vector2(8, 6);
    [Tooltip("Rows of the quest log papers (one line of text each).")]
    [SerializeField] private int logRows = 12;

    [Header("Text")]
    [SerializeField] private string logTitle = "QUESTS";
    [SerializeField] private string emptyLogText = "No quests yet.";
    [SerializeField] private string hintText = "Q: Close\nSpace: Track";
    [SerializeField] private string newQuestNotice = "New quest:";
    [SerializeField] private string updatedNotice = "Next:";
    [SerializeField] private string completedNotice = "Quest complete!";

    [Header("Tracker")]
    [SerializeField] private bool showTracker = true;
    [Tooltip("How long the tracker stays at full strength after a quest starts or moves on.")]
    [SerializeField] private float noticeTime = 4f;

    private CanvasScaler sceneScaler = null;
    private Canvas sceneCanvas = null;
    private float windowPixelsPerUnit = 1f;

    private RectTransform trackerWindow = null;
    private Text trackerText = null;
    private Canvas trackerCanvas = null;
    private CanvasGroup trackerGroup = null;
    private float trackerShownAt = -1f;
    private GameObject logRoot = null;
    private RuledPaper listPaper = null;
    private RuledPaper detailPaper = null;
    private Camera logCamera = null;
    private float dragStartY = 0f;
    private int dragStartRow = 0;
    private RuledPaper dragPaper = null;

    private readonly List<QuestProgress> logEntries = new List<QuestProgress>();
    private int selectedIndex = 0;
    private Quest trackedQuest = null;
    private string notice = "";
    private float noticeTimer = 0f;
    private bool isDialogueOpen = false;
    private bool isPlayerBusy = false;
    private PlayerController player = null;

    public bool IsLogOpen => logRoot != null && logRoot.activeSelf;

    /// <summary>
    /// Create a QuestUI with the default look.
    /// </summary>
    public static QuestUI Create()
    {
        return new GameObject("Quest UI").AddComponent<QuestUI>();
    }

    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("Create instance!");
        }
        else
        {
            instance = this;
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    // Built in Start so the DialogueManager is ready to copy the style from.
    private void Start()
    {
        ResolveStyle();
        BuildUI();

        if (trackedQuest == null)
        {
            trackedQuest = FindActiveQuest();
        }
        RefreshTracker();
    }

    private void OnEnable()
    {
        QuestManager.onQuestStarted += HandleQuestStarted;
        QuestManager.onQuestUpdated += HandleQuestUpdated;
        QuestManager.onQuestCompleted += HandleQuestCompleted;
        DialogueManager.onDialogueEnter += HandleDialogueEnter;
        DialogueManager.onDialogueExit += HandleDialogueExit;
    }

    private void OnDisable()
    {
        QuestManager.onQuestStarted -= HandleQuestStarted;
        QuestManager.onQuestUpdated -= HandleQuestUpdated;
        QuestManager.onQuestCompleted -= HandleQuestCompleted;
        DialogueManager.onDialogueEnter -= HandleDialogueEnter;
        DialogueManager.onDialogueExit -= HandleDialogueExit;
    }

    private void Update()
    {
        // Out of the way during menus, the quest log, talking and cutscenes.
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerController>();
        }
        bool busy = player != null && player.currentPlayerState != PlayerState.normal;
        if (busy != isPlayerBusy)
        {
            isPlayerBusy = busy;
            RefreshTracker();
        }
        UpdateTrackerAlpha();
        if (IsLogOpen)
        {
            UpdateLogScrolling();
        }

        // Notices count down only while you can see them.
        if (noticeTimer > 0f && !isDialogueOpen && !IsLogOpen)
        {
            noticeTimer -= Time.unscaledDeltaTime;
            if (noticeTimer <= 0f)
            {
                notice = "";
                if (trackedQuest != null && QuestManager.GetState(trackedQuest) == QuestState.Completed)
                {
                    trackedQuest = FindActiveQuest();
                }
                RefreshTracker();
            }
        }
    }

    // More text than paper: the mouse wheel, dragging a finger over the paper, or Page Up and Page Down.
    private void UpdateLogScrolling()
    {
        Vector2 pointer = Vector2.zero;
        bool hasPointer = false;
        bool pressed = false;
        bool held = false;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            pointer = Touchscreen.current.primaryTouch.position.ReadValue();
            hasPointer = true;
            held = true;
            pressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        }
        else if (Mouse.current != null)
        {
            pointer = Mouse.current.position.ReadValue();
            hasPointer = true;
            held = Mouse.current.leftButton.isPressed;
            pressed = Mouse.current.leftButton.wasPressedThisFrame;

            float wheel = Mouse.current.scroll.ReadValue().y;
            RuledPaper hovered = PaperAt(pointer);
            if (wheel != 0f && hovered != null)
            {
                hovered.Scroll(wheel > 0f ? -1 : 1);
            }
        }

        if (hasPointer && pressed)
        {
            dragPaper = PaperAt(pointer);
            dragStartY = pointer.y;
            dragStartRow = dragPaper != null ? dragPaper.FirstVisible : 0;
        }
        if (dragPaper != null && held)
        {
            // One row per row of paper the finger moved, up drags the text up.
            Vector3[] corners = new Vector3[4];
            dragPaper.Rect.GetWorldCorners(corners);
            float paperPixels = Mathf.Abs(RectTransformUtility.WorldToScreenPoint(logCamera, corners[1]).y - RectTransformUtility.WorldToScreenPoint(logCamera, corners[0]).y);
            float pixelsPerRow = paperPixels / Mathf.Max(1f, dragPaper.Rect.sizeDelta.y) * dragPaper.Pitch;
            int rows = Mathf.RoundToInt((pointer.y - dragStartY) / Mathf.Max(1f, pixelsPerRow));
            dragPaper.Scroll(dragStartRow + rows - dragPaper.FirstVisible);
        }
        else
        {
            dragPaper = null;
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.pageDownKey.wasPressedThisFrame)
            {
                detailPaper.Scroll(detailPaper.ScrollRows - 1);
            }
            else if (Keyboard.current.pageUpKey.wasPressedThisFrame)
            {
                detailPaper.Scroll(-(detailPaper.ScrollRows - 1));
            }
        }
    }

    private RuledPaper PaperAt(Vector2 a_screenPoint)
    {
        foreach (RuledPaper paper in new[] { listPaper, detailPaper })
        {
            if (paper != null && RectTransformUtility.RectangleContainsScreenPoint(paper.Rect, a_screenPoint, logCamera))
            {
                return paper;
            }
        }
        return null;
    }

    public void OpenLog()
    {
        if (logRoot == null)
        {
            return;
        }

        RebuildLogEntries();
        selectedIndex = Mathf.Max(0, logEntries.FindIndex(a_entry => a_entry.Quest == trackedQuest));
        logRoot.SetActive(true);
        RefreshLog();
        RefreshTracker();
    }

    public void CloseLog()
    {
        if (logRoot == null)
        {
            return;
        }

        logRoot.SetActive(false);
        RefreshTracker();
    }

    public void MoveSelection(int a_direction)
    {
        if (!IsLogOpen || logEntries.Count == 0)
        {
            return;
        }

        GameAudio.Play(GameSound.Cursor);
        selectedIndex = (selectedIndex + a_direction + logEntries.Count) % logEntries.Count;
        RefreshLog();
    }

    /// <summary>
    /// Show the selected quest in the tracker.
    /// </summary>
    public void TrackSelected()
    {
        if (!IsLogOpen || selectedIndex >= logEntries.Count || logEntries[selectedIndex].State == QuestState.Completed)
        {
            return;
        }

        GameAudio.Play(GameSound.Confirm);
        trackedQuest = logEntries[selectedIndex].Quest;
        RefreshLog();
    }

    private void HandleQuestStarted(QuestProgress a_progress)
    {
        trackedQuest = a_progress.Quest;
        ShowNotice(newQuestNotice);
    }

    private void HandleQuestUpdated(QuestProgress a_progress)
    {
        if (a_progress.State == QuestState.Completed)
        {
            return;
        }

        // Keep "New quest!" when a quest is already partly done the moment it starts.
        if (trackedQuest == a_progress.Quest && notice == newQuestNotice && noticeTimer > 0f)
        {
            RefreshTracker();
            return;
        }

        trackedQuest = a_progress.Quest;
        ShowNotice(updatedNotice);
    }

    private void HandleQuestCompleted(QuestProgress a_progress)
    {
        trackedQuest = a_progress.Quest;
        ShowNotice(completedNotice);
    }

    private void HandleDialogueEnter()
    {
        isDialogueOpen = true;
        RefreshTracker();
    }

    private void HandleDialogueExit()
    {
        isDialogueOpen = false;
        RefreshTracker();
    }

    private void ShowNotice(string a_notice)
    {
        notice = a_notice;
        noticeTimer = noticeTime;
        RefreshTracker();
        if (IsLogOpen)
        {
            RebuildLogEntries();
            RefreshLog();
        }
    }

    private Quest FindActiveQuest()
    {
        foreach (QuestProgress progress in QuestManager.Quests)
        {
            if (progress.State != QuestState.Completed)
            {
                return progress.Quest;
            }
        }
        return null;
    }

    private void RebuildLogEntries()
    {
        // Ongoing quests first, then the completed ones.
        logEntries.Clear();
        foreach (QuestProgress progress in QuestManager.Quests)
        {
            if (progress.State != QuestState.Completed)
            {
                logEntries.Add(progress);
            }
        }
        foreach (QuestProgress progress in QuestManager.Quests)
        {
            if (progress.State == QuestState.Completed)
            {
                logEntries.Add(progress);
            }
        }
        selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, logEntries.Count - 1));
    }

    private void RefreshTracker()
    {
        if (trackerWindow == null)
        {
            return;
        }

        QuestProgress progress = QuestManager.GetProgress(trackedQuest);
        bool hasContent = progress != null && (progress.State != QuestState.Completed || noticeTimer > 0f);
        bool isVisible = showTracker && hasContent && !isDialogueOpen && !IsLogOpen && !isPlayerBusy && (noticeTimer > 0f || trackerDimAlpha > 0f);
        bool wasVisible = trackerWindow.gameObject.activeSelf;
        trackerWindow.gameObject.SetActive(isVisible);
        if (!isVisible)
        {
            return;
        }
        if (!wasVisible)
        {
            trackerShownAt = Time.unscaledTime;
        }

        trackerText.text = BuildTrackerLine(progress, noticeTimer > 0f ? notice : null, highlightColor, textColor);
        float lineHeight = fontSize + 2f;
        float height = Mathf.Min(Mathf.Ceil(trackerText.preferredHeight), lineHeight * 2f);
        trackerText.rectTransform.sizeDelta = new Vector2(trackerWidth, height);
        trackerWindow.sizeDelta = new Vector2(Mathf.Min(trackerWidth, Mathf.Ceil(trackerText.preferredWidth)) + 6f, height + 2f);
    }

    /// <summary>
    /// The tracker's line: the notice when there is one ("New quest:"), then the step to do now.
    /// </summary>
    public static string BuildTrackerLine(QuestProgress a_progress, string a_notice, Color a_noticeColor, Color a_textColor)
    {
        if (a_progress == null)
        {
            return "";
        }

        string step = CurrentStep(a_progress);
        StringBuilder builder = new StringBuilder();
        if (!string.IsNullOrEmpty(a_notice))
        {
            builder.Append(Colored(a_notice, a_noticeColor)).Append(' ');
            if (a_progress.State == QuestState.Completed || a_notice.EndsWith(":") && step == null)
            {
                step = a_progress.Quest.Title;
            }
        }
        builder.Append(Colored(step ?? a_progress.Quest.Title, a_textColor));
        return builder.ToString();
    }

    /// <summary>
    /// The step to do now: the first open objective that shows, or turning the quest in. Null when none.
    /// </summary>
    public static string CurrentStep(QuestProgress a_progress)
    {
        Quest quest = a_progress.Quest;
        if (a_progress.State == QuestState.ReadyToTurnIn)
        {
            return string.IsNullOrEmpty(quest.TurnInText) ? "Report back" : quest.TurnInText;
        }
        if (a_progress.State != QuestState.Active)
        {
            return null;
        }

        for (int i = 0; i < quest.Objectives.Count; i++)
        {
            if (a_progress.IsObjectiveVisible(i) && !a_progress.IsObjectiveComplete(i))
            {
                QuestObjective objective = quest.Objectives[i];
                string line = objective.GetDescription();
                if (objective.RequiredAmount > 1)
                {
                    line += " " + a_progress.GetProgress(i) + "/" + objective.RequiredAmount;
                }
                return line;
            }
        }
        return null;
    }

    // Fades in (in steps, like the rest of the game) and dims once the notice is over.
    private void UpdateTrackerAlpha()
    {
        if (trackerGroup == null || !trackerWindow.gameObject.activeSelf)
        {
            return;
        }

        float target = noticeTimer > 0f ? 1f : trackerDimAlpha;
        float shown = Time.unscaledTime - trackerShownAt;
        float fadeIn = Mathf.Clamp01(Mathf.Floor(shown / 0.06f) / 3f);
        trackerGroup.alpha = Mathf.Min(target, fadeIn);
    }

    // The tracker sits in the black bar above the picture when there is room, otherwise in the top left
    // of the picture. It is scaled like the picture, so its pixels match the game's.
    private void LateUpdate()
    {
        if (trackerCanvas == null || !trackerWindow.gameObject.activeSelf)
        {
            return;
        }

        Camera view = sceneCanvas != null && sceneCanvas.worldCamera != null ? sceneCanvas.worldCamera : Camera.main;
        Rect picture = view != null ? view.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);
        float scale = Mathf.Max(1f, Mathf.Floor(picture.height / 224f));
        trackerCanvas.scaleFactor = scale;

        Vector2 size = trackerWindow.sizeDelta * scale;
        float margin = 4f * scale;
        bool roomAbove = Screen.height - picture.yMax >= size.y + margin * 2f;
        Vector2 topLeft = roomAbove
            ? new Vector2(picture.x + margin, picture.yMax + margin + size.y)
            : new Vector2(picture.x + margin, picture.yMax - margin);
        trackerWindow.anchoredPosition = new Vector2(Mathf.Round(topLeft.x / scale), Mathf.Round(topLeft.y / scale));
    }

    private void RefreshLog(bool a_selectionMoved = true)
    {
        listPaper.SetContent(listPaper.Layout(BuildListParagraphs()), true);
        // Keep the selected quest in view, all of its rows.
        int first = -1;
        int last = -1;
        List<RuledPaper.Row> rows = listPaper.Layout(BuildListParagraphs());
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].tag == selectedIndex)
            {
                first = first < 0 ? i : first;
                last = i;
            }
        }
        if (first >= 0)
        {
            listPaper.ScrollToShow(first, last);
        }

        List<RuledPaper.Paragraph> details = logEntries.Count > 0 ? BuildDetailParagraphs(logEntries[selectedIndex]) : new List<RuledPaper.Paragraph>();
        detailPaper.SetContent(detailPaper.Layout(details), !a_selectionMoved);
    }

    /// <summary>
    /// The quests of the list, one paragraph each with a bullet: the selected one in red with a cursor,
    /// finished ones greyed out.
    /// </summary>
    private List<RuledPaper.Paragraph> BuildListParagraphs()
    {
        List<RuledPaper.Paragraph> paragraphs = new List<RuledPaper.Paragraph>();
        if (logEntries.Count == 0)
        {
            paragraphs.Add(new RuledPaper.Paragraph { text = emptyLogText, color = inkDoneColor, tag = -1 });
        }

        for (int i = 0; i < logEntries.Count; i++)
        {
            QuestProgress entry = logEntries[i];
            bool isSelected = i == selectedIndex;
            bool isDone = entry.State == QuestState.Completed;
            Color color = isSelected ? inkHighlightColor : isDone ? inkDoneColor : inkColor;
            paragraphs.Add(new RuledPaper.Paragraph
            {
                text = entry.Quest.Title,
                color = color,
                bullet = true,
                bulletColor = color,
                cursor = isSelected,
                tag = i,
            });
        }
        return paragraphs;
    }

    private List<RuledPaper.Paragraph> BuildDetailParagraphs(QuestProgress a_progress)
    {
        Quest quest = a_progress.Quest;
        List<RuledPaper.Paragraph> paragraphs = new List<RuledPaper.Paragraph>();
        string title = quest.Title;
        if (quest == trackedQuest && a_progress.State != QuestState.Completed)
        {
            title += " *";
        }
        paragraphs.Add(Plain(title, inkHighlightColor));

        if (!string.IsNullOrEmpty(quest.Description))
        {
            paragraphs.Add(Plain(DialogueManager.FormatText(quest.Description), inkColor));
        }

        paragraphs.Add(Plain("", inkColor));
        if (a_progress.State == QuestState.Completed)
        {
            paragraphs.Add(Plain(completedNotice, inkDoneColor));
        }
        foreach (ObjectiveLine objective in GetObjectiveLines(a_progress, false))
        {
            paragraphs.Add(new RuledPaper.Paragraph
            {
                text = objective.text,
                color = objective.color,
                bullet = true,
                bulletColor = objective.color,
                tag = -1,
            });
        }

        string rewards = BuildRewards(quest);
        if (!string.IsNullOrEmpty(rewards))
        {
            paragraphs.Add(Plain("", inkColor));
            paragraphs.Add(Plain("Reward: " + rewards, inkColor));
        }
        return paragraphs;
    }

    private static RuledPaper.Paragraph Plain(string a_text, Color a_color)
    {
        return new RuledPaper.Paragraph { text = a_text, color = a_color, tag = -1 };
    }

    private struct ObjectiveLine
    {
        public string text;
        public Color color;
    }

    // The steps of a quest as the log shows them: the turn in first when it is ready, done steps greyed.
    private List<ObjectiveLine> GetObjectiveLines(QuestProgress a_progress, bool a_onlyOpen)
    {
        List<ObjectiveLine> lines = new List<ObjectiveLine>();
        Quest quest = a_progress.Quest;
        if (a_progress.State == QuestState.ReadyToTurnIn)
        {
            string turnIn = string.IsNullOrEmpty(quest.TurnInText) ? "Report back" : quest.TurnInText;
            lines.Add(new ObjectiveLine { text = turnIn, color = inkHighlightColor });
        }

        if (a_onlyOpen && a_progress.State != QuestState.Active)
        {
            return lines;
        }

        for (int i = 0; i < quest.Objectives.Count; i++)
        {
            if (!a_progress.IsObjectiveVisible(i))
            {
                continue;
            }

            bool isDone = a_progress.IsObjectiveComplete(i);
            if (a_onlyOpen && isDone)
            {
                continue;
            }

            QuestObjective objective = quest.Objectives[i];
            string line = objective.GetDescription();
            if (objective.RequiredAmount > 1)
            {
                line += " " + a_progress.GetProgress(i) + "/" + objective.RequiredAmount;
            }
            lines.Add(new ObjectiveLine { text = line, color = isDone ? inkDoneColor : inkColor });

            if (a_onlyOpen && quest.ObjectivesInOrder)
            {
                break;
            }
        }
        return lines;
    }

    private static string BuildRewards(Quest a_quest)
    {
        List<string> rewards = new List<string>();
        if (a_quest.MoneyReward > 0)
        {
            rewards.Add("$" + a_quest.MoneyReward);
        }
        foreach (Item item in a_quest.ItemRewards)
        {
            if (item != null)
            {
                rewards.Add(item.DisplayName);
            }
        }
        if (a_quest.RewardNotes != null)
        {
            foreach (string note in a_quest.RewardNotes)
            {
                if (!string.IsNullOrEmpty(note))
                {
                    rewards.Add(note);
                }
            }
        }
        return string.Join(", ", rewards);
    }

    private static string Colored(string a_text, Color a_color)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(a_color) + ">" + a_text + "</color>";
    }

    // Copy the font, window sprite and scaling of the dialogue box.
    private void ResolveStyle()
    {
        DialogueManager dialogueManager = DialogueManager.instance;
        if (dialogueManager != null && dialogueManager.dialogueText != null)
        {
            if (font == null)
            {
                font = dialogueManager.dialogueText.font;
            }
            if (fontSize <= 0)
            {
                fontSize = dialogueManager.dialogueText.fontSize;
            }
        }

        if (dialogueManager != null && dialogueManager.dialogueBox != null)
        {
            Image box = dialogueManager.dialogueBox.GetComponent<Image>();
            if (windowSprite == null && box != null)
            {
                windowSprite = box.sprite;
                windowPixelsPerUnit = box.pixelsPerUnitMultiplier;
            }
            sceneScaler = dialogueManager.dialogueBox.GetComponentInParent<CanvasScaler>();
            Canvas boxCanvas = dialogueManager.dialogueBox.GetComponentInParent<Canvas>(true);
            sceneCanvas = boxCanvas != null ? boxCanvas.rootCanvas : null;
        }

        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        if (fontSize <= 0)
        {
            fontSize = 16;
        }
    }

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("Quest Canvas", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        canvas.pixelPerfect = true;

        // On the picture like the text box, so it fits on phones held upright too.
        if (sceneCanvas != null && sceneCanvas.renderMode == RenderMode.ScreenSpaceCamera && sceneCanvas.worldCamera != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = sceneCanvas.worldCamera;
            canvas.planeDistance = sceneCanvas.planeDistance;
            canvas.sortingOrder = Mathf.Max(sortingOrder, sceneCanvas.sortingOrder + 1);
        }

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(256, 224);
        scaler.referencePixelsPerUnit = 32;
        scaler.matchWidthOrHeight = 0.5f;
        if (sceneScaler != null)
        {
            scaler.referenceResolution = sceneScaler.referenceResolution;
            scaler.referencePixelsPerUnit = sceneScaler.referencePixelsPerUnit;
            scaler.screenMatchMode = sceneScaler.screenMatchMode;
            scaler.matchWidthOrHeight = sceneScaler.matchWidthOrHeight;
        }

        // Tracker: a line on a soft strip, on its own canvas so it can sit in the black bar.
        GameObject trackerCanvasObject = new GameObject("Quest Tracker Canvas", typeof(RectTransform));
        trackerCanvasObject.transform.SetParent(transform, false);
        trackerCanvas = trackerCanvasObject.AddComponent<Canvas>();
        trackerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        trackerCanvas.sortingOrder = sortingOrder;
        trackerCanvas.pixelPerfect = true;
        CanvasScaler trackerScaler = trackerCanvasObject.AddComponent<CanvasScaler>();
        trackerScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        trackerScaler.referencePixelsPerUnit = scaler.referencePixelsPerUnit;

        trackerWindow = new GameObject("Quest Tracker", typeof(RectTransform), typeof(Image), typeof(CanvasGroup)).GetComponent<RectTransform>();
        trackerWindow.SetParent(trackerCanvasObject.transform, false);
        trackerWindow.anchorMin = trackerWindow.anchorMax = Vector2.zero;
        trackerWindow.pivot = new Vector2(0f, 1f);
        Image strip = trackerWindow.GetComponent<Image>();
        strip.color = trackerStripColor;
        strip.raycastTarget = false;
        trackerGroup = trackerWindow.GetComponent<CanvasGroup>();
        trackerGroup.blocksRaycasts = false;
        trackerGroup.interactable = false;

        trackerText = CreateText(trackerWindow, TextAnchor.UpperLeft);
        RectTransform trackerTextRect = trackerText.rectTransform;
        trackerTextRect.anchorMin = trackerTextRect.anchorMax = trackerTextRect.pivot = new Vector2(0f, 1f);
        trackerTextRect.anchoredPosition = new Vector2(3f, -1f);
        trackerText.verticalOverflow = VerticalWrapMode.Truncate;
        Outline outline = trackerText.gameObject.AddComponent<Outline>();
        outline.effectColor = trackerOutlineColor;
        outline.effectDistance = new Vector2(1f, -1f);

        // Quest log, centered: list on the left, details on the right, both on ruled paper.
        RectTransform logRect = new GameObject("Quest Log", typeof(RectTransform)).GetComponent<RectTransform>();
        logRect.SetParent(canvasObject.transform, false);
        logRoot = logRect.gameObject;
        logCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        Vector2Int margin = new Vector2Int(Mathf.RoundToInt(padding.x), Mathf.RoundToInt(padding.y));
        int listPaperWidth = Mathf.RoundToInt(listWidth);
        int detailWidth = Mathf.RoundToInt(logSize.x - listWidth - 4f);
        // The title on the first row and the keys on the last two stay, the quests in between scroll.
        listPaper = new RuledPaper("Quest List", logRect, new Vector2(0f, 1f), listPaperWidth, logRows, 1, 2,
                                   font, fontSize, margin, paperColor, paperEdgeColor, paperLineColor);
        detailPaper = new RuledPaper("Quest Details", logRect, new Vector2(1f, 1f), detailWidth, logRows, 0, 0,
                                     font, fontSize, margin, paperColor, paperEdgeColor, paperLineColor);
        listPaper.SetArrowColor(inkDoneColor);
        detailPaper.SetArrowColor(inkDoneColor);
        int height = Mathf.RoundToInt(listPaper.Rect.sizeDelta.y);
        logRect.sizeDelta = new Vector2(listPaperWidth + 4 + detailWidth, height);

        listPaper.SetFixedTop(listPaper.Layout(new[] { new RuledPaper.Paragraph { text = logTitle, color = inkColor, tag = -1 } }));
        List<RuledPaper.Row> hint = new List<RuledPaper.Row>();
        foreach (string line in hintText.Split('\n'))
        {
            hint.Add(new RuledPaper.Row { text = line, color = inkDoneColor, tag = -1 });
        }
        listPaper.SetFixedBottom(hint);

        logRoot.SetActive(false);
    }

    private RectTransform CreateWindow(string a_name, Transform a_parent, Vector2 a_corner, Vector2 a_position, Vector2 a_size)
    {
        RectTransform window = new GameObject(a_name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        window.SetParent(a_parent, false);
        window.anchorMin = a_corner;
        window.anchorMax = a_corner;
        window.pivot = a_corner;
        window.anchoredPosition = a_position;
        window.sizeDelta = a_size;

        Image image = window.GetComponent<Image>();
        image.raycastTarget = false;
        if (windowSprite != null)
        {
            image.sprite = windowSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = windowPixelsPerUnit;
        }
        else
        {
            image.color = new Color(0f, 0f, 0f, 0.9f);
        }
        return window;
    }

    private Text CreateText(RectTransform a_window, TextAnchor a_alignment)
    {
        RectTransform rect = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
        rect.SetParent(a_window, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = padding;
        rect.offsetMax = -padding;

        Text text = rect.GetComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.color = textColor;
        text.alignment = a_alignment;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }
}
