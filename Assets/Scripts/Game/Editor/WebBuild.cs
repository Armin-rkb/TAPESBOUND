using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the game for the web, ready for GitHub Pages and phone browsers.
/// Menu: TAPESBOUND > Build > WebGL. Command line:
/// Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod WebBuild.BuildFromCommandLine
/// </summary>
public static class WebBuild
{
    public const string OutputFolder = "Builds/WebGL";
    public const string Template = "PROJECT:Phone";

    [MenuItem("TAPESBOUND/Build/WebGL")]
    public static void BuildFromMenu()
    {
        BuildReport report = Build();
        if (report.summary.result == BuildResult.Succeeded)
        {
            EditorUtility.RevealInFinder(Path.Combine(OutputFolder, "index.html"));
        }
    }

    /// <summary>
    /// Entry point for -executeMethod, exits with 0 when the build worked.
    /// </summary>
    public static void BuildFromCommandLine()
    {
        BuildReport report = Build();
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    public static BuildReport Build()
    {
        ApplyWebSettings();
        SaveCatalogBuilder.Refresh();

        string[] scenes = EditorBuildSettings.scenes.Where(a_scene => a_scene.enabled).Select(a_scene => a_scene.path).ToArray();
        CleanOutputFolder();

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputFolder,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            // GitHub Pages: serve every file as it is, also ones starting with an underscore.
            File.WriteAllText(Path.Combine(OutputFolder, ".nojekyll"), "");
            Debug.Log("WebGL build done: " + OutputFolder + " (" + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " + summary.totalTime + ")");
        }
        else
        {
            Debug.LogError("WebGL build failed: " + summary.result + ", " + summary.totalErrors + " errors.");
        }
        return report;
    }

    // Empty the folder but keep it, a local web server may be serving from it.
    private static void CleanOutputFolder()
    {
        if (!Directory.Exists(OutputFolder))
        {
            return;
        }

        foreach (string file in Directory.GetFiles(OutputFolder))
        {
            File.Delete(file);
        }
        foreach (string folder in Directory.GetDirectories(OutputFolder))
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>
    /// Settings that work on GitHub Pages and phones:
    /// - Pages can't send Content-Encoding headers, so the gzipped files unpack themselves in the browser.
    /// - The Phone template fills the whole screen and keeps the browser from scrolling or zooming.
    /// - Browsers only play sound after the first tap, the first scene waits for one (Tap to start).
    /// </summary>
    public static void ApplyWebSettings()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.template = Template;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
        PlayerSettings.runInBackground = false;
    }
}
