using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// A door to another scene: walk into it and the next scene loads. The player comes out at the
/// SceneArrival with the same id as Arrival in that scene.
/// Flags, quests, the party, money and items all carry over.
/// </summary>
public class LevelLoader : MonoBehaviour
{
    [Tooltip("The cross fade, its \"Start\" trigger plays before the scene loads. Optional.")]
    public Animator uiAnimator;

    [Tooltip("Name of the scene to load, as in the build list (e.g. \"MC Livingroom\").")]
    [SerializeField] private string sceneName = "";
    [Tooltip("Id of the SceneArrival to come out at. Empty keeps the player where the scene put them.")]
    [SerializeField] private string arrival = "";
    [Tooltip("Only used when Scene Name is empty: the build index of the scene.")]
    public int level = 0;
    [Tooltip("Seconds between walking in and the next scene, the cross fade plays meanwhile.")]
    [SerializeField] private float transitionTime = 1.5f;

    private bool isLoading = false;

    // Static Events
    public delegate void OnArrived(PlayerController a_player);
    public static event OnArrived onArrived;

    private static string pendingArrival = null;

    public string SceneName => sceneName;
    public string Arrival => arrival;

    // Every scene load puts the player at the arrival point the last door asked for.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ListenForScenes()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    // Start every play session without a pending door (also when domain reload is disabled).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        pendingArrival = null;
    }

    private void OnTriggerEnter2D(Collider2D a_collider)
    {
        if (a_collider != null && a_collider.CompareTag(Tags.Player))
        {
            LoadToScene();
        }
    }

    public void LoadToScene()
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            player.EnterCutscene(null);
        }
        GameAudio.Play(GameSound.Transition);
        StartCoroutine(LoadLevel());
    }

    private IEnumerator LoadLevel()
    {
        if (uiAnimator != null)
        {
            uiAnimator.SetTrigger("Start");
        }
        else if (ScreenFader.instance != null)
        {
            StartCoroutine(ScreenFader.instance.FadeToBlack(transitionTime));
        }

        yield return new WaitForSeconds(transitionTime);

        if (!string.IsNullOrEmpty(sceneName))
        {
            Load(sceneName, arrival);
        }
        else
        {
            pendingArrival = arrival;
            SceneManager.LoadScene(level);
        }
    }

    /// <summary>
    /// Load a scene by name and put the player at the SceneArrival with id a_arrival.
    /// </summary>
    public static void Load(string a_sceneName, string a_arrival = null)
    {
        pendingArrival = a_arrival;
        SceneManager.LoadScene(a_sceneName);
    }

    private static void HandleSceneLoaded(Scene a_scene, LoadSceneMode a_mode)
    {
        string arrivalId = pendingArrival;
        pendingArrival = null;

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player == null)
        {
            return;
        }

        SceneArrival point = SceneArrival.Find(arrivalId);
        if (point != null)
        {
            RoomDoor.MovePlayer(player, point.transform.position);
        }
        onArrived?.Invoke(player);
    }
}
