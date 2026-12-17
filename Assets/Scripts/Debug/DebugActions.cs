using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// What the debug menu can do to the game, in small pieces that can be tested on their own.
/// For testing only: none of this is reachable without opening the debug menu.
/// </summary>
public static class DebugActions
{
    public static readonly float[] GameSpeeds = { 1f, 2f, 4f };

    public static bool WalkThroughWalls { get; private set; }
    public static bool FastWalk => PlayerMovement.SpeedMultiplier > 1f;
    public static bool FastText => DialogueManager.TypingDelayMultiplier <= 0f;
    public static bool Muted => AudioListener.volume <= 0f;

    // Start every play session without cheats (also when domain reload is disabled).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAll()
    {
        WalkThroughWalls = false;
        PlayerMovement.SpeedMultiplier = 1f;
        DialogueManager.TypingDelayMultiplier = 1f;
        Time.timeScale = 1f;
        AudioListener.volume = 1f;
    }

    // ---------------------------------------------------------------- story

    /// <summary>
    /// Every flag worth listing: the ones the game uses (catalog) and the ones set right now.
    /// </summary>
    public static List<string> KnownFlags(IEnumerable<string> a_catalogFlags)
    {
        HashSet<string> flags = new HashSet<string>(a_catalogFlags ?? Enumerable.Empty<string>());
        flags.UnionWith(GameFlags.All);
        flags.Remove("");
        return flags.OrderBy(a => a).ToList();
    }

    public static void ToggleFlag(string a_flag)
    {
        GameFlags.Set(a_flag, !GameFlags.IsSet(a_flag));
    }

    public static void StartQuest(Quest a_quest)
    {
        QuestManager.StartQuest(a_quest, false);
    }

    /// <summary>
    /// One step further: the current objective gets one more, a flag objective gets its flag.
    /// Starts the quest when it isn't yet.
    /// </summary>
    public static void AdvanceQuest(Quest a_quest)
    {
        QuestProgress progress = QuestManager.GetProgress(a_quest);
        if (progress == null)
        {
            QuestManager.StartQuest(a_quest, false);
            progress = QuestManager.GetProgress(a_quest);
        }
        if (progress == null || progress.State != QuestState.Active)
        {
            return;
        }

        QuestObjective objective = a_quest.Objectives.Count > progress.CurrentObjectiveIndex && progress.CurrentObjectiveIndex >= 0 ? a_quest.Objectives[progress.CurrentObjectiveIndex] : null;
        if (objective != null && objective.type == QuestObjectiveType.Flag)
        {
            GameFlags.Set(objective.target);
        }
        else
        {
            QuestManager.AdvanceObjective(a_quest, "", 1);
        }
    }

    public static void CompleteQuest(Quest a_quest)
    {
        QuestManager.CompleteQuest(a_quest, false);
    }

    public static void ResetQuest(Quest a_quest)
    {
        QuestManager.Forget(a_quest);
    }

    // ---------------------------------------------------------------- things

    public static void GiveItem(Item a_item)
    {
        DialogueCommand.GiveItem(a_item, 1, true);
    }

    public static void TakeItem(Item a_item)
    {
        DialogueCommand.TakeItem(a_item, 1, true);
    }

    public static void ChangeMoney(int a_amount)
    {
        PlayerInventory inventory = PlayerInventory.Current;
        if (inventory == null)
        {
            return;
        }
        if (a_amount >= 0)
        {
            inventory.AddMoney(a_amount);
        }
        else
        {
            inventory.SpendMoney(Mathf.Min(-a_amount, inventory.Money));
        }
    }

    public static void ToggleParty(CharacterProfile a_character)
    {
        if (PartyManager.IsInParty(a_character))
        {
            PartyManager.Leave(a_character, false);
        }
        else
        {
            PartyManager.Join(a_character, false);
        }
    }

    public static PlayerOutfit NextOutfit(PlayerOutfit a_outfit)
    {
        return a_outfit == PlayerOutfit.Pajama ? PlayerOutfit.Default : PlayerOutfit.Pajama;
    }

    // ---------------------------------------------------------------- time

    /// <summary>
    /// The game speed after a_speed: 1x, 2x, 4x and round again.
    /// </summary>
    public static float NextGameSpeed(float a_speed)
    {
        int index = System.Array.IndexOf(GameSpeeds, a_speed);
        return GameSpeeds[(index + 1) % GameSpeeds.Length];
    }

    public static void SetGameSpeed(float a_speed)
    {
        Time.timeScale = a_speed;
    }

    public static void SetFastText(bool a_isOn)
    {
        DialogueManager.TypingDelayMultiplier = a_isOn ? 0f : 1f;
    }

    public static void SetFastWalk(bool a_isOn)
    {
        PlayerMovement.SpeedMultiplier = a_isOn ? 2.5f : 1f;
    }

    public static void SetMuted(bool a_isMuted)
    {
        AudioListener.volume = a_isMuted ? 0f : 1f;
    }

    /// <summary>
    /// The player's collider turns into a trigger: walls let them through, doors still notice them.
    /// </summary>
    public static void SetWalkThroughWalls(bool a_isOn)
    {
        WalkThroughWalls = a_isOn;
        ApplyWalkThroughWalls();
    }

    public static void ApplyWalkThroughWalls()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player != null && player.TryGetComponent(out BoxCollider2D body))
        {
            body.isTrigger = WalkThroughWalls;
        }
    }

    public static void SkipDialogue()
    {
        if (DialogueManager.instance != null)
        {
            DialogueManager.instance.SkipConversation();
        }
    }

    /// <summary>
    /// Close the text box and jump to the last moment of every cutscene playing, so what happens at its
    /// very end (like starting a quest) still happens.
    /// </summary>
    public static void SkipCutscene()
    {
        SkipDialogue();
        foreach (PlayableDirector director in Object.FindObjectsByType<PlayableDirector>(FindObjectsSortMode.None))
        {
            if (director.state == PlayState.Playing && director.playableGraph.IsValid())
            {
                director.time = System.Math.Max(director.time, director.duration - 0.25);
                director.playableGraph.GetRootPlayable(0).SetSpeed(1);
            }
        }
    }

    // ---------------------------------------------------------------- acts

    /// <summary>
    /// The act a_scene belongs to: the last act that starts at or before it in the build list.
    /// </summary>
    public static ActList.Act ActOfScene(IList<ActList.Act> a_acts, IList<string> a_buildScenes, string a_scene)
    {
        int sceneIndex = a_buildScenes.IndexOf(a_scene);
        ActList.Act result = null;
        int best = -1;
        foreach (ActList.Act act in a_acts)
        {
            int index = a_buildScenes.IndexOf(act.scene);
            if (index >= 0 && index <= sceneIndex && index > best)
            {
                best = index;
                result = act;
            }
        }
        return result;
    }
}
