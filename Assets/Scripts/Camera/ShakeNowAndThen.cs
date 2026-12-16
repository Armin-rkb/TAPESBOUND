using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shakes the screen every now and then while the conditions are met, like the bangs in MC's house
/// that go on until he leaves it. Waits while a text box or a cutscene is on.
/// </summary>
public class ShakeNowAndThen : MonoBehaviour
{
    [Tooltip("Empty uses the ScreenShake on the main camera.")]
    [SerializeField] private ScreenShake screenShake = null;
    [Tooltip("Played with every shake. Optional.")]
    [SerializeField] private AudioClip sound = null;

    [Tooltip("Seconds between two shakes, picked at random between x and y.")]
    [SerializeField] private Vector2 interval = new Vector2(6f, 12f);
    [SerializeField] private float duration = 0.5f;

    [Tooltip("All conditions must be true to keep shaking.")]
    [SerializeField] private List<DialogueCondition> conditions = new List<DialogueCondition>();

    private float nextShake = 0f;
    private PlayerController player = null;

    private void Start()
    {
        if (screenShake == null && Camera.main != null)
        {
            screenShake = Camera.main.GetComponent<ScreenShake>();
        }
        nextShake = Time.time + NextInterval(interval, Random.value);
    }

    private void Update()
    {
        if (Time.time < nextShake)
        {
            return;
        }

        // Not in the middle of a conversation or a cutscene, try again a little later.
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerController>();
        }
        if (player != null && player.currentPlayerState != PlayerState.normal)
        {
            nextShake = Time.time + 1f;
            return;
        }

        nextShake = Time.time + NextInterval(interval, Random.value);
        if (screenShake != null && DialogueCondition.AllMet(conditions))
        {
            screenShake.Shake(duration);
            DialogueManager.PlaySound(sound);
        }
    }

    /// <summary>
    /// The wait before the next shake: a_random (0 to 1) picks a time between a_interval.x and a_interval.y.
    /// </summary>
    public static float NextInterval(Vector2 a_interval, float a_random)
    {
        float min = Mathf.Max(0.1f, Mathf.Min(a_interval.x, a_interval.y));
        float max = Mathf.Max(min, Mathf.Max(a_interval.x, a_interval.y));
        return Mathf.Lerp(min, max, Mathf.Clamp01(a_random));
    }
}
