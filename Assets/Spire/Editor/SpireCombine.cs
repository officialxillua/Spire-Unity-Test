// Menu Spire > Put in the combined version: takes the files of ../Combine (zips and list.txt), keeps the old ones in ../Backups/<time>, and puts the new ones into the project. Nothing is written if a file was changed since the merge, or something is missing.
// Menu Spire > Undo the combined version: puts the kept files back and moves the added ones out. What came of it stands in Self-test/combine.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    public static class SpireCombine
    {
        const string From = "../Combine", Report = "Self-test/combine.txt"; static void Say(string s) { File.AppendAllText(Report, DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); }
        static long Ms(string f) { return (long)Math.Round((File.GetLastWriteTimeUtc(f) - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds); }
        [MenuItem("Spire/Put in the combined version", priority = 40)]
        public static void Put()
        {
            Directory.CreateDirectory("Self-test"); File.WriteAllText(Report, ""); if (Application.isPlaying || EditorApplication.isCompiling) { Say("not now: Unity is playing or compiling"); return; }
            AssetDatabase.DisallowAutoRefresh();
            try
            {
                var rows = File.ReadAllLines(From + "/list.txt").Where(l => l.Length > 0).Select(l => l.Split('|')).ToList(); var have = new Dictionary<string, byte[]>();
                foreach (var z in Directory.GetFiles(From, "part*.zip")) using (var a = ZipFile.OpenRead(z)) foreach (var e in a.Entries) using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); have[e.FullName] = m.ToArray(); }
                int bad = 0; foreach (var r in rows)
                {
                    byte[] b; if (!r[0].StartsWith("Assets/") || r[0].Contains("..")) { Say("wrong place: " + r[0]); bad++; continue; } if (!have.TryGetValue(r[0], out b) || b.Length != int.Parse(r[2])) { Say("missing or broken: " + r[0]); bad++; continue; }
                    long t = long.Parse(r[1]); bool there = File.Exists(r[0]); if (t == 0 && there && !File.ReadAllBytes(r[0]).SequenceEqual(b)) { Say("is there already, and different: " + r[0]); bad++; } if (t != 0 && (!there || Math.Abs(Ms(r[0]) - t) > 2)) { Say("changed since the merge: " + r[0] + " " + (there ? Ms(r[0]) : 0) + " instead of " + t); bad++; }
                }
                if (bad > 0) { Say("stopped, nothing written: " + bad); return; }
                string keep = "../Backups/before combining " + DateTime.Now.ToString("yyyy-MM-dd HH-mm"); Directory.CreateDirectory(keep); var added = new List<string>(); int kept = 0;
                foreach (var r in rows) if (File.Exists(r[0])) { string k = keep + "/" + r[0]; Directory.CreateDirectory(Path.GetDirectoryName(k)); File.Copy(r[0], k, true); kept++; } else added.Add(r[0]);
                File.WriteAllLines(keep + "/added files.txt", added); File.WriteAllText(From + "/last backup.txt", keep); Say("kept " + kept + " old files in " + keep);
                foreach (var r in rows) { Directory.CreateDirectory(Path.GetDirectoryName(r[0])); File.WriteAllBytes(r[0], have[r[0]]); } Say("put in " + rows.Count + " files, " + added.Count + " of them new");
            }
            catch (Exception e) { Say("ERROR " + e); }
            finally { AssetDatabase.AllowAutoRefresh(); }
            AssetDatabase.Refresh();
        }
        [MenuItem("Spire/Undo the combined version", priority = 41)]
        public static void Undo()
        {
            if (Application.isPlaying) return; AssetDatabase.DisallowAutoRefresh();
            try
            {
                string keep = File.ReadAllText(From + "/last backup.txt").Trim(), outside = keep + "/taken out"; int n = 0, m = 0;
                foreach (var f in Directory.GetFiles(keep + "/Assets", "*", SearchOption.AllDirectories)) { string to = f.Substring(keep.Length + 1); File.Copy(f, to, true); n++; }
                foreach (var f in File.ReadAllLines(keep + "/added files.txt")) if (f.StartsWith("Assets/") && File.Exists(f)) { string to = outside + "/" + f; Directory.CreateDirectory(Path.GetDirectoryName(to)); if (File.Exists(to)) File.Delete(to); File.Move(f, to); m++; }
                Say("undone: " + n + " files put back, " + m + " taken out");
            }
            catch (Exception e) { Say("ERROR " + e); }
            finally { AssetDatabase.AllowAutoRefresh(); }
            AssetDatabase.Refresh();
        }
    }
}
