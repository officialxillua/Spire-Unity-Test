// What the last build weighs, and by what: menu Spire > Weigh the last build. The list goes to Self-test/weight.txt.
// Spire > Split the build: the same build in pieces of 380 MB (Builds/Parts), for the way to the release page.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace SpireTest
{
    public static class SpireWeigh
    {
        [MenuItem("Spire/Weigh the last build", priority = 27)]
        public static void Weigh()
        {
            Directory.CreateDirectory("Self-test"); var o = new List<string>();
            try
            {
                var r = BuildReport.GetLatestReport(); if (r == null) { File.WriteAllText("Self-test/weight.txt", "no report"); return; } o.Add("all " + (r.summary.totalSize >> 20) + " MB " + r.summary.buildEndedAt);
                var by = new Dictionary<string, ulong>(); var kind = new Dictionary<string, ulong>(); var dir = new Dictionary<string, ulong>(); foreach (var p in r.packedAssets) { o.Add("pack " + p.shortPath + " overhead " + (p.overhead >> 20)); foreach (var c in p.contents) { ulong n = c.packedSize; string a = c.sourceAssetPath, k = c.type.Name, d = string.Join("/", a.Split('/').Take(4)); by[a] = (by.TryGetValue(a, out var x) ? x : 0) + n; kind[k] = (kind.TryGetValue(k, out x) ? x : 0) + n; dir[d] = (dir.TryGetValue(d, out x) ? x : 0) + n; } }
                foreach (var t in new[] { kind, dir }) { o.Add("----"); foreach (var q in t.OrderByDescending(q => q.Value).Take(40)) o.Add((q.Value >> 10) + " KB  " + q.Key); } o.Add("----"); foreach (var q in by.OrderByDescending(q => q.Value).Take(120)) o.Add((q.Value >> 10) + " KB  " + q.Key);
            }
            catch (Exception e) { o.Add("ERROR " + e); }
            File.WriteAllLines("Self-test/weight.txt", o);
        }
        // starts the finished game as a player would, in a window; what it says goes to Self-test/player.txt
        [MenuItem("Spire/Start the playtest build", priority = 29)]
        public static void Start() { string exe = Path.GetFullPath("../Builds/Playtest/Spire.exe"); if (File.Exists(exe)) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, "-screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile \"" + Path.GetFullPath("Self-test/player.txt") + "\"") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) }); }
        const long Piece = 380L << 20;
        [MenuItem("Spire/Split the build", priority = 28)]
        public static void Cut()
        {
            string from = Path.GetFullPath("../Builds/Playtest"), to = Path.GetFullPath("../Builds/Parts"); var o = new List<string>();
            try
            {
                if (!File.Exists(Path.Combine(from, "Spire.exe"))) { File.WriteAllText("Self-test/parts.txt", "no build"); return; } if (Directory.Exists(to)) foreach (var f in Directory.GetFiles(to, "part*.bin")) File.Delete(f); Directory.CreateDirectory(to);
                // one long row of all files, cut where a piece is full. parts.txt says what lies where
                int n = 0; long used = 0; FileStream w = null; var buf = new byte[1 << 20]; Action next = () => { if (w != null) w.Dispose(); w = File.Create(Path.Combine(to, "part" + (n++).ToString("00") + ".bin")); used = 0; }; next();
                foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal)) { string rel = f.Substring(from.Length + 1).Replace('\\', '/'); if (rel.StartsWith("Spire_BackUpThisFolder") || rel.Contains("DoNotShip")) continue; long left = new FileInfo(f).Length; o.Add(left + " " + rel); using (var r = File.OpenRead(f)) while (left > 0) { if (used == Piece) next(); int k = r.Read(buf, 0, (int)Math.Min(Math.Min(buf.Length, left), Piece - used)); if (k <= 0) throw new IOException("short " + rel); w.Write(buf, 0, k); left -= k; used += k; } }
                w.Dispose(); using (var h = System.Security.Cryptography.SHA256.Create()) for (int i = 0; i < n; i++) using (var s = File.OpenRead(Path.Combine(to, "part" + i.ToString("00") + ".bin"))) o.Insert(i, "# part" + i.ToString("00") + ".bin " + s.Length + " " + BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant());
            }
            catch (Exception e) { o.Add("ERROR " + e); }
            File.WriteAllLines("Self-test/parts.txt", o);
        }
    }
}
