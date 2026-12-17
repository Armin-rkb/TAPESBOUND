using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Everything a saved game remembers. Assets are stored by their SaveCatalog key.
/// </summary>
[System.Serializable]
public class SaveData
{
    [System.Serializable]
    public class QuestSave
    {
        public string key;
        public QuestState state;
        public List<int> progress = new List<int>();
    }

    public int version = SaveGame.Version;
    public string savedAt;

    public string scene;
    public bool hasPosition;
    public Vector2 position;
    public PlayerOutfit outfit;

    public List<string> flags = new List<string>();
    public List<QuestSave> quests = new List<QuestSave>();
    public List<string> party = new List<string>();
    public List<string> joinedBefore = new List<string>();
    public List<string> items = new List<string>();
    public int money;
}

/// <summary>
/// Saves the game to PlayerPrefs as JSON, which in a web build lives in the browser.
/// The game saves by itself when a scene loads and shortly after flags, quests, the party or the inventory
/// change. Continue() loads the save, NewGame() starts over.
/// </summary>
public static class SaveGame
{
    public const int Version = 1;
    public const string PrefsKey = "TAPESBOUND.save";

    // Changes that come in quickly after each other are saved once.
    public const float AutosaveDelay = 1f;

    // Static Events
    public delegate void OnSaved(SaveData a_data);
    public static event OnSaved onSaved;

    /// <summary>
    /// Stops autosaving while set, e.g. during the prologue. Continue never brings you into a cutscene.
    /// </summary>
    public static bool AutosaveBlocked { get; set; }

    public static bool HasSave => PlayerPrefs.HasKey(PrefsKey);

    // A save that was just continued: the player goes back to their spot once its scene has loaded.
    private static SaveData pendingRestore = null;
    private static bool isListening = false;
    private static SaveGameRunner runner = null;

    /// <summary>
    /// The first scene of the build list, where a new game starts.
    /// </summary>
    public static string FirstScene
    {
        get
        {
            string path = SceneUtility.GetScenePathByBuildIndex(0);
            return string.IsNullOrEmpty(path) ? SceneManager.GetActiveScene().name : Path.GetFileNameWithoutExtension(path);
        }
    }

    // Start every play session with autosave on (also when domain reload is disabled).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        AutosaveBlocked = false;
        pendingRestore = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartAutosave()
    {
        if (!isListening)
        {
            isListening = true;
            GameFlags.onFlagChanged += (a_flag, a_isSet) => RequestAutosave();
            QuestManager.onQuestStarted += a_progress => RequestAutosave();
            QuestManager.onQuestUpdated += a_progress => RequestAutosave();
            PartyManager.onPartyChanged += (a_character, a_hasJoined) => RequestAutosave();
            PlayerInventory.onInventoryChanged += RequestAutosave;
            LevelLoader.onArrived += HandleArrived;
        }

        if (runner == null)
        {
            GameObject runnerObject = new GameObject("Save Game");
            runnerObject.hideFlags = HideFlags.HideInHierarchy;
            Object.DontDestroyOnLoad(runnerObject);
            runner = runnerObject.AddComponent<SaveGameRunner>();
        }

        // The first scene doesn't come through a LevelLoader.
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            HandleArrived(player);
        }
    }

    /// <summary>
    /// Save soon, a few changes in a row are saved together.
    /// </summary>
    public static void RequestAutosave()
    {
        if (runner != null)
        {
            runner.SaveAfter(AutosaveDelay);
        }
    }

    /// <summary>
    /// Whether the game can be saved right now: there is a player, and no prologue or continue going on.
    /// </summary>
    public static bool CanSave => !AutosaveBlocked && pendingRestore == null && Object.FindAnyObjectByType<PlayerController>() != null;

    /// <summary>
    /// Save right away. Returns false when saving isn't possible now (see CanSave).
    /// </summary>
    public static bool Save()
    {
        if (!CanSave)
        {
            return false;
        }

        SaveData data = Capture();
        PlayerPrefs.SetString(PrefsKey, ToJson(data));
        PlayerPrefs.Save();
        onSaved?.Invoke(data);
        return true;
    }

    /// <summary>
    /// The saved game, null when there is none or it can't be read.
    /// </summary>
    public static SaveData Load()
    {
        return HasSave ? FromJson(PlayerPrefs.GetString(PrefsKey)) : null;
    }

    public static void Delete()
    {
        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Load the saved game: the scene it was saved in, with everything the player had. Returns false
    /// when there is no save to continue.
    /// </summary>
    public static bool Continue()
    {
        SaveData data = Load();
        if (data == null || string.IsNullOrEmpty(data.scene) || !Application.CanStreamedLevelBeLoaded(data.scene))
        {
            return false;
        }

        Apply(data);
        pendingRestore = data;
        LevelLoader.Load(data.scene);
        return true;
    }

    /// <summary>
    /// Throw the save away and start over. a_loadFirstScene false stays in the current scene, for when
    /// the game is asked on the first screen.
    /// </summary>
    public static void NewGame(bool a_loadFirstScene = true)
    {
        Delete();
        pendingRestore = null;
        GameFlags.ClearAll();
        QuestManager.ResetAll();
        PartyManager.ResetAll();
        PlayerInventory.ResetAll();
        PlayerController.ResetOutfit();

        if (a_loadFirstScene)
        {
            LevelLoader.Load(FirstScene);
        }
    }

    /// <summary>
    /// The state of the game right now.
    /// </summary>
    public static SaveData Capture(SaveCatalog a_catalog = null)
    {
        SaveCatalog catalog = a_catalog != null ? a_catalog : SaveCatalog.Instance;
        SaveData data = new SaveData();
        data.savedAt = System.DateTime.UtcNow.ToString("o");
        data.scene = SceneManager.GetActiveScene().name;

        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            data.hasPosition = true;
            data.position = player.transform.position;
            data.outfit = player.currentOutfit;
        }

        data.flags.AddRange(GameFlags.All);
        data.flags.Sort();

        foreach (QuestProgress progress in QuestManager.Quests)
        {
            string key = GetKey(catalog, progress.Quest);
            if (key == null)
            {
                continue;
            }

            SaveData.QuestSave quest = new SaveData.QuestSave { key = key, state = progress.State };
            for (int i = 0; i < progress.Quest.Objectives.Count; i++)
            {
                quest.progress.Add(progress.GetProgress(i));
            }
            data.quests.Add(quest);
        }

        AddKeys(catalog, PartyManager.Members, data.party);
        AddKeys(catalog, PartyManager.JoinedBefore, data.joinedBefore);
        AddKeys(catalog, PlayerInventory.CarriedItems, data.items);
        data.money = PlayerInventory.CarriedMoney;
        return data;
    }

    /// <summary>
    /// Put flags, quests, the party and the inventory back the way they were saved. The scene and the
    /// player's spot are done by Continue.
    /// </summary>
    public static void Apply(SaveData a_data, SaveCatalog a_catalog = null)
    {
        if (a_data == null)
        {
            return;
        }

        SaveCatalog catalog = a_catalog != null ? a_catalog : SaveCatalog.Instance;

        GameFlags.Restore(a_data.flags);

        QuestManager.ResetAll();
        foreach (SaveData.QuestSave quest in a_data.quests)
        {
            QuestManager.Restore(Find<Quest>(catalog, quest.key), quest.state, quest.progress);
        }

        PartyManager.Restore(FindAll<CharacterProfile>(catalog, a_data.party), FindAll<CharacterProfile>(catalog, a_data.joinedBefore));
        PlayerInventory.Restore(FindAll<Item>(catalog, a_data.items), a_data.money);
    }

    public static string ToJson(SaveData a_data)
    {
        return JsonUtility.ToJson(a_data);
    }

    /// <summary>
    /// Read a save, null when the text isn't one.
    /// </summary>
    public static SaveData FromJson(string a_json)
    {
        if (string.IsNullOrEmpty(a_json))
        {
            return null;
        }

        try
        {
            return JsonUtility.FromJson<SaveData>(a_json);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("The saved game can't be read: " + exception.Message);
            return null;
        }
    }

    // Continued games put the player back on their spot, then every scene load is saved.
    private static void HandleArrived(PlayerController a_player)
    {
        if (pendingRestore != null)
        {
            SaveData data = pendingRestore;
            pendingRestore = null;
            if (data.hasPosition)
            {
                RoomDoor.MovePlayer(a_player, data.position);
            }
            PlayerController.SetOutfit(data.outfit);
        }

        RequestAutosave();
    }

    private static string GetKey(SaveCatalog a_catalog, ScriptableObject a_asset)
    {
        string key = a_catalog != null ? a_catalog.GetKey(a_asset) : null;
        if (key == null && a_asset != null)
        {
            Debug.LogWarning(a_asset.name + " isn't in the SaveCatalog, it won't be saved.");
        }
        return key;
    }

    private static void AddKeys<T>(SaveCatalog a_catalog, IEnumerable<T> a_assets, List<string> a_keys) where T : ScriptableObject
    {
        foreach (T asset in a_assets)
        {
            string key = GetKey(a_catalog, asset);
            if (key != null)
            {
                a_keys.Add(key);
            }
        }
    }

    private static T Find<T>(SaveCatalog a_catalog, string a_key) where T : ScriptableObject
    {
        T asset = a_catalog != null ? a_catalog.Find<T>(a_key) : null;
        if (asset == null)
        {
            Debug.LogWarning("The saved game has something that no longer exists: " + a_key);
        }
        return asset;
    }

    private static List<T> FindAll<T>(SaveCatalog a_catalog, IEnumerable<string> a_keys) where T : ScriptableObject
    {
        List<T> assets = new List<T>();
        if (a_keys == null)
        {
            return assets;
        }

        foreach (string key in a_keys)
        {
            T asset = Find<T>(a_catalog, key);
            if (asset != null)
            {
                assets.Add(asset);
            }
        }
        return assets;
    }
}

/// <summary>
/// Runs the autosave timer for SaveGame, and saves when the game goes to the background.
/// </summary>
public class SaveGameRunner : MonoBehaviour
{
    private float saveAt = -1f;

    public void SaveAfter(float a_seconds)
    {
        saveAt = Time.unscaledTime + a_seconds;
    }

    private void Update()
    {
        if (saveAt >= 0f && Time.unscaledTime >= saveAt)
        {
            saveAt = -1f;
            SaveGame.Save();
        }
    }

    /// <summary>
    /// For testing a web build from the browser console:
    /// unityInstance.SendMessage("Save Game", "JumpToScene", "MC Livingroom|FromBedroom")
    /// The part after | is the SceneArrival to come out at and can be left out.
    /// </summary>
    public void JumpToScene(string a_sceneAndArrival)
    {
        string[] parts = a_sceneAndArrival.Split('|');
        LevelLoader.Load(parts[0], parts.Length > 1 ? parts[1] : null);
    }

    /// <summary>
    /// For testing a web build: start at a debug checkpoint by its number (from 0) or the start of its title.
    /// unityInstance.SendMessage("Save Game", "JumpToCheckpoint", "Act 1: the Banana")
    /// </summary>
    public void JumpToCheckpoint(string a_checkpoint)
    {
        ActList checkpoints = ActList.LoadCheckpoints();
        if (checkpoints == null)
        {
            return;
        }
        ActList.Act found = int.TryParse(a_checkpoint, out int index) && index >= 0 && index < checkpoints.acts.Count
            ? checkpoints.acts[index]
            : checkpoints.acts.Find(a_act => a_act.title.StartsWith(a_checkpoint, System.StringComparison.OrdinalIgnoreCase));
        if (found != null)
        {
            ActSelect.Begin(found);
        }
    }

    /// <summary>
    /// For testing a web build: put on clothes by name.
    /// unityInstance.SendMessage("Save Game", "SetOutfit", "Pajama")
    /// </summary>
    public void SetOutfit(string a_outfit)
    {
        if (System.Enum.TryParse(a_outfit, true, out PlayerOutfit outfit))
        {
            PlayerController.SetOutfit(outfit);
        }
    }

    /// <summary>
    /// For testing a web build: set a story flag, "!flag" clears it.
    /// unityInstance.SendMessage("Save Game", "SetFlag", "banana_blessed")
    /// </summary>
    public void SetFlag(string a_flag)
    {
        if (a_flag.StartsWith("!"))
        {
            GameFlags.Clear(a_flag.Substring(1));
        }
        else
        {
            GameFlags.Set(a_flag);
        }
    }

    /// <summary>
    /// For testing a web build: logs the sprite of every character, frame by frame, for a few seconds.
    /// unityInstance.SendMessage("Save Game", "TraceSprites", "3")
    /// </summary>
    public void TraceSprites(string a_seconds)
    {
        SpriteTrace.Begin(float.TryParse(a_seconds, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float seconds) ? seconds : 3f);
    }

    /// <summary>
    /// For testing a web build: logs the scene and where the player stands to the browser console.
    /// unityInstance.SendMessage("Save Game", "LogPlayer")
    /// </summary>
    public void LogPlayer()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        Debug.Log("Player in " + SceneManager.GetActiveScene().name + " at " + (player != null ? player.transform.position.ToString("0.00") : "-")
                  + ", state " + (player != null ? player.currentPlayerState.ToString() : "-")
                  + ", flags " + string.Join(",", GameFlags.All));
    }

    // Phones can close a backgrounded browser tab at any time.
    private void OnApplicationPause(bool a_isPaused)
    {
        if (a_isPaused && saveAt >= 0f)
        {
            saveAt = -1f;
            SaveGame.Save();
        }
    }

    private void OnApplicationQuit()
    {
        if (saveAt >= 0f)
        {
            SaveGame.Save();
        }
    }
}
