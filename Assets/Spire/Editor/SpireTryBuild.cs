// Menu Spire > Try the playtest build: starts the finished game in a window for 45 seconds, lets it write its log into Self-test/player.txt, and closes it again. Self-test/try.txt says how it went.
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;

namespace SpireTest
{
    public static class SpireTryBuild
    {
        [MenuItem("Spire/Try the playtest build", priority = 20)]
        public static void Go()
        {
            Directory.CreateDirectory("Self-test"); string exe = Path.GetFullPath("../Builds/Playtest/Spire.exe"), log = Path.GetFullPath("Self-test/player.txt"), say = Path.GetFullPath("Self-test/try.txt"); if (!File.Exists(exe)) { File.WriteAllText(say, "no build"); return; } if (Process.GetProcessesByName("Spire").Length > 0) { File.WriteAllText(say, "Spire is open already"); return; }
            var p = Process.Start(new ProcessStartInfo { FileName = exe, WorkingDirectory = Path.GetDirectoryName(exe), Arguments = "-spire-trial -logFile \"" + log + "\" -screen-fullscreen 0 -screen-width 1280 -screen-height 720", UseShellExecute = false }); File.WriteAllText(say, "started " + DateTime.Now + "\n");
            Task.Run(async () => { try { for (int i = 0; i < 9; i++) { await Task.Delay(5000); if (p.HasExited) { File.AppendAllText(say, "it ended by itself after " + (i + 1) * 5 + " s, code " + p.ExitCode + "\n"); return; } p.Refresh(); File.AppendAllText(say, (i + 1) * 5 + " s: answers " + p.Responding + ", window \"" + p.MainWindowTitle + "\", " + (p.WorkingSet64 >> 20) + " MB\n"); } p.CloseMainWindow(); if (!p.WaitForExit(6000)) p.Kill(); File.AppendAllText(say, "closed\n"); } catch (Exception e) { File.AppendAllText(say, e.Message + "\n"); } });
        }
    }
}
