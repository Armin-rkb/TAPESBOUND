using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the debug menu can't find out while playing: every story flag the game uses, the arrival
/// points of each scene and the build's version. Filled before every build (and with
/// TAPESBOUND > Debug > Refresh Debug Catalog). Lives in Resources as "DebugCatalog".
/// </summary>
public class DebugCatalog : ScriptableObject
{
    public const string ResourcePath = "DebugCatalog";

    [System.Serializable]
    public class SceneInfo
    {
        public string scene;
        public List<string> arrivals = new List<string>();
    }

    public string buildLabel = "";
    public List<string> flags = new List<string>();
    public List<SceneInfo> scenes = new List<SceneInfo>();

    public static DebugCatalog Load()
    {
        return Resources.Load<DebugCatalog>(ResourcePath);
    }

    public SceneInfo Find(string a_scene)
    {
        return scenes.Find(a => a.scene == a_scene);
    }
}
