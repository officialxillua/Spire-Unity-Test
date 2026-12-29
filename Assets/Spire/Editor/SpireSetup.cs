// Sets the project up by itself the first time it is opened: the scene, the build list, the colours. Also in the menu under Spire.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpireTest
{
    [InitializeOnLoad]
    public static class SpireSetup
    {
        const string Path_ = "Assets/Spire/Spire.unity";
        static SpireSetup() { EditorApplication.delayCall += First; }
        static void First()
        {
            if (Application.isPlaying || Application.isBatchMode || EditorApplication.isCompiling || File.Exists(Path_)) return;
            var s = SceneManager.GetActiveScene(); if (s.isDirty) { Debug.Log("Spire: save your scene, then choose Spire > Open the test."); return; } Open();
        }
        [MenuItem("Spire/Open the test", priority = 1)]
        public static void Open()
        {
            if (Application.isPlaying) return; if (!File.Exists(Path_)) Make(); else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Path_); Debug.Log("Spire is ready. Press Play.");
        }
        [MenuItem("Spire/Open the test and play", priority = 2)]
        public static void Play() { Open(); EditorApplication.isPlaying = true; }
        [MenuItem("Spire/Run the self-test", priority = 21)]
        public static void SelfTestRun() { if (Application.isPlaying) return; Open(); File.WriteAllText(SelfTest.Flag, ""); EditorApplication.isPlaying = true; }
        [MenuItem("Spire/Take pictures and a film", priority = 22)]
        public static void FilmRun() { if (Application.isPlaying) return; Open(); File.WriteAllText(SelfTest.Flag, "film"); EditorApplication.isPlaying = true; }
        [MenuItem("Spire/Film the Blade Dancer moving", priority = 23)]
        public static void MovesRun() { if (Application.isPlaying) return; Open(); File.WriteAllText(SelfTest.Flag, "moves"); EditorApplication.isPlaying = true; }
        [MenuItem("Spire/Pictures of the ten lords", priority = 25)]
        public static void LordRun() { if (Application.isPlaying) return; Open(); File.WriteAllText(SelfTest.Flag, "lords"); EditorApplication.isPlaying = true; }
        [MenuItem("Spire/Make a Windows build", priority = 20)]
        public static void Build()
        {
            if (!File.Exists(Path_)) Make(); string to = EditorUtility.SaveFolderPanel("Where should the game go?", "", "SpireTest"); if (string.IsNullOrEmpty(to)) return;
            var r = BuildPipeline.BuildPlayer(new[] { new EditorBuildSettingsScene(Path_, true) }, Path.Combine(to, "Spire.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None); Debug.Log("Spire build: " + r.summary.result);
        }
        static void Make()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.productName = "Spire"; var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }; cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>(); var sun = new GameObject("Sun"); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.LookRotation(new Vector3(-.55f, -.72f, .42f)); RenderSettings.sun = l;
            new GameObject("Spire").AddComponent<Game>(); EditorSceneManager.SaveScene(s, Path_); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Path_, true) }; AssetDatabase.SaveAssets();
        }
    }
}
