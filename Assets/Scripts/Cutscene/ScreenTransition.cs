using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;

/// <summary>
/// The 16-bit style transition between areas: the picture breaks up into ever bigger pixels while it
/// darkens in steps, the next area comes back the same way. Used by every door (LevelLoader, RoomDoor)
/// and the act select, without any setup in the scenes.
/// The look and timing are set on the "Screen Transition" prefab in Resources.
/// The mosaic is made by the Pixel Perfect Camera rendering the same view at a lower resolution, so it
/// stays on the pixel grid and needs no shader.
/// </summary>
public class ScreenTransition : MonoBehaviour
{
    public enum Style
    {
        Mosaic,     // Pixels grow while it darkens in steps.
        Fade        // Only darkens in steps.
    }

    // Assets/Resources/Screen Transition.prefab
    public const string PrefabPath = "Screen Transition";

    [SerializeField] private Style style = Style.Mosaic;
    [Tooltip("Seconds to go out to black.")]
    [SerializeField] private float outTime = 0.35f;
    [Tooltip("Seconds to come back from black.")]
    [SerializeField] private float inTime = 0.35f;
    [Tooltip("Steps each way. The pixels double every step: 2, 4, 8, 16...")]
    [SerializeField] [Range(1, 5)] private int steps = 4;

    [Header("End of the demo")]
    [Tooltip("Shown at the end of what is playable, then the game goes back to the first screen.")]
    [SerializeField] private Sprite endCard = null;
    [SerializeField] private float endCardTime = 5f;

    private static ScreenTransition instance = null;
    private Image black = null;
    private Image card = null;

    // A loaded scene comes in with the second half of the transition.
    private bool isComingIn = false;

    // The camera settings before the mosaic, put back afterwards.
    private PixelPerfectCamera mosaicCamera = null;
    private int baseResolutionX, baseResolutionY, basePixelsPerUnit;

    /// <summary>
    /// True while the screen goes out or comes back.
    /// </summary>
    public static bool IsPlaying { get; private set; }

    public static ScreenTransition Instance
    {
        get
        {
            if (instance == null)
            {
                ScreenTransition prefab = Resources.Load<ScreenTransition>(PrefabPath);
                instance = prefab != null ? Instantiate(prefab) : new GameObject().AddComponent<ScreenTransition>();
                instance.name = PrefabPath;
                DontDestroyOnLoad(instance.gameObject);
            }
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        IsPlaying = false;
    }

    /// <summary>
    /// How dark (0 to 1) and how big the pixels are at a_step of a_steps (0 = normal picture, a_steps = black).
    /// The darkness goes in even steps, the pixels double each step.
    /// </summary>
    public static void GetStep(int a_step, int a_steps, out float a_darkness, out int a_pixelSize)
    {
        int step = Mathf.Clamp(a_step, 0, Mathf.Max(1, a_steps));
        a_darkness = step / (float)Mathf.Max(1, a_steps);
        a_pixelSize = 1 << step;
    }

    /// <summary>
    /// The biggest pixel size up to a_pixelSize that divides the resolution and pixels per unit evenly.
    /// </summary>
    public static int FitPixelSize(int a_pixelSize, int a_resolutionX, int a_resolutionY, int a_pixelsPerUnit)
    {
        int size = Mathf.Max(1, a_pixelSize);
        while (size > 1 && (a_resolutionX % size != 0 || a_resolutionY % size != 0 || a_pixelsPerUnit % size != 0))
        {
            size /= 2;
        }
        return size;
    }

    /// <summary>
    /// Go out, load the scene (coming out at the SceneArrival a_arrival) and come back in there.
    /// </summary>
    public static void LoadScene(string a_scene, string a_arrival)
    {
        Instance.StartCoroutine(Instance.LoadRoutine(a_scene, a_arrival));
    }

    /// <summary>
    /// LoadScene once the text box has closed (doors and elevators chosen in a conversation).
    /// </summary>
    public static void LoadSceneAfterDialogue(string a_scene, string a_arrival)
    {
        Instance.StartCoroutine(Instance.AfterDialogue(() => LoadScene(a_scene, a_arrival)));
    }

    /// <summary>
    /// The end of the demo: out to black, the end card, then the first scene of the build.
    /// </summary>
    public static void EndDemo()
    {
        Instance.StartCoroutine(Instance.AfterDialogue(() => Instance.StartCoroutine(Instance.EndRoutine())));
    }

    private IEnumerator AfterDialogue(System.Action a_then)
    {
        yield return new WaitWhile(() => DialogueManager.instance != null && DialogueManager.instance.IsOpen);
        a_then();
    }

    private IEnumerator EndRoutine()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            player.EnterCutscene(null);
        }
        SaveGame.Save();
        yield return Out();

        if (endCard != null)
        {
            card.sprite = endCard;
            card.enabled = true;
            float until = Time.unscaledTime + endCardTime;
            yield return new WaitForSecondsRealtime(1f);
            yield return new WaitUntil(() => Time.unscaledTime >= until || Input.GetMouseButtonDown(0) || Input.anyKeyDown);
            card.enabled = false;
        }

        isComingIn = true;
        LevelLoader.Load(SaveGame.FirstScene);
    }

    private IEnumerator LoadRoutine(string a_scene, string a_arrival)
    {
        yield return Out();
        isComingIn = true;
        LevelLoader.Load(a_scene, a_arrival);
    }

    /// <summary>
    /// To black, in steps. The screen stays black until In().
    /// </summary>
    public IEnumerator Out()
    {
        IsPlaying = true;
        for (int step = 1; step <= steps; step++)
        {
            Apply(step);
            yield return new WaitForSecondsRealtime(outTime / steps);
        }
    }

    /// <summary>
    /// Back from black, in steps.
    /// </summary>
    public IEnumerator In()
    {
        IsPlaying = true;
        for (int step = steps - 1; step >= 0; step--)
        {
            Apply(step);
            yield return new WaitForSecondsRealtime(inTime / steps);
        }
        IsPlaying = false;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        black = CreateOverlay(transform);
        card = CreateCard(black.transform.parent);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene a_scene, LoadSceneMode a_mode)
    {
        mosaicCamera = null;
        if (!isComingIn)
        {
            Apply(0);
            IsPlaying = false;
            return;
        }

        isComingIn = false;
        Apply(steps);
        StartCoroutine(ComeIn());
    }

    // Come back in the new scene, the player waits meanwhile (unless a cutscene already has them: an
    // intro like Dad's locks and frees the player itself).
    private IEnumerator ComeIn()
    {
        yield return null;
        PlayerController player = FindAnyObjectByType<PlayerController>();
        bool lockedHere = player != null && player.currentPlayerState == PlayerState.normal && !IsCutscenePlaying();
        if (lockedHere)
        {
            player.EnterCutscene(null);
        }

        yield return In();

        if (lockedHere && player != null && player.currentPlayerState == PlayerState.cutscene)
        {
            player.ExitCutscene(null);
        }
    }

    private static bool IsCutscenePlaying()
    {
        foreach (PlayableDirector director in FindObjectsByType<PlayableDirector>(FindObjectsSortMode.None))
        {
            if (director.state == PlayState.Playing)
            {
                return true;
            }
        }
        return false;
    }

    private void Apply(int a_step)
    {
        GetStep(a_step, steps, out float darkness, out int pixelSize);
        Color color = black.color;
        color.a = darkness;
        black.color = color;
        black.enabled = darkness > 0f;

        SetPixelSize(style == Style.Mosaic ? pixelSize : 1);
    }

    private void SetPixelSize(int a_pixelSize)
    {
        if (mosaicCamera == null)
        {
            Camera view = Camera.main;
            mosaicCamera = view != null ? view.GetComponent<PixelPerfectCamera>() : null;
            if (mosaicCamera == null)
            {
                return;
            }
            baseResolutionX = mosaicCamera.refResolutionX;
            baseResolutionY = mosaicCamera.refResolutionY;
            basePixelsPerUnit = mosaicCamera.assetsPPU;
        }

        int size = FitPixelSize(a_pixelSize, baseResolutionX, baseResolutionY, basePixelsPerUnit);
        mosaicCamera.refResolutionX = baseResolutionX / size;
        mosaicCamera.refResolutionY = baseResolutionY / size;
        mosaicCamera.assetsPPU = basePixelsPerUnit / size;
    }

    private static Image CreateCard(Transform a_canvas)
    {
        GameObject imageObject = new GameObject("Card", typeof(RectTransform));
        imageObject.transform.SetParent(a_canvas, false);
        RectTransform rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        Image image = imageObject.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    private static Image CreateOverlay(Transform a_parent)
    {
        GameObject canvasObject = new GameObject("Transition Canvas", typeof(RectTransform));
        canvasObject.transform.SetParent(a_parent, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        GameObject imageObject = new GameObject("Black", typeof(RectTransform));
        imageObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        Image image = imageObject.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }
}
