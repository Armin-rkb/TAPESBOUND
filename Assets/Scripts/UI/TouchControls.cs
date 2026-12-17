using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Shows the on-screen d-pad and buttons on phones, and on anything else as soon as it gets touched.
/// They are sized to fit in the black bars next to the picture, so they never cover the game.
/// The buttons work as a virtual gamepad: A talks and reads on, the menu button opens the menu (B) and
/// the quest button the quest log (Y).
/// Every scene with a player gets them by itself, from the "Touch Controls" prefab in Resources.
/// </summary>
public class TouchControls : MonoBehaviour
{
    // Assets/Resources/Touch Controls.prefab
    public const string PrefabPath = "Touch Controls";

    [SerializeField] private GameObject buttons = null;
    [Tooltip("Empty uses the main camera.")]
    [SerializeField] private Camera view = null;
    [SerializeField] private CanvasScaler scaler = null;
    [Tooltip("Hidden in scenes without a menu.")]
    [SerializeField] private GameObject menuButton = null;
    [Tooltip("Hidden in scenes without a quest log.")]
    [SerializeField] private GameObject questButton = null;
    [Tooltip("Show them on every device, to try them out in the Editor.")]
    [SerializeField] private bool alwaysShow = false;
    [Tooltip("The size of the controls on a phone: the short side of the screen in canvas units.")]
    [SerializeField] private float phoneScreenSize = 390f;
    [Tooltip("How much of a black bar the controls need, in canvas units.")]
    [SerializeField] private float controlsSize = 152f;

    private PlayerController player = null;
    private bool isCameraSetUp = false;

    // Once the screen was touched the controls stay, also in the next scenes.
    private static bool wasTouched = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        wasTouched = false;
    }

    // Every scene with a player gets touch controls, unless it has its own.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AddToEveryScene()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        EnsureInScene();
    }

    private static void HandleSceneLoaded(Scene a_scene, LoadSceneMode a_mode)
    {
        EnsureInScene();
    }

    /// <summary>
    /// Create the touch controls when the scene has a player but no controls yet.
    /// </summary>
    public static TouchControls EnsureInScene()
    {
        TouchControls controls = FindAnyObjectByType<TouchControls>();
        if (controls != null || FindAnyObjectByType<PlayerController>() == null)
        {
            return controls;
        }

        TouchControls prefab = Resources.Load<TouchControls>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("No Touch Controls prefab in Resources.");
            return null;
        }

        controls = Instantiate(prefab);
        controls.name = prefab.name;
        return controls;
    }

    private void Awake()
    {
        buttons.SetActive(alwaysShow || wasTouched || Application.isMobilePlatform);
    }

    private void Update()
    {
        if (!buttons.activeSelf && Input.touchCount > 0)
        {
            wasTouched = true;
            buttons.SetActive(true);
        }

        if (buttons.activeSelf)
        {
            if (player == null)
            {
                player = FindAnyObjectByType<PlayerController>();
            }
            SetVisible(menuButton, player != null && player.HasMenu);
            SetVisible(questButton, QuestUI.instance != null);
        }
    }

    private void LateUpdate()
    {
        if (view == null)
        {
            view = Camera.main;
        }
        if (!isCameraSetUp && view != null)
        {
            isCameraSetUp = true;
            PortraitFill.EnsureOn(view);
            PixelSnapCamera.EnsureOn(view);
        }

        if (buttons.activeSelf && view != null)
        {
            scaler.scaleFactor = GetScale(Screen.width, Screen.height, view.pixelRect, phoneScreenSize, controlsSize);
        }
    }

    private static void SetVisible(GameObject a_button, bool a_isVisible)
    {
        if (a_button != null && a_button.activeSelf != a_isVisible)
        {
            a_button.SetActive(a_isVisible);
        }
    }

    /// <summary>
    /// Phone sized controls, or smaller when the black bars around the picture aren't big enough.
    /// </summary>
    public static float GetScale(float a_screenWidth, float a_screenHeight, Rect a_picture, float a_phoneScreenSize, float a_controlsSize)
    {
        float phoneScale = Mathf.Min(a_screenWidth, a_screenHeight) / a_phoneScreenSize;
        float barScale = Mathf.Max(a_picture.x, a_picture.y) / a_controlsSize;
        // Whole numbers keep the pixels of the buttons (and the letters on them) even: the nearest one,
        // or one smaller when that would not fit in the bars.
        float scale = Mathf.Min(phoneScale, barScale);
        float whole = Mathf.Round(scale);
        if (whole > barScale)
        {
            whole = Mathf.Floor(scale);
        }
        return Mathf.Max(1f, whole);
    }
}
