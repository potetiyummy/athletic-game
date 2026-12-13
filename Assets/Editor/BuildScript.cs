#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Unity -batchmode -quit -executeMethod BuildScript.BuildWindows64   (or BuildWindows32)
public static class BuildScript
{
    public const string Version = "1.0.1";

    public static void BuildWindows64() { Build(BuildTarget.StandaloneWindows64, "Build/win64"); }
    public static void BuildWindows32() { Build(BuildTarget.StandaloneWindows, "Build/win32"); }

    static void Build(BuildTarget target, string dir)
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");

        PlayerSettings.companyName = "AthleticGame";
        PlayerSettings.productName = "Athletic Game";
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = dir + "/AthleticGame.exe",
            target = target,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("Build result: " + report.summary.result);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
#endif
