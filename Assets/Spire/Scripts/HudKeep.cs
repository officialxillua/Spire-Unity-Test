// Otto, round 6 (steps 04, 06, 07): a part of the HUD that does not change (first: the row of key hints at the foot) is drawn ONCE into a picture of its own and from then on laid on the
// screen as that one picture, instead of its many draws in every picture. ON since step 07: Owen's run 7 photographed it against the old way with every dot the same (only the frame
// rate line differed, which changes by itself), and it saved .4 to .6 ms a picture. Developer menu > "Key hints as one picture" turns it on. OFF again since 31 December, afternoon: Owen saw the HUD flicker; half a millisecond is not worth the doubt.
// How: the part is drawn twice into a picture as large as the screen, once on black and once on white, with none of Unity's own matrices touched, so words and pictures are drawn exactly
// as on the screen. From the two, what each dot covers and its colour follow exactly (the GUI's own cover number is too high where two things lie over each other: run 4). The part is cut out.
// The picture is made anew whenever anything it depends on changes: place, size, strength (HUD arrangement), the size of the words, the size of the window, the words themselves.
// While that changes from picture to picture (a fade, the arranger moving it) the part is drawn the old way; so it is whenever a picture cannot be made.
//   while (HudKeep.Draw("keys", area, HudKeep.Words(KeyLine))) { ...the old drawing, unchanged... }
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class HudKeep
    {
        public static bool On = false; public static int Made, Failed, Shown; public static string Says = "";
        /// true while a part is being drawn into its picture
        public static bool Catching { get { return phase == 1 || phase == 2; } }
        struct Sig { public float sx, sy, tx, ty, a, words, part, back; public int w, h, extra; public bool Same(ref Sig o) { return sx == o.sx && sy == o.sy && tx == o.tx && ty == o.ty && a == o.a && words == o.words && part == o.part && back == o.back && w == o.w && h == o.h && extra == o.extra; } }
        class Kept { public Texture2D pic; public Rect at; public Sig sig, seen; public int same; public float next; public bool bad; }
        static readonly Dictionary<string, Kept> all = new Dictionary<string, Kept>(); static int phase, x0, y0, w, h, fullW, fullH; static Kept now; static RenderTexture rt, before; static Matrix4x4 keepM; static Color32[] dark;
        static int flip = -1; /* which way up a picture of the screen's size is read back: -1 not known yet, 0 upright, 1 on its head, 2 the test square was not found: nothing can be kept */
        static int part = -1; /* may the part alone be read (quicker than the whole picture)? -1 not known yet: the first picture is read both ways and compared; 1 yes; 0 no, the whole is read */

        /// a number for the words of a part: when a word changes (other keys, another language), the picture is made anew
        public static int Words(string[] s) { int k = 17; if (s != null) for (int i = 0; i < s.Length; i++) k = k * 31 + (s[i] == null ? 0 : s[i].GetHashCode()); return k; }

        /// the part's drawing stands in a while loop around this. It runs once (the old way), not at all (the kept picture was laid down), or twice (the picture is being made)
        public static bool Draw(string id, Rect area, int extra = 0)
        {
            if (phase == 9) { phase = 0; return false; }
            if (phase == 1) { try { dark = Read(); GL.Clear(true, true, Color.white); phase = 2; return true; } catch (System.Exception e) { Fail(e); return false; } }
            if (phase == 2) { try { var light = Read(); Restore(); Build(now, dark, light); dark = null; phase = 0; if (now.pic) Show(now); } catch (System.Exception e) { Fail(e); } return false; }
            if (!On) { if (all.Count > 0) Clear(); phase = 9; return true; }
            var ev = Event.current; if (ev == null || ev.type != EventType.Repaint || flip == 2) { phase = 9; return true; }
            Kept k; if (!all.TryGetValue(id, out k)) all[id] = k = new Kept();
            var m = GUI.matrix; var s = new Sig { sx = m.m00, sy = m.m11, tx = m.m03, ty = m.m13, a = Mx.A, words = Mx.TextSize, part = Mx.Part_, back = Mx.Back, w = Screen.width, h = Screen.height, extra = extra };
            if (k.pic && s.Same(ref k.sig)) { Show(k); return false; }
            if (k.bad || m.m01 != 0 || m.m10 != 0) { phase = 9; return true; }
            if (!s.Same(ref k.seen)) { k.seen = s; k.same = 0; phase = 9; return true; }
            if (++k.same < 3 || Time.unscaledTime < k.next) { phase = 9; return true; } // only what has stood still for three pictures is kept, and at most twice a second
            k.next = Time.unscaledTime + .5f; float fx = m.m03 + area.x * m.m00, fy = m.m13 + area.y * m.m11; fullW = Screen.width; fullH = Screen.height;
            x0 = Mathf.Max(0, Mathf.FloorToInt(fx) - 1); y0 = Mathf.Max(0, Mathf.FloorToInt(fy) - 1); w = Mathf.Min(fullW, Mathf.CeilToInt(fx + area.width * m.m00) + 1) - x0; h = Mathf.Min(fullH, Mathf.CeilToInt(fy + area.height * m.m11) + 1) - y0;
            if (w < 2 || h < 2 || fullW < 32 || fullH < 32) { phase = 9; return true; }
            try
            {
                now = k; before = RenderTexture.active; keepM = m; rt = RenderTexture.GetTemporary(fullW, fullH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); RenderTexture.active = rt;
                if (flip < 0)
                {
                    // once: a white square near the upper left corner, drawn the GUI's own way. Where it lies in what is read back tells which way up such pictures are
                    GL.Clear(true, true, new Color(0, 0, 0, 0)); GUI.matrix = Matrix4x4.identity; var c = GUI.color; GUI.color = Color.white; GUI.DrawTexture(new Rect(8, 8, 8, 8), Texture2D.whiteTexture, ScaleMode.StretchToFill, true); GUI.color = c; GUI.matrix = m;
                    var p = ReadAll(); bool up = p[(fullH - 1 - 12) * fullW + 12].a > 128, down = p[12 * fullW + 12].a > 128; flip = up && !down ? 0 : down && !up ? 1 : 2;
                    if (flip == 2) { Restore(); Failed++; Says = "the test square was not found in a picture of the screen's size: the parts stay drawn the old way"; phase = 9; return true; }
                }
                GL.Clear(true, true, new Color(0, 0, 0, 0)); phase = 1; return true;
            }
            catch (System.Exception e) { Fail(e); phase = 9; return true; }
        }
        static Color32[] ReadAll() { var t = new Texture2D(fullW, fullH, TextureFormat.RGBA32, false); try { t.ReadPixels(new Rect(0, 0, fullW, fullH), 0, 0); t.Apply(false); return t.GetPixels32(); } finally { Object.Destroy(t); } }
        // the part cut out of the whole picture. Rows of what is read count from below; the part's rows are kept from below too, upright
        static Color32[] Cut() { var p = ReadAll(); var o = new Color32[w * h]; for (int r = 0; r < h; r++) { int gy = y0 + h - 1 - r, row = flip == 1 ? gy : fullH - 1 - gy; System.Array.Copy(p, row * fullW + x0, o, r * w, w); } return o; }
        // the part alone, read straight from the picture: much less to read. Its rows come from below as they lie in the picture, so a picture on its head is turned here
        static Color32[] Alone()
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); Color32[] p; try { t.ReadPixels(new Rect(x0, flip == 1 ? y0 : fullH - y0 - h, w, h), 0, 0); t.Apply(false); p = t.GetPixels32(); } finally { Object.Destroy(t); }
            if (flip == 1) { var line = new Color32[w]; for (int r = 0; r < h / 2; r++) { int q = h - 1 - r; System.Array.Copy(p, r * w, line, 0, w); System.Array.Copy(p, q * w, p, r * w, w); System.Array.Copy(line, 0, p, q * w, w); } }
            return p;
        }
        static Color32[] Read()
        {
            if (part == 1) return Alone(); var o = Cut(); if (part == 0) return o;
            // the first time both ways are read and compared dot by dot: only if they are the same is the quicker one used from then on
            try { var q = Alone(); bool same = q.Length == o.Length; for (int i = 0; same && i < o.Length; i++) if (o[i].r != q[i].r || o[i].g != q[i].g || o[i].b != q[i].b || o[i].a != q[i].a) same = false; part = same ? 1 : 0; } catch (System.Exception) { part = 0; }
            return o;
        }
        static void Restore() { if (rt) { RenderTexture.active = before; RenderTexture.ReleaseTemporary(rt); rt = null; GUI.matrix = keepM; } }
        static void Fail(System.Exception e) { Restore(); phase = 0; dark = null; Failed++; if (now != null) now.bad = true; Says = "the picture could not be made: " + e.GetType().Name + " " + e.Message; }
        // on black a dot shows colour times cover, on white the same plus what is left of the white: so cover = 1 - (white - black), colour = black / cover
        static void Build(Kept k, Color32[] b, Color32[] l)
        {
            int n = b.Length, any = 0; var o = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                var p = b[i]; var q = l[i]; int a = 255 - ((q.r - p.r) + (q.g - p.g) + (q.b - p.b) + 1) / 3; if (a <= 0) continue; if (a > 255) a = 255; any++; int half = a / 2;
                o[i] = new Color32((byte)Mathf.Min(255, (p.r * 255 + half) / a), (byte)Mathf.Min(255, (p.g * 255 + half) / a), (byte)Mathf.Min(255, (p.b * 255 + half) / a), (byte)a);
            }
            if (k.pic) Object.Destroy(k.pic); k.pic = null;
            if (any == 0) { k.bad = true; Failed++; Says = "nothing arrived in the picture (" + w + " x " + h + "): this part stays drawn the old way"; return; }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave, name = "HUD part kept" }; t.SetPixels32(o); t.Apply(false, true);
            k.pic = t; k.at = new Rect(x0, y0, w, h); k.sig = k.seen; Made++; Says = "picture of " + w + " x " + h + " dots at " + x0 + "," + y0 + ", " + any + " of them with something in them; the screen's picture is read " + (flip == 1 ? "on its head" : "upright") + (part == 1 ? ", the part alone" : part == 0 ? ", whole (the part alone read differently)" : "");
        }
        static void Show(Kept k) { var m = GUI.matrix; var c = GUI.color; GUI.matrix = Matrix4x4.identity; GUI.color = Color.white; HudCost.Draws++; Shown++; GUI.DrawTexture(k.at, k.pic, ScaleMode.StretchToFill, true); GUI.color = c; GUI.matrix = m; }
        /// at the start of every drawing of the menus: if the last one broke off in the middle of a picture, all is put back
        public static void Reset() { if (phase == 1 || phase == 2) { Restore(); Failed++; if (now != null) now.bad = true; Says = "the drawing broke off while the picture was made"; } phase = 0; }
        public static void Clear() { foreach (var k in all.Values) if (k.pic) Object.Destroy(k.pic); all.Clear(); }
    }
}
