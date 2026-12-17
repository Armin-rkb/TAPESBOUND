using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Asks "Continue / New game / Acts" in the text box on the first screen ("New game / Acts" without a save).
/// Acts opens the act select, answering No there comes back here.
/// Works with touch (tap an option) and keys or a controller (pick one, confirm with Space or A).
/// </summary>
public static class ContinuePrompt
{
    public const string Question = "There is a saved game.";
    public const string NoSaveQuestion = "Start a new game?";
    public const string ContinueOption = "Continue";
    public const string NewGameOption = "New game";
    public const string ActsOption = "Acts";

    private enum Answer { Continue, NewGame, Acts }

    // Above the screen fader.
    private const int OnTopOrder = 1000;

    /// <summary>
    /// True after Continue was picked: the saved scene is loading, the current one should stop.
    /// </summary>
    public static bool IsLoadingSave { get; private set; }

    /// <summary>
    /// Ask and wait for the answer. Picking Continue loads the save; New game deletes it and the
    /// current scene goes on; an act from Acts starts that act. Does nothing without a text box.
    /// </summary>
    public static IEnumerator Ask()
    {
        IsLoadingSave = false;
        if (DialogueManager.instance == null)
        {
            yield break;
        }

        // The first screen is black, the text box goes on top of it while asking.
        Canvas canvas = DialogueManager.instance.dialogueBox != null ? DialogueManager.instance.dialogueBox.GetComponentInParent<Canvas>(true) : null;
        canvas = canvas != null ? canvas.rootCanvas : null;
        int sortingOrder = canvas != null ? canvas.sortingOrder : 0;
        if (canvas != null)
        {
            canvas.sortingOrder = OnTopOrder;
        }

        while (true)
        {
            Answer? answer = null;
            DialogueOptions prompt = SaveGame.HasSave
                ? Create(() => answer = Answer.Continue, () => answer = Answer.NewGame, () => answer = Answer.Acts)
                : CreateWithoutSave(() => answer = Answer.NewGame, () => answer = Answer.Acts);
            DialogueManager.instance.EnqueueDialogue(prompt);
            yield return new WaitUntil(() => answer.HasValue && !DialogueManager.instance.IsOpen);
            Object.Destroy(prompt);

            if (answer.Value == Answer.Acts)
            {
                // Pick an act, or answer No and get this question again.
                ActSelect.Ask();
                yield return new WaitUntil(() => !DialogueManager.instance.IsOpen);
                if (ActSelect.IsStarting)
                {
                    IsLoadingSave = true;
                    break;
                }
                continue;
            }

            if (answer.Value == Answer.Continue && SaveGame.Continue())
            {
                IsLoadingSave = true;
            }
            else if (SaveGame.HasSave)
            {
                SaveGame.NewGame(false);
            }
            break;
        }

        if (canvas != null)
        {
            canvas.sortingOrder = sortingOrder;
        }
    }

    /// <summary>
    /// The question in the same style as every other choice in the game.
    /// </summary>
    public static DialogueOptions Create(UnityAction a_onContinue, UnityAction a_onNewGame, UnityAction a_onActs = null)
    {
        DialogueOptions prompt = NewPrompt(Question);
        List<DialogueOptions.Options> options = new List<DialogueOptions.Options>
        {
            CreateOption(ContinueOption, a_onContinue),
            CreateOption(NewGameOption, a_onNewGame)
        };
        if (a_onActs != null)
        {
            options.Add(CreateOption(ActsOption, a_onActs));
        }
        prompt.optionsInfo = options.ToArray();
        return prompt;
    }

    /// <summary>
    /// The first question of a game without a save: from the start, or pick an act.
    /// </summary>
    public static DialogueOptions CreateWithoutSave(UnityAction a_onNewGame, UnityAction a_onActs)
    {
        DialogueOptions prompt = NewPrompt(NoSaveQuestion);
        prompt.optionsInfo = new[] { CreateOption(NewGameOption, a_onNewGame), CreateOption(ActsOption, a_onActs) };
        return prompt;
    }

    private static DialogueOptions NewPrompt(string a_text)
    {
        DialogueOptions prompt = ScriptableObject.CreateInstance<DialogueOptions>();
        prompt.name = "Continue Prompt";
        prompt.dialogueEvents = new DialogueEvent.Event[0];
        prompt.dialogueInfo = new[] { new DialogueBase.Info { text = a_text } };
        return prompt;
    }

    private static DialogueOptions.Options CreateOption(string a_name, UnityAction a_onPick)
    {
        DialogueOptions.Options option = new DialogueOptions.Options { buttonName = a_name, buttonEvent = new UnityEvent() };
        option.buttonEvent.AddListener(a_onPick);
        return option;
    }
}
