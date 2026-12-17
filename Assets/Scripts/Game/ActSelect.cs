using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Go to an act: "Which act?", then "Go to Act 1: Bald & Beautiful?" Yes / No in the text box.
/// Yes starts the act with the game as it is at that act's start (see ActList) and autosaves from there.
/// Opened from the menu (Acts) and from the first screen.
/// </summary>
public static class ActSelect
{
    public const string Question = "Which act?";
    public const string ConfirmQuestion = "Go to {0}?";

    // The act picked in the text box, it starts when the text box closes.
    private static ActList.Act pendingAct = null;

    /// <summary>
    /// True from picking Yes until the act's scene loads: the current scene should stop what it does.
    /// </summary>
    public static bool IsStarting => pendingAct != null;

    // The scene of the act just started, so it skips the first screen (tap to start, Continue / New game).
    private static string justStarted = null;

    /// <summary>
    /// True once, in the first scene of an act started from the act select.
    /// </summary>
    public static bool ConsumeJustStarted(string a_scene)
    {
        bool result = justStarted != null && justStarted == a_scene;
        justStarted = null;
        return result;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        pendingAct = null;
        justStarted = null;
        DialogueManager.onDialogueExit -= StartPendingAct;
    }

    /// <summary>
    /// Ask which act to go to. Does nothing without acts or a text box.
    /// </summary>
    public static void Ask()
    {
        ActList list = ActList.Load();
        if (list == null || DialogueManager.instance == null)
        {
            Debug.LogWarning("No act list in Resources or no text box in this scene.");
            return;
        }

        DialogueManager.instance.EnqueueDialogue(Create(list.acts));
    }

    /// <summary>
    /// The question with an option per act (as many as fit), each asking to confirm.
    /// </summary>
    public static DialogueOptions Create(IList<ActList.Act> a_acts)
    {
        DialogueOptions question = NewOptions(Question);
        List<DialogueOptions.Options> options = new List<DialogueOptions.Options>();
        foreach (ActList.Act act in a_acts)
        {
            if (act == null || options.Count >= DialogueOptions.MaxOptions)
            {
                continue;
            }
            options.Add(new DialogueOptions.Options { buttonName = act.buttonName, nextDialogue = CreateConfirm(act), buttonEvent = new UnityEvent() });
        }
        question.optionsInfo = options.ToArray();
        return question;
    }

    public static DialogueOptions CreateConfirm(ActList.Act a_act)
    {
        DialogueOptions confirm = NewOptions(string.Format(ConfirmQuestion, a_act.title));
        UnityEvent yes = new UnityEvent();
        yes.AddListener(() => Choose(a_act));
        confirm.optionsInfo = new[]
        {
            new DialogueOptions.Options { buttonName = "Yes", buttonEvent = yes },
            new DialogueOptions.Options { buttonName = "No", buttonEvent = new UnityEvent() }
        };
        return confirm;
    }

    private static DialogueOptions NewOptions(string a_text)
    {
        DialogueOptions options = ScriptableObject.CreateInstance<DialogueOptions>();
        options.name = "Act Select";
        options.dialogueEvents = new DialogueEvent.Event[0];
        options.dialogueInfo = new[] { new DialogueBase.Info { text = a_text } };
        return options;
    }

    // Start once the text box has closed.
    private static void Choose(ActList.Act a_act)
    {
        pendingAct = a_act;
        DialogueManager.onDialogueExit -= StartPendingAct;
        DialogueManager.onDialogueExit += StartPendingAct;
    }

    private static void StartPendingAct()
    {
        DialogueManager.onDialogueExit -= StartPendingAct;
        ActList.Act act = pendingAct;
        pendingAct = null;
        if (act != null)
        {
            Begin(act);
        }
    }

    /// <summary>
    /// Set the game to the act's start and load its scene. a_load false only sets the state (for tests).
    /// </summary>
    public static void Begin(ActList.Act a_act, bool a_load = true)
    {
        SaveGame.NewGame(false);
        SaveGame.AutosaveBlocked = false;

        foreach (string flag in a_act.flags)
        {
            GameFlags.Set(flag);
        }
        if (a_act.items.Count > 0 || a_act.money > 0)
        {
            PlayerInventory.Restore(a_act.items, a_act.money);
        }
        foreach (Quest quest in a_act.quests)
        {
            QuestManager.StartQuest(quest, false);
        }
        if (a_act.party.Count > 0)
        {
            PartyManager.Restore(a_act.party, a_act.party);
        }
        if (a_act.setOutfit)
        {
            PlayerController.SetOutfit(a_act.outfit);
        }

        if (a_load)
        {
            justStarted = a_act.scene;
            ScreenTransition.LoadScene(a_act.scene, a_act.arrival);
        }
    }
}
