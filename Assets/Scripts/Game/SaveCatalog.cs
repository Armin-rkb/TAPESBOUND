using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every asset a saved game can point to (items, quests and characters) with a key that never changes,
/// so a save keeps working when an asset is renamed or moved. The key is the asset's GUID.
/// The editor fills this in by itself (see SaveCatalogBuilder), there's nothing to set up by hand.
/// </summary>
[CreateAssetMenu(fileName = "SaveCatalog", menuName = "Save/Save Catalog", order = 0)]
public class SaveCatalog : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public string key;
        public ScriptableObject asset;
    }

    // Loaded from Assets/Resources.
    public const string ResourcePath = "SaveCatalog";

    [SerializeField] private List<Entry> entries = new List<Entry>();

    private Dictionary<string, ScriptableObject> assetsByKey = null;
    private Dictionary<ScriptableObject, string> keysByAsset = null;

    private static SaveCatalog loaded = null;

    public IReadOnlyList<Entry> Entries => entries;

    /// <summary>
    /// The catalog of the game, null when it doesn't exist yet.
    /// </summary>
    public static SaveCatalog Instance
    {
        get
        {
            if (loaded == null)
            {
                loaded = Resources.Load<SaveCatalog>(ResourcePath);
            }
            return loaded;
        }
    }

    /// <summary>
    /// The kinds of assets a save can point to.
    /// </summary>
    public static bool IsSaveable(Object a_asset)
    {
        return a_asset is Item || a_asset is Quest || a_asset is CharacterProfile;
    }

    public void SetEntries(List<Entry> a_entries)
    {
        entries = a_entries ?? new List<Entry>();
        assetsByKey = null;
        keysByAsset = null;
    }

    /// <summary>
    /// The key of an asset, null when it isn't in the catalog.
    /// </summary>
    public string GetKey(ScriptableObject a_asset)
    {
        if (a_asset == null)
        {
            return null;
        }

        BuildLookup();
        keysByAsset.TryGetValue(a_asset, out string key);
        return key;
    }

    /// <summary>
    /// The asset with this key, null when it isn't in the catalog or is something else than a T.
    /// </summary>
    public T Find<T>(string a_key) where T : ScriptableObject
    {
        if (string.IsNullOrEmpty(a_key))
        {
            return null;
        }

        BuildLookup();
        assetsByKey.TryGetValue(a_key, out ScriptableObject asset);
        return asset as T;
    }

    private void BuildLookup()
    {
        if (assetsByKey != null)
        {
            return;
        }

        assetsByKey = new Dictionary<string, ScriptableObject>();
        keysByAsset = new Dictionary<ScriptableObject, string>();
        foreach (Entry entry in entries)
        {
            if (entry == null || entry.asset == null || string.IsNullOrEmpty(entry.key) || assetsByKey.ContainsKey(entry.key))
            {
                continue;
            }

            assetsByKey.Add(entry.key, entry.asset);
            keysByAsset[entry.asset] = entry.key;
        }
    }
}
