using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

/// One-time project setup: creates an empty Main scene, registers it for builds and locks landscape.
/// The game builds itself in code, so the scene needs nothing in it.
public static class RunnerSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [InitializeOnLoadMethod]
    static void Auto()
    {
        EditorApplication.delayCall += () => { if (!File.Exists(ScenePath)) Setup(); };
    }

    [MenuItem("Runner/Set Up Project")]
    static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        AssetDatabase.Refresh();
    }
}
