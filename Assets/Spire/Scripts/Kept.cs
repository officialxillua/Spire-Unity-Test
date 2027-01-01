// Pictures that come as JPG and have to be pressed for the graphics card. That takes long, so it is done once on every computer: what came of it is kept in the folder of the game's own data
// (Textures) and taken from there the next time. If anything about it is not as it should be, it is simply done again.
using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    public static class Kept
    {
        const int Sign = 0x31545053; static string dir; static string Dir { get { return dir ?? (dir = Path.Combine(Application.persistentDataPath, "Textures")); } } public static int Taken, Made;
        static uint Mark(byte[] b) { uint h = 2166136261; for (int i = 0; i < b.Length; i += 31) h = (h ^ b[i]) * 16777619; return h ^ (uint)b.Length; }
        // name: how the file is called; two pictures never share one. own: may be read again later (for copying into a stack)
        // ---- Juno: reading ahead. The kept form of a picture is a file of up to 43 MB (the palace); reading it, copying it and adding it up was done on the main thread,
        // one picture after the other. Ahead begins that beside the game, for pictures that are about to be asked for; Pic then only hands the numbers to the graphics card.
        // If nobody called Ahead, or the file is not there, everything is as it was. Ms: what Pic cost on the main thread so far, for the log
        class Got { public int w, h, c, k; public byte[] raw; }
        static readonly System.Collections.Generic.Dictionary<string, Task<Got>> ahead = new System.Collections.Generic.Dictionary<string, Task<Got>>(); public static double Ms; public static int Early;
        public static void Ahead(string name, byte[] jpg) { try { string f = Path.Combine(Dir, name + "." + Mark(jpg).ToString("x8") + ".tex"); if (!ahead.ContainsKey(f)) ahead[f] = Task.Run(() => { try { return File.Exists(f) ? Open(File.ReadAllBytes(f)) : null; } catch (Exception) { return null; } }); } catch (Exception) { } }
        public static Texture2D Pic(string name, byte[] jpg, bool own = false) { var w = System.Diagnostics.Stopwatch.StartNew(); try { return Pic_(name, jpg, own); } finally { Ms += w.Elapsed.TotalMilliseconds; } }
        static Texture2D Pic_(string name, byte[] jpg, bool own)
        {
            uint m = Mark(jpg); string f = null; try { f = Path.Combine(Dir, name + "." + m.ToString("x8") + ".tex"); Task<Got> a; Got g = null; if (ahead.TryGetValue(f, out a)) { ahead.Remove(f); g = a.Result; if (g != null) Early++; } else if (File.Exists(f)) g = Open(File.ReadAllBytes(f)); var t = Make(g, own); if (t) { Taken++; return t; } } catch (Exception) { }
            var n = new Texture2D(2, 2, TextureFormat.RGBA32, true, true); n.LoadImage(jpg, false); n.Compress(true); Made++;
            try { var raw = n.GetRawTextureData(); int w = n.width, h = n.height, c = (int)n.format, k = n.mipmapCount; string d = Dir; Task.Run(() => Write(d, name, f, raw, w, h, c, k)); } catch (Exception) { }
            n.Apply(false, !own); return n;
        }
        // Juno: Read in two halves. Open needs nothing of Unity and may run beside the game; Make is the part for the main thread. Together they do what Read did, check for check
        static Got Open(byte[] b)
        {
            if (b.Length < 28 || BitConverter.ToInt32(b, 0) != Sign) return null; int w = BitConverter.ToInt32(b, 4), h = BitConverter.ToInt32(b, 8), c = BitConverter.ToInt32(b, 12), k = BitConverter.ToInt32(b, 16), len = BitConverter.ToInt32(b, 20); uint sum = BitConverter.ToUInt32(b, 24); if (len != b.Length - 28 || w < 1 || w > 8192 || h < 1 || h > 8192 || c != (int)TextureFormat.DXT1 && c != (int)TextureFormat.DXT5) return null;
            var raw = new byte[len]; Buffer.BlockCopy(b, 28, raw, 0, len); if (Mark(raw) != sum) return null; return new Got { w = w, h = h, c = c, k = k, raw = raw };
        }
        static Texture2D Make(Got g, bool own) { if (g == null) return null; var t = new Texture2D(g.w, g.h, (TextureFormat)g.c, g.k, true); if (t.mipmapCount != g.k) { UnityEngine.Object.Destroy(t); return null; } t.LoadRawTextureData(g.raw); t.Apply(false, !own); return t; }
        static void Write(string d, string name, string f, byte[] raw, int w, int h, int c, int k)
        {
            try
            {
                Directory.CreateDirectory(d); foreach (var old in Directory.GetFiles(d, name + ".*.tex")) if (old != f) File.Delete(old); string tmp = f + ".new"; using (var s = new BinaryWriter(File.Create(tmp))) { s.Write(Sign); s.Write(w); s.Write(h); s.Write(c); s.Write(k); s.Write(raw.Length); s.Write(Mark(raw)); s.Write(raw); } if (File.Exists(f)) File.Delete(f); File.Move(tmp, f);
            }
            catch (Exception) { }
        }
    }
}
