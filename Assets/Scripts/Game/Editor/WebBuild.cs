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
        // The label before the catalogs below change, they are part of every build.
        buildLabel = CurrentBuildLabel();
        SaveCatalogBuilder.Refresh();
        DebugCatalogBuilder.Refresh(buildLabel);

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
            WriteBuildLabel();
            Debug.Log("WebGL build done: " + OutputFolder + " (" + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " + summary.totalTime + ")");
        }
        else
        {
            Debug.LogError("WebGL build failed: " + summary.result + ", " + summary.totalErrors + " errors.");
        }
        return report;
    }

    /// <summary>
    /// The version shown small on the page: the commit and date the build was made from.
    /// </summary>
    public static string BuildLabel(string a_commit, bool a_hasChanges, DateTime a_date)
    {
        string commit = string.IsNullOrEmpty(a_commit) ? "dev" : a_commit + (a_hasChanges ? "+" : "");
        return commit + " " + a_date.ToString("yyyy-MM-dd");
    }

    private static string buildLabel = null;

    private static string CurrentBuildLabel()
    {
        string commit = Git("rev-parse --short HEAD");
        bool hasChanges = !string.IsNullOrEmpty(Git("status --porcelain --untracked-files=no"));
        return BuildLabel(commit, hasChanges, DateTime.Now);
    }

    private static void WriteBuildLabel()
    {
        string page = Path.Combine(OutputFolder, "index.html");
        if (File.Exists(page))
        {
            File.WriteAllText(page, File.ReadAllText(page).Replace("%BUILD_LABEL%", buildLabel ?? CurrentBuildLabel()));
        }
    }

    private static string Git(string a_arguments)
    {
        try
        {
            System.Diagnostics.ProcessStartInfo start = new System.Diagnostics.ProcessStartInfo("git", a_arguments)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Directory.GetCurrentDirectory()
            };
            using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                return output;
            }
        }
        catch (Exception)
        {
            return null;
        }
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
        // New file names for every build, so browsers never mix a cached old build with a new page.
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.template = Template;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
        PlayerSettings.runInBackground = false;
    }
}
