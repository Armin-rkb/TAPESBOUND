using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The acts the player can jump to, from the menu ("Acts") or the first screen.
/// Add an act as one more entry: where it starts and what the game looks like at its start.
/// Lives in Resources as "Acts".
/// </summary>
[CreateAssetMenu(fileName = "Acts", menuName = "TAPESBOUND/Act List")]
public class ActList : ScriptableObject
{
    public const string ResourcePath = "Acts";

    [System.Serializable]
    public class Act
    {
        [Tooltip("On the button, keep it short: \"Act 1\".")]
        public string buttonName = "";
        [Tooltip("In the question \"Go to ...?\": \"Act 1: Bald & Beautiful\".")]
        public string title = "";
        [Tooltip("The scene the act starts in, as in the build list.")]
        public string scene = "";
        [Tooltip("SceneArrival id to start at. Empty: where the scene puts the player (and its intro plays).")]
        public string arrival = "";

        [Header("The game at the start of the act")]
        public List<string> flags = new List<string>();
        public List<Item> items = new List<Item>();
        public int money = 0;
        public List<CharacterProfile> party = new List<CharacterProfile>();
        [Tooltip("Quests that are going on at the start. Their steps follow the flags above.")]
        public List<Quest> quests = new List<Quest>();
        [Tooltip("Off: the scene's own outfit.")]
        public bool setOutfit = false;
        public PlayerOutfit outfit = PlayerOutfit.Default;
    }

    public List<Act> acts = new List<Act>();

    public static ActList Load()
    {
        return Resources.Load<ActList>(ResourcePath);
    }

    /// <summary>
    /// Checkpoints inside the acts, for the debug menu (Resources/Checkpoints).
    /// </summary>
    public static ActList LoadCheckpoints()
    {
        return Resources.Load<ActList>(CheckpointsPath);
    }

    public const string CheckpointsPath = "Checkpoints";
}
