using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Keeps Assets/Resources/SaveCatalog.asset up to date: every Item, Quest and Character in the project
/// with its GUID as key. Runs by itself when those assets change and before every build.
/// </summary>
public class SaveCatalogBuilder : AssetPostprocessor, IPreprocessBuildWithReport
{
    public const string CatalogPath = "Assets/Resources/SaveCatalog.asset";

    private static bool isRefreshQueued = false;

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport a_report)
    {
        Refresh();
    }

    [MenuItem("TAPESBOUND/Save/Refresh Save Catalog")]
    public static void RefreshFromMenu()
    {
        SaveCatalog catalog = Refresh();
        Debug.Log("Save catalog has " + catalog.Entries.Count + " assets.");
        Selection.activeObject = catalog;
    }

    [MenuItem("TAPESBOUND/Save/Delete Saved Game")]
    public static void DeleteSave()
    {
        SaveGame.Delete();
        Debug.Log("Saved game deleted.");
    }

    /// <summary>
    /// Fill the catalog with every saveable asset, creating it when needed.
    /// </summary>
    public static SaveCatalog Refresh()
    {
        SaveCatalog catalog = AssetDatabase.LoadAssetAtPath<SaveCatalog>(CatalogPath);
        if (catalog == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        List<SaveCatalog.Entry> entries = FindSaveableAssets();
        if (!IsSame(catalog.Entries, entries))
        {
            catalog.SetEntries(entries);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }
        return catalog;
    }

    public static List<SaveCatalog.Entry> FindSaveableAssets()
    {
        List<SaveCatalog.Entry> entries = new List<SaveCatalog.Entry>();
        HashSet<string> keys = new HashSet<string>();
        foreach (string type in new[] { "t:Item", "t:Quest", "t:CharacterProfile" })
        {
            foreach (string guid in AssetDatabase.FindAssets(type, new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (SaveCatalog.IsSaveable(asset) && keys.Add(guid))
                {
                    entries.Add(new SaveCatalog.Entry { key = guid, asset = asset });
                }
            }
        }

        entries.Sort((a_first, a_second) => string.CompareOrdinal(a_first.key, a_second.key));
        return entries;
    }

    private static bool IsSame(IReadOnlyList<SaveCatalog.Entry> a_current, List<SaveCatalog.Entry> a_new)
    {
        if (a_current.Count != a_new.Count)
        {
            return false;
        }

        for (int i = 0; i < a_new.Count; i++)
        {
            if (a_current[i] == null || a_current[i].key != a_new[i].key || a_current[i].asset != a_new[i].asset)
            {
                return false;
            }
        }
        return true;
    }

    private static void OnPostprocessAllAssets(string[] a_imported, string[] a_deleted, string[] a_moved, string[] a_movedFrom)
    {
        if (isRefreshQueued || !(HasAssetFile(a_imported) || HasAssetFile(a_deleted) || HasAssetFile(a_moved)))
        {
            return;
        }

        // After the import, the asset database can't be changed from inside it.
        isRefreshQueued = true;
        EditorApplication.delayCall += () =>
        {
            isRefreshQueued = false;
            Refresh();
        };
    }

    private static bool HasAssetFile(string[] a_paths)
    {
        foreach (string path in a_paths)
        {
            if (path.EndsWith(".asset") && path != CatalogPath && !path.StartsWith("ProjectSettings"))
            {
                return true;
            }
        }
        return false;
    }
}
