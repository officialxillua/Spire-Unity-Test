// The build that goes to the people who play test: menu Spire > Make the playtest build. No questions asked; it always goes to "Builds/Playtest" beside the project folder,
// and what came of it stands in Self-test/build.txt.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static class SpirePlaytest
    {
        const string Version = "0.1.4"; // of the next build
        const string Scene = "Assets/Spire/Spire.unity", Report = "Self-test/build.txt";
        static void Say(string s) { Directory.CreateDirectory("Self-test"); File.AppendAllText(Report, DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); }
        [MenuItem("Spire/Make the playtest build", priority = 19)]
        public static void Make() { Directory.CreateDirectory("Self-test"); File.WriteAllText(Report, ""); if (Application.isPlaying || EditorApplication.isCompiling) { Say("not now: Unity is playing or compiling"); return; } Say("asked"); Build(); }
        static void Build()
        {
            string to = Path.GetFullPath("../Builds/Playtest"), exe = Path.Combine(to, "Spire.exe"), company = PlayerSettings.companyName;
            try
            {
                // the test window of this very build, if one is still open, holds its files
                foreach (var p in System.Diagnostics.Process.GetProcessesByName("Spire")) try { if (string.Equals(Path.GetFullPath(p.MainModule.FileName), exe, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(5000); } } catch (Exception) { }
                // only a folder this menu made itself is ever emptied
                if (Directory.Exists(to)) { if (Directory.EnumerateFileSystemEntries(to).Any() && !File.Exists(exe)) { Say("stopped: " + to + " holds something else"); return; } Directory.Delete(to, true); }
                Directory.CreateDirectory(to); PlayerSettings.companyName = "Spire";
                // a game played before leaves its own copy of the picture settings behind, thrown away but still named: the build must not look at it (build after a fresh load of the scripts)
                if (!ReferenceEquals(QualitySettings.renderPipeline, null) && !QualitySettings.renderPipeline) QualitySettings.renderPipeline = null;
                // the forest, the crops and the grass are drawn many at a time with materials made while playing: their shader versions must not be thrown away
                var g = new SerializedObject(GraphicsSettings.GetGraphicsSettings()); var q = g.FindProperty("m_InstancingStripping"); if (q != null && q.intValue != 2) { q.intValue = 2; g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); }
                PlayerSettings.bundleVersion = Version;
                Say("building version " + PlayerSettings.bundleVersion + ", " + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone));
                var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = exe, target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None /* separate files: an update then only fetches those that changed */ });
                foreach (var s in r.steps) foreach (var m in s.messages) if (m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Assert) Say("ERROR " + m.content);
                Say("finished: " + r.summary.result + ", " + r.summary.totalErrors + " errors, " + (r.summary.totalSize >> 20) + " MB, " + r.summary.totalTime.TotalSeconds.ToString("0") + " s, " + to);
            }
            catch (Exception e) { Say("ERROR " + e); }
            finally { PlayerSettings.companyName = company; }
        }
    }
}
