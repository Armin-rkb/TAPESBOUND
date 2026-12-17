using UnityEngine;
using UnityEngine.Playables;

public class TimelineManager : MonoBehaviour
{
    public static TimelineManager instance;
    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("Create instance!");
        }
        else
        {
            instance = this;
        }
    }

    [SerializeField]
    private PlayableDirector playableDirector = null;

    // Every cutscene playing in the scene waits for its dialogue (a scene can have several timelines).
    public void PauseTimeline()
    {
        SetSpeed(0);
    }

    public void ResumeTimeline()
    {
        SetSpeed(1);
    }

    private void SetSpeed(double a_speed)
    {
        foreach (PlayableDirector director in FindObjectsByType<PlayableDirector>(FindObjectsSortMode.None))
        {
            if (director.playableGraph.IsValid() && (director.state == PlayState.Playing || director == playableDirector))
            {
                director.playableGraph.GetRootPlayable(0).SetSpeed(a_speed);
            }
        }
    }
}
