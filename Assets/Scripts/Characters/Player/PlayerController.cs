using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;

public enum PlayerState
{
    normal,
    menu,
    dialogue,
    cutscene,
    questLog
}

public enum PlayerOutfit
{
    Default,
    Pajama,
    Scuba,
    Doctor,
    Eskimo
}

public class PlayerController : MonoBehaviour
{
    public static Vector3 GetPosition => GetInstance().transform.position;
    private static PlayerController GetInstance() 
    {
        if (instance == null)
        {
            instance = FindAnyObjectByType<PlayerController>();
        }

        return instance;
    }
    private static PlayerController instance;

    // An outfit put on during the game, worn in the next scenes too (set by the SetOutfit command or a save).
    private static PlayerOutfit? carriedOutfit = null;

    // Start every play session in the outfits set in the scenes (also when domain reload is disabled).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetOutfit()
    {
        carriedOutfit = null;
    }

    /// <summary>
    /// Change clothes, e.g. from the pajamas into the normal outfit. The player keeps it on in the next scenes.
    /// </summary>
    public static void SetOutfit(PlayerOutfit a_outfit)
    {
        carriedOutfit = a_outfit;
        PlayerController player = GetInstance();
        if (player != null)
        {
            player.currentOutfit = a_outfit;
        }
    }

    /// <summary>
    /// The outfit the player wears in the next scene, null when that scene decides.
    /// </summary>
    public static PlayerOutfit? CarriedOutfit => carriedOutfit;

    // Name used for {player} in dialogue.
    public static string PlayerName
    {
        get
        {
            PlayerController player = GetInstance();
            if (player != null && player.playerCharacterProfile != null && !string.IsNullOrEmpty(player.playerCharacterProfile.characterName))
            {
                return player.playerCharacterProfile.characterName;
            }
            return "You";
        }
    }

    [Header("Character Stats")]
    public CharacterProfile playerCharacterProfile;

    [Header("References:")]
    public SpriteRenderer spriteRenderer = null;
    public Animator animator = null;
    public Rigidbody2D rb = null;
    public PlayerInput playerInput = null;
    [SerializeField] private PlayerMovement playerMovement = null;
    [SerializeField] private GameObject playerOptionUI = null;

    public IInteractable currentInteractable = null;

    [Header("PlayerState")]
    public PlayerState currentPlayerState = PlayerState.normal;
    private PlayerState previousPlayerState = PlayerState.normal;
    public PlayerOutfit currentOutfit = PlayerOutfit.Default;
    private PlayerOutfit previousOutfit = PlayerOutfit.Default;

    private readonly string outfitAnimationParam = "Outfit";
    private readonly string outfitChangedAnimationParam = "OutfitChanged";

    // Free to walk around (no dialogue, menu, cutscene or scene loading).
    public bool CanMove => currentPlayerState == PlayerState.normal && playerMovement != null && playerMovement.enabled;
    public float MovementSpeed => playerMovement != null ? playerMovement.MovementSpeed : 0f;

    private void Awake()
    {
        if (carriedOutfit.HasValue)
        {
            currentOutfit = carriedOutfit.Value;
        }
        ChangeOutfit(currentOutfit);
    }

    private void Update()
    {
        // The debug menu has the controls while it is open.
        if (DebugMenu.IsOpen)
        {
            return;
        }

        // The animator is off while talking, the new clothes show once it runs again.
        if (animator.isActiveAndEnabled)
        {
            ChangeOutfit(currentOutfit);
        }

        switch (currentPlayerState)
        {
            case PlayerState.normal:
            {
                CheckInteraction();

                if (playerInput.menuKeyPressed)
                {
                    OpenMenu();
                }
                else if (playerInput.questLogKeyPressed)
                {
                    OpenQuestLog();
                }
                break;
            }
            case PlayerState.questLog:
            {
                if (playerInput.questLogKeyPressed || playerInput.menuKeyPressed)
                {
                    CloseQuestLog();
                }
                else if (playerInput.interactKeyPressed)
                {
                    QuestUI.instance.TrackSelected();
                }
                else if (playerInput.menuUpPressed)
                {
                    QuestUI.instance.MoveSelection(-1);
                }
                else if (playerInput.menuDownPressed)
                {
                    QuestUI.instance.MoveSelection(1);
                }
                break;
            }
            case PlayerState.menu:
            {
                if (playerInput.menuKeyPressed)
                {
                    CloseMenu();
                }
                else
                {
                    NavigateSelection();
                    if (playerInput.interactKeyPressed)
                    {
                        SubmitSelection();
                    }
                }
                break;
            }
            case PlayerState.dialogue:
            {
                if (DialogueManager.instance.IsShowingOptions)
                {
                    NavigateSelection();
                }
                if (playerInput.interactKeyPressed)
                {
                    DialogueManager.instance.DequeueDialogue();
                }
                break;
            }
            case PlayerState.cutscene:
            {
                break;
            }
        }
    }

    private void ChangeOutfit(PlayerOutfit newOutfit)
    {
        if (previousOutfit == newOutfit)
            return;
        
        previousOutfit = currentOutfit;
        currentOutfit = newOutfit;
        animator.SetInteger(outfitAnimationParam, (int)currentOutfit);
        // The animator uses up the trigger when it switches clothes (resetting it right away cancelled it).
        animator.SetTrigger(outfitChangedAnimationParam);
    }

    // Not every scene has a menu (the train chapter doesn't).
    public bool HasMenu => playerOptionUI != null;

    /// <summary>
    /// Close the menu if it is open, e.g. before a question from one of its entries.
    /// </summary>
    public void CloseMenuIfOpen()
    {
        if (currentPlayerState == PlayerState.menu)
        {
            CloseMenu();
        }
    }

    // The direction pushed last frame, a menu cursor moves once per push.
    private Vector2 previousNavigation = Vector2.zero;

    /// <summary>
    /// The direction to move a menu cursor this frame: once per push of the d-pad, stick or arrow keys,
    /// up/down/left/right only. Zero while nothing new is pushed.
    /// </summary>
    public static Vector2 NavigationStep(Vector2 a_move, ref Vector2 a_previous)
    {
        Vector2 direction = Vector2.zero;
        if (a_move.magnitude >= 0.5f)
        {
            direction = Mathf.Abs(a_move.x) > Mathf.Abs(a_move.y) ? new Vector2(Mathf.Sign(a_move.x), 0f) : new Vector2(0f, Mathf.Sign(a_move.y));
        }

        Vector2 step = direction != a_previous ? direction : Vector2.zero;
        a_previous = direction;
        return step;
    }

    // Move the cursor of the menu or the text box options. The UI's own keyboard navigation is off
    // (see Start), so the touch d-pad, controllers and keys all go through here.
    private void NavigateSelection()
    {
        Vector2 step = NavigationStep(playerInput.movementDirection, ref previousNavigation);
        if (step == Vector2.zero || EventSystem.current == null)
        {
            return;
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        Selectable current = selected != null ? selected.GetComponent<Selectable>() : null;
        if (current == null)
        {
            return;
        }

        Selectable next = step.x > 0f ? current.FindSelectableOnRight()
            : step.x < 0f ? current.FindSelectableOnLeft()
            : step.y > 0f ? current.FindSelectableOnUp()
            : current.FindSelectableOnDown();
        if (next != null && next.gameObject.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(next.gameObject);
        }
    }

    private void SubmitSelection()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        Button button = selected != null ? selected.GetComponent<Button>() : null;
        if (button != null && button.interactable)
        {
            GameAudio.Play(GameSound.Confirm);
            button.onClick.Invoke();
        }
    }

    private GameObject lastSelected = null;

    // Touching the d-pad (or anything else on screen) clears the UI selection, which hid the cursor and
    // made A pick the first option. While a menu or a choice is open the last selection comes back.
    private void LateUpdate()
    {
        bool isChoosing = currentPlayerState == PlayerState.menu || (currentPlayerState == PlayerState.dialogue && DialogueManager.instance != null && DialogueManager.instance.IsShowingOptions);
        if (!isChoosing || EventSystem.current == null)
        {
            lastSelected = null;
            return;
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null && selected.activeInHierarchy)
        {
            lastSelected = selected;
        }
        else if (lastSelected != null && lastSelected.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(lastSelected);
        }
    }

    private void Start()
    {
        // Menus are moved by NavigateSelection, the UI would move and press them a second time.
        if (EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = false;
        }
    }

    private void OpenMenu()
    {
        if (!HasMenu)
        {
            return;
        }

        GameAudio.Play(GameSound.MenuOpen);
        playerOptionUI.SetActive(true);
        EventSystem.current.SetSelectedGameObject(playerOptionUI.transform.GetChild(0).GetChild(0).gameObject);
        playerOptionUI.transform.GetChild(0).GetChild(0).GetComponent<SelectableUI>()
            .OnSelect(new BaseEventData(EventSystem.current));
        
        SwitchPlayerState(PlayerState.menu);
        LockMovement();
    }

    private void CloseMenu()
    {
        GameAudio.Play(GameSound.MenuClose);
        if (HasMenu)
        {
            // Windows opened from the menu (Goods) close with it.
            for (int i = 1; i < playerOptionUI.transform.childCount; i++)
            {
                playerOptionUI.transform.GetChild(i).gameObject.SetActive(false);
            }
            playerOptionUI.SetActive(false);
        }

        SwitchPlayerState(PlayerState.normal);
        UnlockMovement();
    }

    // Public so a menu button can open it too.
    public void OpenQuestLog()
    {
        if (QuestUI.instance == null)
        {
            return;
        }

        if (currentPlayerState == PlayerState.menu && HasMenu)
        {
            playerOptionUI.SetActive(false);
        }

        GameAudio.Play(GameSound.MenuOpen);
        QuestUI.instance.OpenLog();
        SwitchPlayerState(PlayerState.questLog);
        LockMovement();
    }

    public void CloseQuestLog()
    {
        GameAudio.Play(GameSound.MenuClose);
        if (QuestUI.instance != null)
        {
            QuestUI.instance.CloseLog();
        }

        SwitchPlayerState(PlayerState.normal);
        UnlockMovement();
    }
    
    // Change the current player state.
    public void SwitchPlayerState(PlayerState a_newState)
    {
        previousPlayerState = currentPlayerState;
        currentPlayerState = a_newState;
    }

    // Interact with an object in the world.
    private void CheckInteraction()
    {
        if (currentInteractable != null)
        {
            if (playerInput.interactKeyPressed)
            {
                Interactable.InteractAs(currentInteractable, gameObject);
            }
        }
    }

    private void DialogueEnter()
    {
        SwitchPlayerState(PlayerState.dialogue);
        LockMovement();
    }
    
    private void DialogueExit()
    {
        if (previousPlayerState == PlayerState.cutscene)
        {
            SwitchPlayerState(PlayerState.cutscene);
        }
        else
        {
            SwitchPlayerState(PlayerState.normal);
            UnlockMovement();
        }
    }

    public void EnterCutscene(PlayableDirector aDirector)
    {
        SwitchPlayerState(PlayerState.cutscene);
        LockMovement();
    }

    public void ExitCutscene(PlayableDirector aDirector)
    {
        // A cutscene can end while its last message is still on screen: read it first, then walk.
        if (DialogueManager.instance != null && DialogueManager.instance.IsOpen)
        {
            SwitchPlayerState(PlayerState.dialogue);
            previousPlayerState = PlayerState.normal;
            return;
        }

        SwitchPlayerState(PlayerState.normal);
        UnlockMovement();

        // Save where a cutscene left things, so Continue comes back after it.
        SaveGame.RequestAutosave();
    }

    public void LockMovement()
    {
        // Show the current pose before freezing: a cutscene that starts as the scene loads would
        // otherwise freeze the player before the animator ever set a sprite (invisible in the City).
        if (animator.isActiveAndEnabled)
        {
            animator.Update(0f);
        }
        playerMovement.StopMove();
        playerMovement.enabled = false;
        animator.enabled = false;
    }

    public void UnlockMovement()
    {
        animator.enabled = true;
        playerMovement.enabled = true;
    }

    private void OnEnable()
    {
        // Every cutscene of the scene holds the player while it plays (a scene can have several).
        foreach (PlayableDirector playableDirector in FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            playableDirector.played += EnterCutscene;
            playableDirector.stopped += ExitCutscene;
        }

        DialogueManager.onDialogueEnter += DialogueEnter;
        DialogueManager.onDialogueExit += DialogueExit;
    }

    private void OnDisable()
    {
        foreach (PlayableDirector playableDirector in FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            playableDirector.played -= EnterCutscene;
            playableDirector.stopped -= ExitCutscene;
        }

        DialogueManager.onDialogueEnter -= DialogueEnter;
        DialogueManager.onDialogueExit -= DialogueExit;
    }
}
