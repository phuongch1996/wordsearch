using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using WordPuzzle;

public static class WordTrailBuild
{
    private const string ScenePath = "Assets/Scenes/WordTrail.unity";
    private const string PanelPath = "Assets/WordTrailPanel.asset";

    public static void CreateProject()
    {
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
        if (panel == null)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/WordTrail.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1;
            panel.referenceResolution = new Vector2Int(480, 800);
            AssetDatabase.CreateAsset(panel, PanelPath);
        }

        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.91f, .93f, .88f);
            var app = new GameObject("Word Trail");
            app.AddComponent<UIDocument>().panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            app.AddComponent<WordGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "Word Trail Studio";
        PlayerSettings.productName = "Word Search";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.vik.wordsearch");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        AssetDatabase.SaveAssets();
        ValidatePuzzles();
    }

    [MenuItem("Word Trail/Build Android APK")]
    public static void Android() => BuildAndroid("Builds/Android/WordTrail.apk", BuildOptions.None);

    [MenuItem("Word Trail/Build Android APK with Test Mode")]
    public static void AndroidWithTestMode() =>
        BuildAndroid("Builds/Android/WordTrail-TestMode.apk", BuildOptions.Development);

    private static void BuildAndroid(string output, BuildOptions options)
    {
        CreateProject();
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        Build(BuildTarget.Android, output, options);
    }

    [MenuItem("Word Trail/Build Windows")]
    public static void Windows()
    {
        CreateProject();
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/WordTrail.exe");
    }

    private static void Build(BuildTarget target, string output, BuildOptions options = BuildOptions.None)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var result = BuildPipeline.BuildPlayer(new[] { ScenePath }, output, target, options);
        if (result.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"Word Trail build failed with {result.summary.totalErrors} errors.");
    }

    private static void ValidatePuzzles()
    {
        int total = 0;
        for (int level = 0; level < Puzzle.Levels.Length; level++)
        {
            var puzzle = new Puzzle(level);
            var regenerated = new Puzzle(level);
            if (!string.Equals(new string(puzzle.Letters), new string(regenerated.Letters), StringComparison.Ordinal))
                throw new BuildFailedException($"Level {level + 1} does not regenerate consistently.");

            for (int word = 0; word < puzzle.Words.Length; word++)
            {
                var path = puzzle.Paths[word];
                if (puzzle.Read(path.start, path.end) != puzzle.Words[word] ||
                    puzzle.Match(path.start, path.end) != word || puzzle.Match(path.end, path.start) != word)
                    throw new BuildFailedException($"Invalid solution in level {level + 1}: {puzzle.Words[word]}.");
                total++;
            }
        }
        Debug.Log($"Validated {total} words across {Puzzle.Levels.Length} puzzles in both swipe directions.");
    }
}
