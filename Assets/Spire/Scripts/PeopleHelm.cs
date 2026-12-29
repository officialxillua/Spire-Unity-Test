using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // Helmets, hats and hoods over hair. Seen from the middle of the head, every direction has a wall: the inside of what is worn there. Hair in that direction is pressed until it fits beneath,
    // near the rim it comes out from under it little by little, and what hangs below stays as it is and swings. All of this is reckoned once for a hairstyle, a body and a helmet, on the resting figure.
    // Circlets, bands and ribbons are open above: they flatten nothing. There the band grows wider until it lies on the hair, and only presses a shallow furrow into it.
    public class HelmData
    {
        const int A = 72, B = 36; const float Gap = .005f, Slope = .30f, Far = .45f, Keep = .62f;
        public readonly WearData d; public readonly int[] corner, tris; readonly float[] wall = new float[A * B], cover = new float[A * B], shell = new float[A * B]; readonly Vector3 mid; readonly float[] near = new float[A * B], off = new float[A * B]; /* off: how far a cell is from the shell, as an angle */ readonly Vector3[] W = new Vector3[A * B]; public readonly bool open; readonly int[] put; /* the places of the outfit that belong to it */
        static readonly Dictionary<string, HelmData> all = new Dictionary<string, HelmData>(); static readonly Dictionary<string, Pressed> done = new Dictionary<string, Pressed>(); static readonly List<string> order = new List<string>();
        public static void Forget() { all.Clear(); done.Clear(); order.Clear(); }
        public static HelmData Get(string id, bool fem) { string k = id + fem; HelmData h; if (all.TryGetValue(k, out h)) return h; char how = ' '; string own = id; int tail = id.IndexOf('~'); if (tail >= 0) { how = id[tail + 1]; id = id.Substring(0, tail); } var d = WearData.Get(id, fem); h = null; if (d != null) foreach (var p in d.parts) if (p.name == "helmet" && p.n > 0) { int solid; var t = Masks.Cut(d, p, id, fem, how, out solid); if (t != null) h = new HelmData(d, t, People.Body(fem), own, how == 'm', solid); break; } return all[k] = h; }
        static int Cell(Vector3 v) { float r = v.magnitude; if (r < 1e-6f) return 0; int a = (int)((Mathf.Atan2(v.x, v.z) / (2 * Mathf.PI) + .5f) * A), b = (int)(Mathf.Acos(Mathf.Clamp(v.y / r, -1, 1)) / Mathf.PI * B); return Mathf.Clamp(b, 0, B - 1) * A + Mathf.Clamp(a, 0, A - 1); }
        static Vector3 Way(int c) { float a = ((c % A + .5f) / A - .5f) * 2 * Mathf.PI, b = (c / A + .5f) / B * Mathf.PI; return new Vector3(Mathf.Sin(b) * Mathf.Sin(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a)); }
        // between the cells it runs smoothly
        static float Read(float[] m, Vector3 v) { float r = Mathf.Max(1e-6f, v.magnitude), x = (Mathf.Atan2(v.x, v.z) / (2 * Mathf.PI) + .5f) * A - .5f, y = Mathf.Acos(Mathf.Clamp(v.y / r, -1, 1)) / Mathf.PI * B - .5f; int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y); float u = x - a, w = y - b; Func<int, int, float> g = (i, j) => m[Mathf.Clamp(j, 0, B - 1) * A + (i % A + A) % A]; return Mathf.Lerp(Mathf.Lerp(g(a, b), g(a + 1, b), u), Mathf.Lerp(g(a, b + 1), g(a + 1, b + 1), u), w); }

        readonly string own; /* its name, with what is left out of it */ readonly int solid; /* so many corners are the hood; the mask comes after them */ readonly bool face; /* only a mask: the hair stays as it is */
        HelmData(WearData d, int[] part, BodyData body, string own, bool face, int solid)
        {
            this.d = d; this.own = own; this.face = face; this.solid = solid; mid = body.J[body.Bone("Head")] + new Vector3(0, .125f, -.012f); var C = new List<int>(); var at = new Dictionary<int, int>(); tris = new int[part.Length]; for (int i = 0; i < part.Length; i++) { int v = part[i], w; if (!at.TryGetValue(v, out w)) { at[v] = w = C.Count; C.Add(v); } tris[i] = w; } corner = C.ToArray(); { var has = new HashSet<int>(); foreach (int v in corner) has.Add(d.weld[v]); put = new List<int>(has).ToArray(); }
            // the inner wall in every direction in which there is one
            Wall(d.P, near);
            // from there it opens like a cone
            var on = new List<int>(); for (int i = 0; i < near.Length; i++) if (near[i] < 8) { on.Add(i); shell[i] = 1; } for (int i = 0; i < W.Length; i++) W[i] = Way(i);
            for (int i = 0; i < W.Length; i++) { float best = 9, close = 9; foreach (int j in on) { float k = Vector3.Dot(W[i], W[j]); if (k < .2f) continue; float a = Mathf.Acos(Mathf.Min(1, k)), r = near[j] - Gap + Mathf.Max(0, a - .06f) * Slope; if (r < best) best = r; if (a < close) close = a; } wall[i] = best; off[i] = close; float u = Mathf.Clamp01(1 - (close - .07f) / Far); cover[i] = u * u * (3 - 2 * u); }
            float roof = 0, whole = 0; for (int i = 0; i < W.Length; i++) if (W[i].y > .70f) { float k = Mathf.Sqrt(1 - W[i].y * W[i].y); whole += k; roof += shell[i] * k; } open = !face && roof < whole * .5f;
        }
        // the nearest place of what is worn in every direction (9: nothing there). at: where the points of the outfit lie
        void Wall(Vector3[] at, float[] near)
        {
            for (int i = 0; i < near.Length; i++) near[i] = 9; var weld = d.weld; for (int i = 0; i < solid; i += 3)
            {
                Vector3 a = at[weld[corner[tris[i]]]], b = at[weld[corner[tris[i + 1]]]], c = at[weld[corner[tris[i + 2]]]]; int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((b - a).magnitude, Mathf.Max((c - a).magnitude, (c - b).magnitude)) / .005f), 1, 40);
                for (int x = 0; x <= n; x++) for (int y = 0; y <= n - x; y++) { var p = a + (b - a) * (x / (float)n) + (c - a) * (y / (float)n) - mid; if (p.y < -.16f) continue; float r = p.magnitude; int k = Cell(p); if (r < near[k]) near[k] = r; }
            }
        }
        // the cells of the band itself: close to the head, and neither what dangles from it nor what covers the face
        List<int> Band(float[] near, float[] bone, float[] more) { var o = new List<int>(); for (int i = 0; i < near.Length; i++) if (near[i] < 8 && W[i].y > -.38f && near[i] < bone[i] + (more != null ? more[i] : 0) + .06f) o.Add(i); return o; }
        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }
        // how deep a point of the hair lies when what reached from the skull (s) to f has to fit beneath w. What reaches further, a tail or a lock that hangs down, comes along as it is
        static float Squeeze(float r, float s, float f, float w) { if (f <= w) return r; float low = Mathf.Min(s, w - .003f); return r <= low ? r : r <= f ? low + (r - low) * Mathf.Clamp01((w - low) / Mathf.Max(1e-4f, f - low)) : r - (f - w); }
        // a circlet over this hair: o.off says how much further out every direction of it lies, dent and wall how the hair beneath gives way
        void Lay(HairData h, int k, float[] bone, Pressed o, out float[] wall, out float[] dent)
        {
            wall = new float[A * B]; dent = new float[A * B]; var thick = new float[A * B]; foreach (var r0 in h.P[k]) { var p = r0 - mid; int c = Cell(p); thick[c] = Mathf.Max(thick[c], p.magnitude); } Fill(thick, false); var on = Band(near, bone, null); if (on.Count == 0) return;
            var need = new float[on.Count]; for (int i = 0; i < need.Length; i++) { int c = on[i]; float t = Mathf.Min(thick[c], bone[c] + .06f); need[i] = t > bone[c] + .002f ? Mathf.Max(0, bone[c] + Mathf.Max(.007f, Keep * (t - bone[c])) + Gap - near[c]) : 0; }
            // a tail at the back must not pull it out of shape
            var sorted = (float[])need.Clone(); Array.Sort(sorted); float top = sorted[sorted.Length / 2] + .010f; var way = o.wide = new float[A * B];
            for (int i = 0; i < way.Length; i++) { float s = 0, all = 0; for (int j = 0; j < need.Length; j++) { float g = Mathf.Exp((Vector3.Dot(W[i], W[on[j]]) - 1) * 22.2f) + 1e-7f; s += g * Mathf.Min(top, need[j]); all += g; } way[i] = s / all; }
            var at = (Vector3[])d.P.Clone(); Widen(way, d.P, at); var next = new float[A * B]; Wall(at, next); on = Band(next, bone, way);
            for (int i = 0; i < wall.Length; i++) { float s = 0, all = 0, close = -1; foreach (int j in on) { float c = Vector3.Dot(W[i], W[j]); if (c > close) close = c; if (c < .82f) continue; float g = Mathf.Exp((c - 1) * 247) + 1e-9f; s += g * (next[j] - Gap); all += g; } wall[i] = all > 0 ? s / all : 9; dent[i] = Smooth(1 - (Mathf.Acos(Mathf.Clamp(close, -1, 1)) - .06f) / .38f); }
        }
        void Widen(float[] way, Vector3[] rest, Vector3[] at) { foreach (int i in put) { var p = rest[i] - mid; float r = p.magnitude; if (r > 1e-5f) at[i] += p * (Read(way, p) / r); } }
        /// moves the points of a circlet out onto this hair (null: a bald head, nothing moves)
        public void Widen(HairData hair, BodyData body, Vector3[] at) { if (open && hair != null) { var o = Press(hair, body); if (o.wide != null) Widen(o.wide, d.P, at); } }
        /// how far a point sticks out of the shell (metres; 0: beneath it, or not under it at all). For tests
        public float Out(Vector3 p) { p -= mid; int c = Cell(p); return shell[c] > 0 ? Mathf.Max(0, p.magnitude - wall[c] - Gap) : 0; }

        public class Pressed { public Vector3[] P; public BoneWeight[] W; public bool[] stiff; public float[] wide; }
        /// the hair of this style as it lies under this helmet
        public Pressed Press(HairData h, BodyData body)
        {
            string key = h.style + own + body.female; Pressed o; if (done.TryGetValue(key, out o)) return o; int k = body.female ? 0 : 1; var P = h.P[k]; o = new Pressed { P = new Vector3[h.n], W = new BoneWeight[h.n], stiff = new bool[h.nb] }; if (face) { Array.Copy(P, o.P, h.n); Array.Copy(h.W, o.W, h.n); done[key] = o; order.Add(key); return o; }
            // how thick skull and hair are in every direction
            var bone = new float[A * B]; var full = new float[A * B]; for (int i = 0; i < body.n; i++) { var p = new Vector3(-body.uv[i].x, body.uv[i].y, body.uv[i].z) - mid; if (p.y < -.12f || p.magnitude > .16f) continue; int c = Cell(p); bone[c] = Mathf.Max(bone[c], p.magnitude); } foreach (var r0 in P) { var p = r0 - mid; int c = Cell(p); full[c] = Mathf.Max(full[c], p.magnitude); } Fill(bone, false); Fill(full, true); var cover = this.cover; float[] ring = null; if (open) Lay(h, k, bone, o, out ring, out cover);
            for (int i = 0; i < h.n; i++)
            {
                var v = P[i] - mid; float r = v.magnitude; if (r < 1e-4f) { o.P[i] = P[i]; o.W[i] = h.W[i]; continue; } float s = Read(bone, v), f = Read(full, v), c = Read(cover, v), w, q;
                // the locks keep their order, one above the other, only closer together
                if (open) { w = Mathf.Max(Read(ring, v), s + .006f); /* never into the skin */ q = c > 0 ? r + (Squeeze(r, s, Mathf.Min(f, s + .06f), w) - r) * c : r; }
                else
                {
                    w = Read(wall, v); /* below the rim it lies on the skin, not in it */ w = Mathf.Max(w, Mathf.Lerp(w, s + .009f, Mathf.Clamp01((.75f - Read(shell, v)) * 2.5f)));
                    if (d.Hooded) { q = f > w ? Mathf.Min(Squeeze(r, s, f, w), w) : r; }
                    // what hangs out below a helmet is not drawn up to it: down there only what lies close to the head gives way
                    else { float down = Mathf.Clamp01((-.15f - v.y / r) / .3f); f = Mathf.Lerp(f, Mathf.Min(f, Mathf.Max(s + .07f, w + .01f)), down); q = Squeeze(r, s, f, w); q = Mathf.Lerp(q, r, down * (1 - Smooth((.55f - Read(off, v)) / .40f))); }
                }
                o.P[i] = mid + v * (q / r);
                var b = h.W[i]; if (c > .003f) { float u = 1 - c; b.weight0 *= u; b.weight1 *= u; b.weight2 *= u; b.weight3 *= u; if (b.boneIndex0 == 0) b.weight0 += c; else if (b.boneIndex1 == 0) b.weight1 += c; else if (b.boneIndex2 == 0) b.weight2 += c; else { b.boneIndex3 = 0; b.weight3 = c; } float all = b.weight0 + b.weight1 + b.weight2 + b.weight3; b.weight0 /= all; b.weight1 /= all; b.weight2 /= all; b.weight3 /= all; b = Sort(b); } o.W[i] = b;
            }
            for (int i = 0; i < h.nb; i++) o.stiff[i] = Read(cover, h.end[k][i] - mid) > .55f; done[key] = o; order.Add(key); if (order.Count > 40) { done.Remove(order[0]); order.RemoveAt(0); } return o;
        }
        static BoneWeight Sort(BoneWeight b) { for (int n = 0; n < 3; n++) { if (b.weight1 > b.weight0) { float w = b.weight0; int i = b.boneIndex0; b.weight0 = b.weight1; b.boneIndex0 = b.boneIndex1; b.weight1 = w; b.boneIndex1 = i; } if (b.weight2 > b.weight1) { float w = b.weight1; int i = b.boneIndex1; b.weight1 = b.weight2; b.boneIndex1 = b.boneIndex2; b.weight2 = w; b.boneIndex2 = i; } if (b.weight3 > b.weight2) { float w = b.weight2; int i = b.boneIndex2; b.weight2 = b.weight3; b.boneIndex2 = b.boneIndex3; b.weight3 = w; b.boneIndex3 = i; } } return b; }
        // cells in which nothing lies take over from their neighbours. wide: the greatest of the neighbours counts too
        static void Fill(float[] m, bool wide) { for (int n = 0; n < 6; n++) { var o = (float[])m.Clone(); for (int i = 0; i < m.Length; i++) { if (o[i] > 0 && !(wide && n == 0)) continue; float s = 0; int c = 0; float top = o[i]; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { int b = i / A + y; if (b < 0 || b >= B) continue; float v = o[b * A + (i % A + x + A) % A]; if (v > 0) { s += v; c++; top = Mathf.Max(top, v); } } if (c > 0) m[i] = wide ? top : s / c; } } }
    }

    // a helmet on a head: a piece of its own, so that it can come from another set than the rest
    public class FigureHelm
    {
        public readonly HelmData h; readonly Figure f; readonly GameObject g; readonly Mesh mesh; readonly Material mat; public readonly SkinnedMeshRenderer skin; readonly Vector3[] at, low, now; HairData hair;
        public FigureHelm(Figure f, HelmData h)
        {
            this.f = f; this.h = h; var d = h.d; int n = h.corner.Length; at = new Vector3[d.nw]; now = new Vector3[d.nw]; low = d.low; var W = new BoneWeight[n]; var uv = new Vector4[n]; for (int i = 0; i < n; i++) { W[i] = d.W[h.corner[i]]; uv[i] = d.uv[h.corner[i]]; uv[i].z = (int)uv[i].z & 7; } mat = new Material(Mats.Get("SpireWear")) { name = "Helmet " + d.id }; var t = d.Paint; mat.SetFloat("_Pic", t ? 1 : 0); if (t) mat.SetTexture("_MainTex", t);
            mesh = new Mesh { name = "Helmet " + d.id }; mesh.MarkDynamic(); mesh.SetVertices(new Vector3[n]); mesh.SetNormals(new Vector3[n]); mesh.SetUVs(0, uv); mesh.boneWeights = W; mesh.triangles = h.tris; g = new GameObject("Helmet " + d.id); g.transform.SetParent(f.root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = mat;
        }
        /// the hair it is worn over (null: none). A circlet lies on the hair
        public void Over(HairData d) { if (hair == d) return; hair = d; if (h.open) Shape(); }
        public void Shape()
        {
            var d = h.d; int n = h.corner.Length; d.Place(f.look, at); h.Widen(hair, f.body, at); d.Normals(at, now); var P = new Vector3[n]; var N = new Vector3[n]; var T = new Vector4[n]; for (int i = 0; i < n; i++) { int v = h.corner[i], w = d.weld[v]; P[i] = at[w]; N[i] = Facing.Unit(d.N[v] + now[w] - low[w]); T[i] = new Vector4(now[w].x, now[w].y, now[w].z, 1); }
            mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetTangents(T); mesh.bindposes = f.soft.Rest(); mesh.RecalculateBounds(); skin.bones = f.skins; skin.sharedMesh = mesh; f.Soft(skin);
        }
        public void Destroy() { UnityEngine.Object.Destroy(g); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(mat); }
    }
}
