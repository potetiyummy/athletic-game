#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Unity -batchmode -quit -executeMethod BuildScript.BuildWindows64   (or BuildWindows32)
public static class BuildScript
{
    public const string Version = "1.0.13";

    public static void BuildWindows64() { Build(BuildTarget.StandaloneWindows64, "Build/win64"); }
    public static void BuildWindows32() { Build(BuildTarget.StandaloneWindows, "Build/win32"); }

    // 例: -buildVersion 1.0.1 -buildDir Build/test  (更新確認のテスト用に版数や出力先を変えられる)
    static string Arg(string name, string fallback)
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return fallback;
    }

    // 3Dリプレイが使うマテリアル。Resources に置いて Standard シェーダーをビルドに含める
    static void EnsureMaterials()
    {
        const string path = "Assets/Resources/Mat/Lit.mat";
        if (File.Exists(path)) return;
        Directory.CreateDirectory("Assets/Resources/Mat");
        var m = new Material(Shader.Find("Standard")); m.SetFloat("_Glossiness", 0.25f); m.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(m, path); AssetDatabase.SaveAssets();
    }

    static void Build(BuildTarget target, string dir)
    {
        EnsureMaterials();
        dir = Arg("-buildDir", dir);
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");

        PlayerSettings.companyName = "AthleticGame";
        PlayerSettings.productName = "Athletic Game";
        PlayerSettings.bundleVersion = Arg("-buildVersion", Version);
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
