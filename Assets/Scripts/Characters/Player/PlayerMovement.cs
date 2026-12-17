using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private PlayerController playerController = null;

    [Header("Stats:")]
    [SerializeField] private float movementSpeed = 0;
    private bool isWalking;
    private Vector2 lastDirection;
    private float stepTimer = 0f;

    public float MovementSpeed => movementSpeed * SpeedMultiplier;

    /// <summary>
    /// Walk faster for testing (debug menu). 1 is normal.
    /// </summary>
    public static float SpeedMultiplier = 1f;

    public delegate void OnPlayerMove();
    public static event OnPlayerMove onPlayerMove;
    public delegate void OnPlayerStop();
    public static event OnPlayerStop onPlayerStop;

    void Update()
    {
        // Input first: animating with last frame's "walking" and this frame's empty input showed the walk
        // clip at no direction (the up frame) for one frame every time the player stopped.
        GetInput();
        FlipAnimation();
        Animate();
        PlayFootsteps();
    }

    private void PlayFootsteps()
    {
        stepTimer = isWalking ? stepTimer - Time.deltaTime : 0f;
        if (isWalking && stepTimer <= 0f)
        {
            GameAudio.PlayStep();
            stepTimer = GameAudio.StepInterval;
        }
    }

    void FixedUpdate()
    {
        if (isWalking)
        {
            Move();
        }
        else
        {
            StopMove();
        }
    }

    private void GetInput()
    {
        isWalking = false;

        if (playerController.playerInput.movementDirection.x != 0 || 
            playerController.playerInput.movementDirection.y != 0)
        {
            isWalking = true;
            lastDirection = playerController.playerInput.movementDirection;
        }
    }

    private void Move()
    {
        Vector2 velocity = playerController.playerInput.movementDirection * movementSpeed * SpeedMultiplier;
        playerController.rb.linearVelocity = PartyManager.KeepOnScreen(transform, playerController.rb.position, velocity, Time.fixedDeltaTime);
        onPlayerMove?.Invoke();
    }

    public void StopMove()
    {
        playerController.rb.linearVelocity = new Vector2(0, 0);
        onPlayerStop?.Invoke();
    }

    private void FlipAnimation()
    {
        if (isWalking)
        {
            if (playerController.playerInput.movementDirection.x > 0)
            {
                playerController.spriteRenderer.flipX = true;
            }
            else
            {
                playerController.spriteRenderer.flipX = false;
            }
        }
        else
        {
            if (lastDirection.x > 0)
            {
                playerController.spriteRenderer.flipX = true;
            }
            else
            {
                playerController.spriteRenderer.flipX = false;
            }
        }
    }

    private void Animate()
    {
        playerController.animator.SetFloat("Horizontal", playerController.playerInput.movementDirection.x);
        playerController.animator.SetFloat("Vertical", playerController.playerInput.movementDirection.y);
        playerController.animator.SetFloat("LastHorizontal", lastDirection.x);
        playerController.animator.SetFloat("LastVertical", lastDirection.y);
        playerController.animator.SetBool("IsWalking", isWalking);
    }
}
