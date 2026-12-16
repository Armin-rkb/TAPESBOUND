using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Asks "Continue / New game" in the text box on the first screen when there is a saved game.
/// Works with touch (tap an option) and keys or a controller (pick one, confirm with Space or A).
/// </summary>
public static class ContinuePrompt
{
    public const string Question = "There is a saved game.";
    public const string ContinueOption = "Continue";
    public const string NewGameOption = "New game";

    /// <summary>
    /// True after Continue was picked: the saved scene is loading, the current one should stop.
    /// </summary>
    public static bool IsLoadingSave { get; private set; }

    /// <summary>
    /// Ask and wait for the answer. Picking Continue loads the save; New game deletes it and the
    /// current scene goes on. Does nothing without a save or a text box.
    /// </summary>
    public static IEnumerator Ask()
    {
        IsLoadingSave = false;
        if (!SaveGame.HasSave || DialogueManager.instance == null)
        {
            yield break;
        }

        bool? isContinuing = null;
        DialogueOptions prompt = Create(() => isContinuing = true, () => isContinuing = false);
        DialogueManager.instance.EnqueueDialogue(prompt);

        yield return new WaitUntil(() => isContinuing.HasValue && !DialogueManager.instance.IsOpen);
        Object.Destroy(prompt);

        if (isContinuing.Value && SaveGame.Continue())
        {
            IsLoadingSave = true;
        }
        else
        {
            SaveGame.NewGame(false);
        }
    }

    /// <summary>
    /// The question in the same style as every other choice in the game.
    /// </summary>
    public static DialogueOptions Create(UnityAction a_onContinue, UnityAction a_onNewGame)
    {
        DialogueOptions prompt = ScriptableObject.CreateInstance<DialogueOptions>();
        prompt.name = "Continue Prompt";
        prompt.dialogueEvents = new DialogueEvent.Event[0];
        prompt.dialogueInfo = new[] { new DialogueBase.Info { text = Question } };
        prompt.optionsInfo = new[]
        {
            CreateOption(ContinueOption, a_onContinue),
            CreateOption(NewGameOption, a_onNewGame)
        };
        return prompt;
    }

    private static DialogueOptions.Options CreateOption(string a_name, UnityAction a_onPick)
    {
        DialogueOptions.Options option = new DialogueOptions.Options { buttonName = a_name, buttonEvent = new UnityEvent() };
        option.buttonEvent.AddListener(a_onPick);
        return option;
    }
}
