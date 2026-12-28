using System.IO;
using UnityEditor;

namespace SpireTest
{
    // what the compiler says also goes to a file, so that it can be read without looking at the Console
    [InitializeOnLoad]
    public static class SpireBuildLog
    {
        static SpireBuildLog()
        {
            UnityEditor.Compilation.CompilationPipeline.compilationStarted += o => { try { Directory.CreateDirectory("Self-test"); File.WriteAllText("Self-test/compile.txt", "started " + System.DateTime.Now + "\n"); } catch (IOException) { } };
            UnityEditor.Compilation.CompilationPipeline.assemblyCompilationFinished += (a, m) => { if (!a.Contains("Assembly-CSharp")) return; try { foreach (var q in m) if (q.type == UnityEditor.Compilation.CompilerMessageType.Error) File.AppendAllText("Self-test/compile.txt", q.message + "\n"); File.AppendAllText("Self-test/compile.txt", "finished " + Path.GetFileName(a) + "\n"); } catch (IOException) { } };
        }
    }
}
