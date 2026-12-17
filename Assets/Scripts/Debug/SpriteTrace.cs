using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// For testing a web build from the browser console: writes down the sprite every character shows,
/// frame by frame, and logs it as a list, e.g. to check a walk cycle or that no frame of the wrong
/// clothes shows up.
/// unityInstance.SendMessage("Save Game", "TraceSprites", "3")   (seconds, then it logs by itself)
/// </summary>
[DefaultExecutionOrder(10001)]
public class SpriteTrace : MonoBehaviour
{
    private class Track
    {
        public SpriteRenderer renderer;
        public string label;
        public readonly List<string> frames = new List<string>();
    }

    private readonly List<Track> tracks = new List<Track>();
    private float endTime = 0f;
    private int frameCount = 0;

    public static void Begin(float a_seconds)
    {
        SpriteTrace trace = new GameObject("Sprite Trace").AddComponent<SpriteTrace>();
        DontDestroyOnLoad(trace.gameObject);
        trace.endTime = Time.unscaledTime + a_seconds;
    }

    // The characters: the player, party members, people and the stand-ins cutscenes move around.
    private void FindRenderers()
    {
        foreach (SpriteRenderer spriteRenderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (tracks.Exists(a_track => a_track.renderer == spriteRenderer))
            {
                continue;
            }
            bool isCharacter = spriteRenderer.GetComponent<PlayerController>() != null || spriteRenderer.GetComponent<Follower>() != null
                               || spriteRenderer.GetComponent<NPC>() != null || spriteRenderer.GetComponent<Animator>() != null
                               || spriteRenderer.name == "MBK";
            if (!isCharacter)
            {
                continue;
            }

            Track track = new Track { renderer = spriteRenderer, label = spriteRenderer.name };
            for (int i = 0; i < frameCount; i++)
            {
                track.frames.Add("-");
            }
            tracks.Add(track);
        }
    }

    private void LateUpdate()
    {
        FindRenderers();
        foreach (Track track in tracks)
        {
            SpriteRenderer spriteRenderer = track.renderer;
            if (spriteRenderer == null || !spriteRenderer.enabled || !spriteRenderer.gameObject.activeInHierarchy)
            {
                track.frames.Add("-");
                continue;
            }
            string sprite = spriteRenderer.sprite != null ? spriteRenderer.sprite.name : "none";
            Color color = spriteRenderer.color;
            track.frames.Add(sprite + (spriteRenderer.flipX ? " flip" : "")
                             + (color != Color.white ? " tint " + ColorUtility.ToHtmlStringRGB(color) : "")
                             + " @" + spriteRenderer.transform.position.ToString("0.00"));
        }
        frameCount++;

        if (Time.unscaledTime >= endTime)
        {
            Debug.Log(Describe());
            Destroy(gameObject);
        }
    }

    // One line per change: "frames 12-19 (8): MC_PJ_Movement_Down_1 @(1.00, 2.00, 0.00)" (positions of the first frame).
    private string Describe()
    {
        StringBuilder builder = new StringBuilder("SpriteTrace " + frameCount + " frames");
        foreach (Track track in tracks)
        {
            builder.Append("\n== ").Append(track.label);
            int start = 0;
            for (int i = 1; i <= track.frames.Count; i++)
            {
                if (i == track.frames.Count || StripPosition(track.frames[i]) != StripPosition(track.frames[start]))
                {
                    builder.Append("\n").Append(start).Append("-").Append(i - 1).Append(" (").Append(i - start).Append("): ").Append(track.frames[start]);
                    start = i;
                }
            }
        }
        return builder.ToString();
    }

    private static string StripPosition(string a_frame)
    {
        int at = a_frame.IndexOf(" @");
        return at >= 0 ? a_frame.Substring(0, at) : a_frame;
    }
}
