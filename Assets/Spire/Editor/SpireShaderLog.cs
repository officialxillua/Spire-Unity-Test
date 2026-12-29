using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    // what is wrong with the shaders also goes to a file: Self-test/shaders.txt
    static class SpireShaderLog
    {
        public static void Write()
        {
            var b = new StringBuilder("checked " + System.DateTime.Now + "\n"); foreach (var id in AssetDatabase.FindAssets("", new[] { "Assets/Spire/Resources/SpireShaders" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(id); if (p.EndsWith(".shader")) { var s = AssetDatabase.LoadAssetAtPath<Shader>(p); if (s) foreach (var m in ShaderUtil.GetShaderMessages(s)) if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) b.Append(Path.GetFileName(p) + ":" + m.line + " " + m.message + " | " + m.messageDetails.Split('\n')[0] + "\n"); }
                else if (p.EndsWith(".compute")) { var s = AssetDatabase.LoadAssetAtPath<ComputeShader>(p); if (s) foreach (var m in ShaderUtil.GetComputeShaderMessages(s)) if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) b.Append(Path.GetFileName(p) + ":" + m.line + " " + m.message + "\n"); }
            }
            Directory.CreateDirectory("Self-test"); File.WriteAllText("Self-test/shaders.txt", b.ToString());
        }
        [InitializeOnLoadMethod] static void Hook() { EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) Write(); }; }
        class After : AssetPostprocessor { static void OnPostprocessAllAssets(string[] a, string[] b, string[] c, string[] d) { foreach (var p in a) if (p.EndsWith(".shader") || p.EndsWith(".compute") || p.EndsWith(".hlsl")) { EditorApplication.delayCall += Write; return; } } }
    }
}
