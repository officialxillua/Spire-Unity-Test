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
        public static Texture2D Pic(string name, byte[] jpg, bool own = false)
        {
            uint m = Mark(jpg); string f = null; try { f = Path.Combine(Dir, name + "." + m.ToString("x8") + ".tex"); if (File.Exists(f)) { var t = Read(File.ReadAllBytes(f), own); if (t) { Taken++; return t; } } } catch (Exception) { }
            var n = new Texture2D(2, 2, TextureFormat.RGBA32, true, true); n.LoadImage(jpg, false); n.Compress(true); Made++;
            try { var raw = n.GetRawTextureData(); int w = n.width, h = n.height, c = (int)n.format, k = n.mipmapCount; string d = Dir; Task.Run(() => Write(d, name, f, raw, w, h, c, k)); } catch (Exception) { }
            n.Apply(false, !own); return n;
        }
        static Texture2D Read(byte[] b, bool own)
        {
            if (b.Length < 28 || BitConverter.ToInt32(b, 0) != Sign) return null; int w = BitConverter.ToInt32(b, 4), h = BitConverter.ToInt32(b, 8), c = BitConverter.ToInt32(b, 12), k = BitConverter.ToInt32(b, 16), len = BitConverter.ToInt32(b, 20); uint sum = BitConverter.ToUInt32(b, 24); if (len != b.Length - 28 || w < 1 || w > 8192 || h < 1 || h > 8192 || c != (int)TextureFormat.DXT1 && c != (int)TextureFormat.DXT5) return null;
            var raw = new byte[len]; Buffer.BlockCopy(b, 28, raw, 0, len); if (Mark(raw) != sum) return null; var t = new Texture2D(w, h, (TextureFormat)c, k, true); if (t.mipmapCount != k) { UnityEngine.Object.Destroy(t); return null; } t.LoadRawTextureData(raw); t.Apply(false, !own); return t;
        }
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
