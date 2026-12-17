using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Fills Resources/DebugCatalog: the flags found in the dialogue, quests, scenes and timelines, and the
/// SceneArrival ids of every scene in the build. Runs before every web build.
/// </summary>
public static class DebugCatalogBuilder
{
    public const string AssetPath = "Assets/Resources/DebugCatalog.asset";

    [MenuItem("TAPESBOUND/Debug/Refresh Debug Catalog")]
    public static void RefreshFromMenu()
    {
        Refresh("editor");
    }

    public static DebugCatalog Refresh(string a_buildLabel)
    {
        DebugCatalog catalog = AssetDatabase.LoadAssetAtPath<DebugCatalog>(AssetPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<DebugCatalog>();
            AssetDatabase.CreateAsset(catalog, AssetPath);
        }

        string[] buildScenes = EditorBuildSettings.scenes.Where(a => a.enabled).Select(a => a.path).ToArray();
        MonoScript arrivalScript = AssetDatabase.FindAssets("SceneArrival t:MonoScript").Select(a => AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(a))).FirstOrDefault(a => a != null && a.GetClass() == typeof(SceneArrival));
        string arrivalGuid = arrivalScript != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(arrivalScript)) : "";

        HashSet<string> flags = new HashSet<string>();
        string[] files = Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories)
            .Where(a => a.EndsWith(".asset") || a.EndsWith(".unity") || a.EndsWith(".playable") || a.EndsWith(".prefab")).ToArray();
        foreach (string file in files)
        {
            flags.UnionWith(ExtractFlags(File.ReadAllText(file)));
        }

        catalog.scenes.Clear();
        foreach (string scene in buildScenes)
        {
            string name = Path.GetFileNameWithoutExtension(scene);
            flags.Add(LevelLoader.IntroSeenFlag(name));
            catalog.scenes.Add(new DebugCatalog.SceneInfo { scene = name, arrivals = ExtractArrivals(File.ReadAllText(scene), arrivalGuid) });
        }

        catalog.flags = flags.OrderBy(a => a).ToList();
        catalog.buildLabel = a_buildLabel ?? "";
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        return catalog;
    }

    private static readonly Regex conditionFlag = new Regex(@"^\s*-?\s*(?:flag|onceFlag): (.+)$", RegexOptions.Multiline);
    private static readonly Regex commandFlag = new Regex(@"type: (?:8|9)\s*\n(?:\s+\w+:[^\n]*\n){0,8}?\s+key: (.+)$", RegexOptions.Multiline);
    private static readonly Regex objectiveFlag = new Regex(@"type: 2\s*\n\s+target: (.+)$", RegexOptions.Multiline);
    private static readonly Regex eventFlag = new Regex(@"m_MethodName: (?:SetFlag|ClearFlag|FadeOutAndIn)\s*\n(?:[^\n]*\n){1,8}?\s+m_StringArgument: (.+)$", RegexOptions.Multiline);

    /// <summary>
    /// The story flags a dialogue, quest, scene or timeline file sets or checks.
    /// </summary>
    public static IEnumerable<string> ExtractFlags(string a_text)
    {
        foreach (Regex pattern in new[] { conditionFlag, commandFlag, objectiveFlag, eventFlag })
        {
            foreach (Match match in pattern.Matches(a_text))
            {
                string flag = match.Groups[1].Value.Trim().Trim('\'', '"');
                if (!string.IsNullOrEmpty(flag))
                {
                    yield return flag;
                }
            }
        }
    }

    /// <summary>
    /// The ids of the SceneArrivals in a scene file.
    /// </summary>
    public static List<string> ExtractArrivals(string a_sceneText, string a_arrivalScriptGuid)
    {
        List<string> arrivals = new List<string>();
        if (string.IsNullOrEmpty(a_arrivalScriptGuid))
        {
            return arrivals;
        }

        Regex pattern = new Regex(@"guid: " + a_arrivalScriptGuid + @", type: 3\}\s*\n(?:[^\n]*\n){0,4}?\s+id: (.+)$", RegexOptions.Multiline);
        foreach (Match match in pattern.Matches(a_sceneText))
        {
            string id = match.Groups[1].Value.Trim().Trim('\'', '"');
            if (!string.IsNullOrEmpty(id) && !arrivals.Contains(id))
            {
                arrivals.Add(id);
            }
        }
        arrivals.Sort();
        return arrivals;
    }
}
