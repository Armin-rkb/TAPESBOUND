using UnityEngine;

/// <summary>
/// Where the player comes out when a LevelLoader from another scene sends them here.
/// The LevelLoader's Arrival has to match the Id.
/// </summary>
public class SceneArrival : MonoBehaviour
{
    [Tooltip("Matches the Arrival of the LevelLoader that leads here, e.g. \"FromBedroom\".")]
    [SerializeField] private string id = "";

    public string Id => id;

    /// <summary>
    /// The arrival point in the open scenes with id a_id, null when there is none.
    /// </summary>
    public static SceneArrival Find(string a_id)
    {
        if (string.IsNullOrEmpty(a_id))
        {
            return null;
        }

        foreach (SceneArrival arrival in FindObjectsByType<SceneArrival>(FindObjectsSortMode.None))
        {
            if (arrival.id == a_id)
            {
                return arrival;
            }
        }

        Debug.LogWarning("No SceneArrival \"" + a_id + "\" in this scene.");
        return null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.2f);
    }
}
