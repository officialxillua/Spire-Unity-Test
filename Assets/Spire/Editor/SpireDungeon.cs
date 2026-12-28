// Spire > Unpack the dungeon models: takes only the 3D models, their small previews and the list of names out of the big Dungeon Environment package in Downloads,
// and leaves them, one after the other in a few plain files, in the folder "Dungeon source" next to Assets. Nothing is imported into the game. Can be deleted once the models are remade.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class SpireDungeon
{
    static float done; static string end; static bool busy;
    [MenuItem("Spire/Unpack the dungeon models")]
    static void Go()
    {
        if (busy) return; string from = null, dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"); foreach (var f in Directory.GetFiles(dir, "DungeonEnvironment*.unitypackage")) from = f;
        if (from == null) { EditorUtility.DisplayDialog("Spire", "There is no DungeonEnvironment package in Downloads.", "OK"); return; }
        string to = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Dungeon source"); Directory.CreateDirectory(to); busy = true; done = 0; end = null; int id = Progress.Start("Unpacking the dungeon models", null, Progress.Options.None);
        Task.Run(() => { try { end = Work(from, to); } catch (Exception e) { end = "It stopped: " + e.Message; } });
        EditorApplication.CallbackFunction look = null; look = () => { Progress.Report(id, done); if (end == null) return; EditorApplication.update -= look; busy = false; Progress.Finish(id, end.StartsWith("It stopped") ? Progress.Status.Failed : Progress.Status.Succeeded); File.WriteAllText(Path.Combine(to, "done.txt"), end); Debug.Log("Spire: dungeon models. " + end); }; EditorApplication.update += look;
    }
    // the colours: every picture named in colours.txt, shrunk to 256 x 256 dots. The picture format is read here, away from the main thread, so that a running game does not stumble
    [MenuItem("Spire/Unpack the dungeon colours")]
    static void Paints()
    {
        if (busy) return; string from = null, dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"); foreach (var f in Directory.GetFiles(dir, "DungeonEnvironment*.unitypackage")) from = f; string to = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Dungeon source"), list = Path.Combine(to, "colours.txt"); if (from == null || !File.Exists(list)) { Debug.LogWarning("Spire: the dungeon package or colours.txt is missing"); return; }
        var want = new HashSet<string>(File.ReadAllLines(list)); busy = true; done = 0; end = null; int id = Progress.Start("Reading the dungeon colours", null, Progress.Options.None); Task.Run(() => { try { end = Colours(from, to, want); } catch (Exception e) { end = "It stopped: " + e.Message; } });
        EditorApplication.CallbackFunction look = null; look = () => { Progress.Report(id, done); if (end == null) return; EditorApplication.update -= look; busy = false; Progress.Finish(id, end.StartsWith("It stopped") ? Progress.Status.Failed : Progress.Status.Succeeded); File.WriteAllText(Path.Combine(to, "done2.txt"), end); Debug.Log("Spire: dungeon colours. " + end); }; EditorApplication.update += look;
    }
    static string Colours(string from, string to, HashSet<string> want)
    {
        var head = new byte[512]; var buf = new byte[1 << 20]; int n = 0, bad = 0; using (var raw = File.OpenRead(from)) using (var s = new GZipStream(raw, CompressionMode.Decompress)) using (var file = File.Create(Path.Combine(to, "colours.bin")))
            while (Fill(s, head, 512))
            {
                if (head[0] == 0) continue; done = raw.Position / (float)raw.Length; var q = Encoding.ASCII.GetString(head, 0, 100).TrimEnd('\0').Replace("./", "").Split('/'); long size = 0; for (int i = 124; i < 136; i++) if (head[i] >= '0' && head[i] <= '7') size = size * 8 + head[i] - '0'; long left = (size + 511) / 512 * 512;
                if (q.Length > 1 && q[1] == "asset" && want.Contains(q[0]) && size > 100 && size < 400000000) { var d = new byte[left]; if (!Fill(s, d, (int)left)) break; byte[] o = null; try { o = Small(d, (int)size); } catch (Exception) { } if (o == null) { bad++; continue; } file.Write(Encoding.ASCII.GetBytes(q[0].PadRight(64)), 0, 64); file.Write(o, 0, o.Length); n++; }
                else while (left > 0) { int k = (int)Math.Min(left, buf.Length); if (!Fill(s, buf, k)) break; left -= k; }
            }
        return n + " pictures, " + bad + " could not be read";
    }
    static byte[] Small(byte[] d, int size)
    {
        if (d[0] != 137 || d[1] != 80) return null; int w = 0, h = 0, bits = 8, kind = 6, p = 8; byte[] pal = null; var z = new MemoryStream(); Func<int, int> be = i => d[i] << 24 | d[i + 1] << 16 | d[i + 2] << 8 | d[i + 3];
        while (p + 8 < size) { int l = be(p); string t = Encoding.ASCII.GetString(d, p + 4, 4); if (t == "IHDR") { w = be(p + 8); h = be(p + 12); bits = d[p + 16]; kind = d[p + 17]; if (d[p + 20] != 0) return null; } else if (t == "PLTE") { pal = new byte[768]; Buffer.BlockCopy(d, p + 8, pal, 0, Math.Min(768, l)); } else if (t == "IDAT") z.Write(d, p + 8, l); else if (t == "IEND") break; p += 12 + l; }
        if (bits < 8) return null; int ch = kind == 2 ? 3 : kind == 6 ? 4 : kind == 4 ? 2 : 1, bpp = ch * bits / 8, row = w * bpp, S = 256; var a = new byte[row]; var b = new byte[row]; var sum = new long[S * S * 3]; var cnt = new int[S * S]; z.Position = 2; var one = new byte[1];
        using (var f = new DeflateStream(z, CompressionMode.Decompress)) for (int y = 0; y < h; y++)
            {
                if (!Fill(f, one, 1) || !Fill(f, a, row)) return null; int m = one[0];
                for (int i = 0; i < row; i++) { int L = i >= bpp ? a[i - bpp] : 0, U = b[i], C = i >= bpp ? b[i - bpp] : 0, v = 0; if (m == 1) v = L; else if (m == 2) v = U; else if (m == 3) v = (L + U) >> 1; else if (m == 4) { int e = L + U - C, x1 = Math.Abs(e - L), x2 = Math.Abs(e - U), x3 = Math.Abs(e - C); v = x1 <= x2 && x1 <= x3 ? L : x2 <= x3 ? U : C; } a[i] = (byte)(a[i] + v); }
                int oy = (int)((long)y * S / h) * S; for (int x = 0; x < w; x++) { int o = oy + (int)((long)x * S / w), i = x * bpp, g = bits / 8; if (kind == 3) { int k = a[i] * 3; sum[o * 3] += pal[k]; sum[o * 3 + 1] += pal[k + 1]; sum[o * 3 + 2] += pal[k + 2]; } else if (ch < 3) { sum[o * 3] += a[i]; sum[o * 3 + 1] += a[i]; sum[o * 3 + 2] += a[i]; } else { sum[o * 3] += a[i]; sum[o * 3 + 1] += a[i + g]; sum[o * 3 + 2] += a[i + 2 * g]; } cnt[o]++; }
                var tmp = a; a = b; b = tmp;
            }
        var r = new byte[S * S * 3]; for (int i = 0; i < S * S; i++) for (int k = 0; k < 3; k++) r[i * 3 + k] = (byte)(sum[i * 3 + k] / Math.Max(1, cnt[i])); return r;
    }
    static bool Fill(Stream s, byte[] b, int n) { int o = 0; while (o < n) { int k = s.Read(b, o, n - o); if (k <= 0) return false; o += k; } return true; }
    static string Work(string from, string to)
    {
        var names = new StringBuilder(); var head = new byte[512]; var buf = new byte[1 << 20]; int part = 0, models = 0; FileStream file = null; Action open = () => { file?.Dispose(); file = File.Create(Path.Combine(to, "models_" + ++part + ".bin")); };
        using (var raw = File.OpenRead(from)) using (var s = new GZipStream(raw, CompressionMode.Decompress))
        {
            open(); while (Fill(s, head, 512))
            {
                if (head[0] == 0) continue; done = raw.Position / (float)raw.Length; string name = Encoding.ASCII.GetString(head, 0, 100).TrimEnd('\0').Replace("./", ""); long size = 0; for (int i = 124; i < 136; i++) if (head[i] >= '0' && head[i] <= '7') size = size * 8 + head[i] - '0'; long left = (size + 511) / 512 * 512; char type = (char)head[156];
                var q = name.Split('/'); string id = q[0], what = q.Length > 1 ? q[q.Length - 1] : ""; if (type != '0' && type != '\0' || size == 0) what = "";
                int n = (int)Math.Min(left, buf.Length); if (n > 0 && !Fill(s, buf, n)) break; left -= n;
                if (what == "pathname") names.Append(id).Append('\t').Append(Encoding.UTF8.GetString(buf, 0, (int)size).Split('\n')[0]).Append('\n');
                bool fbx = what == "asset" && size > 32 && (Encoding.ASCII.GetString(buf, 0, 18) == "Kaydara FBX Binary" || Encoding.ASCII.GetString(buf, 0, 5) == "; FBX"), yaml = what == "asset" && size > 32 && size < 4000000 && Encoding.ASCII.GetString(buf, 0, 5) == "%YAML", pic = what == "preview.png";
                if (fbx || yaml || pic)
                {
                    if (file.Length + size > 300000000 && file.Length > 0) open(); var e = Encoding.ASCII.GetBytes((id + (fbx ? ".fbx" : yaml ? ".yaml" : ".png")).PadRight(64) + size.ToString().PadLeft(16)); file.Write(e, 0, 80); if (fbx) models++; long want = size;
                    { var w = file; int k = (int)Math.Min(want, n); w.Write(buf, 0, k); want -= k; while (left > 0) { n = (int)Math.Min(left, buf.Length); if (!Fill(s, buf, n)) throw new Exception("the package ends too early"); left -= n; k = (int)Math.Min(want, n); if (k > 0) w.Write(buf, 0, k); want -= k; } }
                }
                else while (left > 0) { n = (int)Math.Min(left, buf.Length); if (!Fill(s, buf, n)) break; left -= n; }
            }
            file.Dispose();
        }
        File.WriteAllText(Path.Combine(to, "names.txt"), names.ToString()); return models + " models in " + part + " files";
    }
}
