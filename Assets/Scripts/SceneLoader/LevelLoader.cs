using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

/// <summary>
/// A door to another scene: walk into it and the next scene loads. The player comes out at the
/// SceneArrival with the same id as Arrival in that scene.
/// Flags, quests, the party, money and items all carry over. A scene's intro timeline only plays the
/// first time, see PlayIntroOnce.
/// </summary>
public class LevelLoader : MonoBehaviour
{
    [Tooltip("Not used anymore: every door uses the ScreenTransition now.")]
    public Animator uiAnimator;

    [Tooltip("Name of the scene to load, as in the build list (e.g. \"MC Livingroom\").")]
    [SerializeField] private string sceneName = "";
    [Tooltip("Id of the SceneArrival to come out at. Empty keeps the player where the scene put them.")]
    [SerializeField] private string arrival = "";
    [Tooltip("Only used when Scene Name is empty: the build index of the scene.")]
    public int level = 0;
    [Tooltip("Not used anymore: the ScreenTransition prefab in Resources sets the timing.")]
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
        // Not while a cutscene moves the player around.
        if (a_collider != null && a_collider.CompareTag(Tags.Player) && a_collider.TryGetComponent(out PlayerController player) && player.currentPlayerState != PlayerState.cutscene)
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

    // The pixel transition out, the next scene, and the transition back in there.
    private IEnumerator LoadLevel()
    {
        string scene = !string.IsNullOrEmpty(sceneName) ? sceneName : System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(level));
        ScreenTransition.LoadScene(scene, arrival);
        yield break;
    }

    /// <summary>
    /// Load a scene by name and put the player at the SceneArrival with id a_arrival.
    /// </summary>
    public static void Load(string a_sceneName, string a_arrival = null)
    {
        pendingArrival = a_arrival;
        SceneManager.LoadScene(a_sceneName);
    }

    /// <summary>
    /// The flag that remembers a scene's intro cutscene was seen.
    /// </summary>
    public static string IntroSeenFlag(string a_sceneName)
    {
        return "intro_seen:" + a_sceneName;
    }

    /// <summary>
    /// A timeline that plays when its scene loads (like Dad's "Morning son!") is an intro: it only plays
    /// the first time. Coming back it skips to its end, so walking back in through a door or continuing a
    /// saved game doesn't play it again. Returns true when the intro plays now.
    /// </summary>
    private static bool PlayIntroOnce(Scene a_scene)
    {
        List<PlayableDirector> intros = new List<PlayableDirector>();
        foreach (GameObject root in a_scene.GetRootGameObjects())
        {
            foreach (PlayableDirector director in root.GetComponentsInChildren<PlayableDirector>())
            {
                if (director.playOnAwake && director.playableAsset != null)
                {
                    intros.Add(director);
                }
            }
        }

        if (intros.Count == 0)
        {
            return false;
        }

        string flag = IntroSeenFlag(a_scene.name);
        if (!GameFlags.IsSet(flag))
        {
            GameFlags.Set(flag);
            return true;
        }

        foreach (PlayableDirector director in intros)
        {
            director.time = director.duration;
            director.Evaluate();
            director.Stop();
        }
        return false;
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

        // The first time the intro cutscene places the player itself.
        bool isIntroPlaying = PlayIntroOnce(a_scene);
        SceneArrival point = SceneArrival.Find(arrivalId);
        if (point != null && !isIntroPlaying)
        {
            RoomDoor.MovePlayer(player, point.transform.position);
        }

        // The intro already started before the player listened for it: hold the player until it ends
        // (its director's stopped event lets them go).
        if (isIntroPlaying && player.currentPlayerState != PlayerState.cutscene)
        {
            player.EnterCutscene(null);
        }
        onArrived?.Invoke(player);
    }
}
