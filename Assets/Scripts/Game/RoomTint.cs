using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Darkness for the people in a dark room. The room's art is drawn dark, the characters are not: this
/// tints the player, the party and the people of the scene with the room's light, every frame, so it
/// also reaches someone who walks in or joins later. Turn the light on with SetLit (from a dialogue or
/// cutscene) and everybody fades back to their own colours; they get them back too when this goes away.
/// </summary>
[DefaultExecutionOrder(9000)]
public class RoomTint : MonoBehaviour
{
    [Tooltip("Multiplied with the colour of every character. White is no change.")]
    [SerializeField] private Color darkTint = new Color(0.5f, 0.56f, 0.82f, 1f);
    [SerializeField] private bool startLit = false;
    [Tooltip("Seconds to fade between dark and lit.")]
    [SerializeField] private float fadeTime = 0.5f;

    private class Tinted
    {
        public Color baseColor;
        public Color applied;
    }

    private readonly Dictionary<SpriteRenderer, Tinted> tinted = new Dictionary<SpriteRenderer, Tinted>();
    private float light = 0f;
    private float targetLight = 0f;

    public Color CurrentTint => Color.Lerp(darkTint, Color.white, light);

    private void Awake()
    {
        light = targetLight = startLit ? 1f : 0f;
    }

    // Dark from the first frame on.
    private void Start()
    {
        Tint();
    }

    /// <summary>
    /// Light the room up (true) or make it dark again.
    /// </summary>
    public void SetLit(bool a_isLit)
    {
        targetLight = a_isLit ? 1f : 0f;
    }

    /// <summary>
    /// a_color as it shows under a_tint (alpha untouched).
    /// </summary>
    public static Color Apply(Color a_color, Color a_tint)
    {
        return new Color(a_color.r * a_tint.r, a_color.g * a_tint.g, a_color.b * a_tint.b, a_color.a);
    }

    // After animations and cutscenes set colours this frame.
    private void LateUpdate()
    {
        light = fadeTime > 0f ? Mathf.MoveTowards(light, targetLight, Time.deltaTime / fadeTime) : targetLight;
        Tint();
    }

    private void Tint()
    {
        Color tint = CurrentTint;

        foreach (SpriteRenderer character in FindCharacters())
        {
            if (!tinted.TryGetValue(character, out Tinted state))
            {
                state = new Tinted { baseColor = character.color };
                tinted.Add(character, state);
            }
            else if (character.color != state.applied)
            {
                // Something else changed the colour (a fade in a cutscene): that is the new own colour.
                state.baseColor = character.color;
            }
            state.applied = Apply(state.baseColor, tint);
            character.color = state.applied;
        }
    }

    private void OnDisable()
    {
        foreach (KeyValuePair<SpriteRenderer, Tinted> pair in tinted)
        {
            if (pair.Key != null && pair.Key.color == pair.Value.applied)
            {
                pair.Key.color = pair.Value.baseColor;
            }
        }
        tinted.Clear();
    }

    // The player, party members and people: whoever has a SpriteRenderer and is one of those.
    private static List<SpriteRenderer> FindCharacters()
    {
        List<SpriteRenderer> characters = new List<SpriteRenderer>();
        foreach (PlayerController player in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            AddRenderers(player, characters);
        }
        foreach (Follower follower in FindObjectsByType<Follower>(FindObjectsSortMode.None))
        {
            AddRenderers(follower, characters);
        }
        foreach (NPC npc in FindObjectsByType<NPC>(FindObjectsSortMode.None))
        {
            AddRenderers(npc, characters);
        }
        return characters;
    }

    private static void AddRenderers(Component a_character, List<SpriteRenderer> a_list)
    {
        foreach (SpriteRenderer spriteRenderer in a_character.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!a_list.Contains(spriteRenderer))
            {
                a_list.Add(spriteRenderer);
            }
        }
    }
}
