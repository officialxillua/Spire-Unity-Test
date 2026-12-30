// Finds the spots of every outfit that can be dyed, and writes them into Resources/SpireWear/dyes.txt (Dyes.cs reads them). Menu Spire > Find the dye spots.
// Nobody has to do that by hand: as soon as an outfit pack or its paint changes in the project, it is done for the outfits in it. A new outfit needs nothing but its line in list.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SpireTest
{
#if UNITY_EDITOR
    public class SpireDyeSpots : AssetPostprocessor
    {
        const string Dir = "Assets/Spire/Resources/SpireWear/", To = Dir + "dyes.txt"; static bool asked;
        static void OnPostprocessAllAssets(string[] came, string[] gone, string[] moved, string[] from) { if (asked || Application.isBatchMode) return; foreach (var p in came) if (p.StartsWith(Dir, StringComparison.Ordinal) && (p.Contains("/pack_") || p.EndsWith(".jpg", StringComparison.Ordinal) && !p.Contains("/arm_") || p.EndsWith("/list.txt", StringComparison.Ordinal))) { asked = true; EditorApplication.delayCall += Soon; return; } }
        static void Soon() { if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Soon; return; } asked = false; Find(false); }
        [MenuItem("Spire/Find the dye spots", priority = 29)] static void All() { Find(true); }
        // all: every outfit anew, else only those whose files are not the ones they were read from
        static void Find(bool all)
        {
            var old = new Dictionary<string, string>(); if (File.Exists(To)) foreach (var l in File.ReadAllLines(To)) { int c = l.IndexOf('|'); if (c > 0 && l[0] != '#') old[l.Substring(0, c)] = l; } var o = new List<string> { DyeFinder.Title }; int n = 0; byte[] rgb = null; int side = 0; string has = "";
            try
            {
                WearData.Forget(); var list = File.ReadAllLines(Dir + "list.txt"); for (int i = 0; i < list.Length; i++)
                {
                    var q = list[i].Trim().Split(' '); if (q.Length != 2 || q[0] == "under") continue; foreach (bool fem in new[] { true, false })
                    {
                        string k = q[0] + (fem ? "_f" : "_m"), was; var pack = new FileInfo(Dir + "pack_" + q[1] + (fem ? "_f" : "_m") + ".bytes"); if (!pack.Exists) continue; old.TryGetValue(k, out was); if (!all && was != null && DyeFinder.Same(was, pack.Length, p => { var j = new FileInfo(Dir + p + ".jpg"); return j.Exists ? j.Length : 0; })) { o.Add(was); continue; }
                        if (EditorUtility.DisplayCancelableProgressBar("The dye spots", k, i / (float)list.Length)) return; try
                        {
                            var d = WearData.Get(q[0], fem); if (d == null) continue; string f = Dir + d.paint + ".jpg"; if (string.IsNullOrEmpty(d.paint) || !File.Exists(f)) continue; if (has != d.paint) { var t = new Texture2D(2, 2, TextureFormat.RGB24, false, true); t.LoadImage(File.ReadAllBytes(f)); side = t.width; var c = t.GetPixels32(); rgb = new byte[side * side * 3]; for (int y = 0; y < side; y++) for (int x = 0; x < side; x++) { var v = c[(side - 1 - y) * side + x]; int a = (y * side + x) * 3; rgb[a] = v.r; rgb[a + 1] = v.g; rgb[a + 2] = v.b; } UnityEngine.Object.DestroyImmediate(t); has = d.paint; }
                            var e = new DyeFinder(); e.Add(d, rgb, side); o.Add(e.Line(k) + DyeFinder.Sign(pack.Length, d.paint, new FileInfo(f).Length)); n++;
                        }
                        catch (Exception x) { Debug.LogException(x); if (was != null) o.Add(was); }
                    }
                }
                if (n == 0 && o.Count == old.Count + 1) return; File.WriteAllText(To, string.Join("\n", o.ToArray()) + "\n"); AssetDatabase.ImportAsset(To); Debug.Log("Spire: dye spots found for " + n + " outfits, " + (o.Count - 1) + " in the list");
            }
            finally { EditorUtility.ClearProgressBar(); WearData.Forget(); }
        }
    }
#endif
    /// finds the spots of an outfit that can be dyed: out of its shape (Dyes.Seats) and the colours of its paint. No hand work: a new outfit is read like the others
    public class DyeFinder
    {
        // what may be a spot, in the order of the page. Dyes.Names has their names
        const int Top = 0, Sleeves = 1, Legs = 2, Skirt = 3, Cape = 4, Collar = 5, Belt = 6, Trim = 7, Detail = 8, Leather = 9, Boots = 10, Gloves = 11, Metal = 12, Metal2 = 13, Stone = 14, Head = 15, Kinds = 16, Seats = 10, Mats = 5, Most = 8;
        class Pool { public readonly Dictionary<int, float> bin = new Dictionary<int, float>(); public float all; public void Add(int rgb, float a) { float o; int k = rgb >> 3 & 0x1f1f1f; bin.TryGetValue(k, out o); bin[k] = o + a; all += a; } public void Add(Pool p) { foreach (var q in p.bin) { float o; bin.TryGetValue(q.Key, out o); bin[q.Key] = o + q.Value; } all += p.all; } }
        class Group { public Vector3 c, f; public float a; public Pool pool = new Pool(); }
        readonly Pool[] pools = new Pool[Seats * Mats]; float whole; readonly byte[] cell = new byte[Side * Side]; readonly int[] dot = new int[Side * Side]; const int Side = 1024; /* the paint once more, small: whose each dot is, and its colour */
        public DyeFinder() { for (int i = 0; i < pools.Length; i++) pools[i] = new Pool(); }
        static Vector3 Rgb(int bin) { return new Vector3((bin >> 16 & 31) * 8 + 4, (bin >> 8 & 31) * 8 + 4, (bin & 31) * 8 + 4) / 255f; }

        /// one body of the outfit, read with its seats (Dyes.Seat). rgb: the paint, three bytes a dot, first row on top, side dots a side
        public void Add(WearData d, byte[] rgb, int side)
        {
            const int n = Side; for (int t = 0; t < d.tri.Length / 3; t++)
            {
                int a = d.tri[t * 3], b = d.tri[t * 3 + 1], c = d.tri[t * 3 + 2]; float area = Vector3.Cross(d.P[d.weld[b]] - d.P[d.weld[a]], d.P[d.weld[c]] - d.P[d.weld[a]]).magnitude * .5f; if (area <= 0) continue; int m = Math.Min(Mats - 1, (int)d.uv[a].z & 7); int at_ = (int)d.uv[a].z / 32 * Mats + m; var pool = pools[at_]; whole += area;
                float ax = d.uv[a].x * n, ay = (1 - d.uv[a].y) * n, bx = d.uv[b].x * n, by = (1 - d.uv[b].y) * n, cx = d.uv[c].x * n, cy = (1 - d.uv[c].y) * n, det = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); int x0 = Math.Max(0, (int)Math.Min(ax, Math.Min(bx, cx))), x1 = Math.Min(n - 1, (int)Math.Max(ax, Math.Max(bx, cx))), y0 = Math.Max(0, (int)Math.Min(ay, Math.Min(by, cy))), y1 = Math.Min(n - 1, (int)Math.Max(ay, Math.Max(by, cy))), hit = 0; at.Clear();
                if (Math.Abs(det) > 1e-6f) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float px = x + .5f - ax, py = y + .5f - ay, u = (px * (cy - ay) - (cx - ax) * py) / det, v = ((bx - ax) * py - px * (by - ay)) / det; if (u < 0 || v < 0 || u + v > 1) continue; hit++; at.Add(y * n + x); }
                if (hit == 0) { at.Add(Math.Min(n - 1, Math.Max(0, (int)((ay + by + cy) / 3))) * n + Math.Min(n - 1, Math.Max(0, (int)((ax + bx + cx) / 3)))); hit = 1; } foreach (int q in at) { int o = (q / n * side / n * side + q % n * side / n) * 3; int col = rgb[o] << 16 | rgb[o + 1] << 8 | rgb[o + 2]; pool.Add(col, area / hit); int w = q / n * Side + q % n; cell[w] = (byte)(1 + at_); dot[w] = col; }
            }
        }
        readonly List<int> at = new List<int>();

        /// the way the shader tells colours apart: hue and strength count more than light, for a fold is only darker (Feel in SpireWear.shader)
        public static Vector3 Feel(Vector3 b) { float l = Light(b), q = 1 / (l + .16f); return new Vector3((b.x - b.z) * q * .62f, (b.y - (b.x + b.z) * .5f) * q * .9f, l * 1.15f); }
        public static float Light(Vector3 b) { return b.x * .30f + b.y * .59f + b.z * .11f; }

        // the colours of a pool: seeds as far apart as they can be, then the usual rounds, then whatever has no valley between it and its neighbour becomes one
        static List<Group> Split(Pool p, int most, float near)
        {
            var L = new List<Group>(); if (p.all <= 0) return L; var K = new int[p.bin.Count]; var A = new float[K.Length]; int n = 0; foreach (var q in p.bin) { K[n] = q.Key; A[n++] = q.Value; } Array.Sort(K, A); var F = new Vector3[n]; for (int i = 0; i < n; i++) F[i] = Feel(Rgb(K[i]));
            var C = new List<Vector3>(); { int top = 0; for (int i = 0; i < n; i++) if (A[i] > A[top]) top = i; C.Add(F[top]); } var near_ = new float[n]; for (int i = 0; i < n; i++) near_[i] = 9; while (C.Count < most) { int best = -1; float w = 0; for (int i = 0; i < n; i++) { near_[i] = Math.Min(near_[i], (F[i] - C[C.Count - 1]).magnitude); float q = near_[i] * near_[i] * (float)Math.Sqrt(A[i] / p.all); if (A[i] > p.all * .0004f && q > w) { w = q; best = i; } } if (best < 0 || near_[best] < near) break; C.Add(F[best]); }
            var mine = new int[n]; for (int r = 0; r < 14; r++) { var s = new Vector3[C.Count]; var a = new float[C.Count]; for (int i = 0; i < n; i++) { int b = 0; float w = 99; for (int k = 0; k < C.Count; k++) { float q = (F[i] - C[k]).sqrMagnitude; if (q < w) { w = q; b = k; } } mine[i] = b; s[b] += F[i] * A[i]; a[b] += A[i]; } for (int k = 0; k < C.Count; k++) if (a[k] > 0) C[k] = s[k] / a[k]; }
            for (int k = 0; k < C.Count; k++) { var g = new Group(); for (int i = 0; i < n; i++) if (mine[i] == k) { g.a += A[i]; g.c += Rgb(K[i]) * A[i]; g.pool.bin[K[i]] = A[i]; } if (g.a <= 0) continue; g.pool.all = g.a; g.c /= g.a; g.f = Feel(g.c); L.Add(g); }
            while (L.Count > 1) { int x = -1, y = -1; float w = 99; for (int i = 0; i < L.Count; i++) for (int k = 0; k < i; k++) { float q = (L[i].f - L[k].f).magnitude; if (q < w && (q < near || !Valley(L[i], L[k]))) { w = q; x = i; y = k; } } if (x < 0) break; Join(L, x, y); }
            L.Sort((a, b) => b.a.CompareTo(a.a)); return L;
        }
        bool Worth(int at_, Group g, Group main, List<List<Group>> H) { float d = (g.f - main.f).magnitude, c = Core(at_, g, H); if (Say != null) Say(at_ / Mats + "." + at_ % Mats + " " + Hex(g.c) + " on " + Hex(main.c) + " far " + d.ToString("0.00") + " core " + c.ToString("0.00") + " part " + (g.a / pools[at_].all).ToString("0.00")); int s = at_ / Mats; return c > (s == 6 || s == 7 ? .55f : d > .5f ? .26f : d > .36f ? .36f : .45f); } public Action<string> Say;
        // is it a thing of its own, or only creases? What is painted on purpose has some width: how much of it is left when two dots are taken off all round
        float Core(int at_, Group g, List<List<Group>> H)
        {
            var on = new bool[Side * Side]; float all = 0, core = 0; var known = new Dictionary<int, bool>(); for (int i = 0; i < on.Length; i++) { if (cell[i] != at_ + 1) continue; int k = dot[i] >> 3 & 0x1f1f1f; bool b; if (!known.TryGetValue(k, out b)) { var f = Feel(Rgb(k)); float w = 99; Group best = null; foreach (var h in H) foreach (var q in h) { float e = (q.f - f).sqrMagnitude; if (e < w) { w = e; best = q; } } known[k] = b = best == g; } on[i] = b; }
            const int R = 2; for (int y = R; y < Side - R; y++) for (int x = R; x < Side - R; x++) { int i = y * Side + x; if (!on[i]) continue; all++; if ((on[i - R] || cell[i - R] != at_ + 1) && (on[i + R] || cell[i + R] != at_ + 1) && (on[i - R * Side] || cell[i - R * Side] != at_ + 1) && (on[i + R * Side] || cell[i + R * Side] != at_ + 1)) core++; } return all > 0 ? core / all : 0;
        }
        static void Join(List<Group> L, int x, int y) { Group a = L[x], b = L[y]; b.c = (a.c * a.a + b.c * b.a) / (a.a + b.a); b.a += a.a; b.f = Feel(b.c); b.pool.Add(a.pool); L.RemoveAt(x); }
        // light and dark of one hue, and all that is grey as long as it is about as light
        static bool Hue(Group a, Group b) { float x = (float)Math.Sqrt(a.f.x * a.f.x + a.f.y * a.f.y), y = (float)Math.Sqrt(b.f.x * b.f.x + b.f.y * b.f.y); if (x < .05f || y < .05f) return x < .07f && y < .07f && Math.Abs(a.f.z - b.f.z) < .30f; return (a.f.x * b.f.x + a.f.y * b.f.y) / (x * y) > .92f && Math.Abs(x - y) < .42f; }
        static List<List<Group>> Hues(List<Group> L) { var o = new List<List<Group>>(); foreach (var g in L) { List<Group> to = null; foreach (var h in o) if (to == null && Hue(h[0], g)) to = h; if (to == null) o.Add(to = new List<Group>()); to.Add(g); } Func<List<Group>, float> sum = h => { float a = 0; foreach (var g in h) a += g.a; return a; }; o.Sort((a, b) => sum(b).CompareTo(sum(a))); return o; }
        // two colours are two when few dots lie between them: a shadow runs into its light, a hem does not
        static bool Valley(Group a, Group b)
        {
            var d = b.f - a.f; float l = d.sqrMagnitude; if (l < 1e-6f) return false; const int N = 11; var h = new float[N]; foreach (var g in new[] { a, b }) foreach (var q in g.pool.bin) { float u = Vector3.Dot(Feel(Rgb(q.Key)) - a.f, d) / l; int i = (int)Math.Floor(u * (N - 3) + 1.5f); if (i >= 0 && i < N) h[i] += q.Value / g.a; }
            float lo = 9; for (int i = 3; i <= N - 4; i++) lo = Math.Min(lo, (h[i - 1] + h[i] * 2 + h[i + 1]) / 4); float A = Math.Max(h[0], Math.Max(h[1], h[2])), B = Math.Max(h[N - 1], Math.Max(h[N - 2], h[N - 3])); return lo < .34f * Math.Min(A, B);
        }

        class Key { public int spot; public Vector3 c; public float a, l; public int seat, mat; }
        /// the finished line for dyes.txt. most: so many spots and no more
        public string Line(string id, int most = 10)
        {
            var keys = new List<Key>(); var can = new List<int>[Seats * Mats]; for (int i = 0; i < can.Length; i++) can[i] = new List<int>(); var sum = new float[Kinds]; int[] own = { Head, Top, Sleeves, Legs, Skirt, Cape, Boots, Gloves, Belt, Collar };
            Action<int, int, Group, float, float> put = (at_, spot, g, a, l) => { keys.Add(new Key { spot = spot, c = g.c, a = a, l = l, seat = at_ / Mats, mat = at_ % Mats }); can[at_].Add(keys.Count - 1); sum[spot] += a; };
            // cloth: every seat has a colour of its own, light and dark of one hue together; what else is painted on it is trim
            var rest = new Pool(); var left = new List<KeyValuePair<int, Group>>(); for (int s = 0; s < Seats; s++) for (int m = 0; m < Mats; m++)
            {
                int i = s * Mats + m; var p = pools[i]; if (p.all <= whole * .0004f || m == 2 || m == 4 || m == 1 && s != 6 && s != 7 && s != 0 && s != 8) continue; var H = Hues(Split(p, 6, .15f)); var main = H[0]; for (int k = 0; k < Math.Min(2, main.Count); k++) if (k == 0 || main[k].a > main[0].a * .08f) put(i, own[s], main[k], k == 0 ? main[0].a : main[k].a, Light(main[0].c));
                for (int h = 1; h < H.Count; h++) foreach (var g in H[h]) if ((g.f - main[0].f).magnitude > .16f && Worth(i, g, main[0], H)) { rest.Add(g.pool); left.Add(new KeyValuePair<int, Group>(i, g)); }
            }
            // two of these colours are spots. What is left over goes with the one that is more like it, but keeps its own sign, so that a hem never falls into halves
            var trims = Hues(Split(rest, 8, .17f)); var says = new List<KeyValuePair<int, Group>>(); for (int k = 0; k < trims.Count; k++)
            {
                float a = 0; foreach (var g in trims[k]) a += g.a; if (k < 2 ? a < whole * (k == 0 ? .006f : .010f) : a < whole * .002f) { if (k == 0) break; continue; } int spot = k == 0 ? Trim : k == 1 || says.Count == 0 ? Detail : -1; if (spot < 0) { float w = 99; foreach (var q in says) { float e = (q.Value.f - trims[k][0].f).magnitude; if (e < w) { w = e; spot = q.Key; } } } else says.Add(new KeyValuePair<int, Group>(spot, trims[k][0]));
                for (int e = 0; e < Math.Min(2, trims[k].Count); e++) { var g = trims[k][e]; if (e > 0 && g.a < trims[k][0].a * .25f || keys.Count > 27) break; keys.Add(new Key { spot = spot, c = g.c, a = g.a, seat = -1, l = Light(g.c) }); }
            }
            foreach (var q in left) { int best = -1; float w = .46f; for (int k = 0; k < keys.Count; k++) if (keys[k].seat < 0) { float e = (Feel(keys[k].c) - q.Value.f).magnitude; if (e < w) { w = e; best = k; } } if (best < 0) continue; if (!can[q.Key].Contains(best) && can[q.Key].Count < Most) can[q.Key].Add(best); sum[keys[best].spot] += q.Value.a; }
            // leather that is neither boot nor glove nor belt, metal in at most two colours, stones
            { var p = new Pool(); for (int s = 0; s < Seats; s++) if (s != 6 && s != 7 && s != 0 && s != 8) p.Add(pools[s * Mats + 1]); if (p.all > whole * .0004f) { var g = Split(p, 4, .2f); int f = keys.Count; for (int k = 0; k < Math.Min(2, g.Count); k++) if (k == 0 || g[k].a > p.all * .15f) { keys.Add(new Key { spot = Leather, c = g[k].c, a = g[k].a, seat = -1, l = Light(g[k].c) }); sum[Leather] += g[k].a; } for (int s = 0; s < Seats; s++) if (s != 6 && s != 7 && s != 0 && s != 8 && pools[s * Mats + 1].all > 0) for (int k = f; k < keys.Count; k++) can[s * Mats + 1].Add(k); } }
            { var p = new Pool(); for (int s = 0; s < Seats; s++) p.Add(pools[s * Mats + 2]); if (p.all > whole * .0004f) { var g = Split(p, 5, .22f); int f = keys.Count; for (int k = 0; k < Math.Min(2, g.Count); k++) if (k == 0 || g[k].a > p.all * .08f && g[k].a > whole * .004f) { keys.Add(new Key { spot = k == 0 ? Metal : Metal2, c = g[k].c, a = g[k].a, seat = -1, l = Light(g[k].c) }); sum[k == 0 ? Metal : Metal2] += g[k].a; } for (int s = 0; s < Seats; s++) if (pools[s * Mats + 2].all > 0) for (int k = f; k < keys.Count; k++) can[s * Mats + 2].Add(k); } }
            { var p = new Pool(); for (int s = 0; s < Seats; s++) p.Add(pools[s * Mats + 4]); if (p.all > whole * .0004f) { var g = Split(p, 3, .3f); int k = keys.Count; keys.Add(new Key { spot = Stone, c = g[0].c, a = g[0].a, seat = -1, l = Light(g[0].c) }); sum[Stone] += p.all; for (int s = 0; s < Seats; s++) if (pools[s * Mats + 4].all > 0) can[s * Mats + 4].Add(k); } }
            // a few dots of something that nothing above cared for: they go with what is like them
            for (int i = 0; i < can.Length; i++) if (pools[i].all > 0 && can[i].Count == 0) { var g = Split(pools[i], 1, .2f)[0]; int best = -1; float w = 9; bool hard = i % Mats == 2 || i % Mats == 4; for (int k = 0; k < keys.Count; k++) if (keys[k].spot >= Metal && keys[k].spot <= Stone == hard) { float q = (Feel(keys[k].c) - g.f).magnitude + (keys[k].seat == i / Mats ? 0 : .3f); if (q < w) { w = q; best = k; } } if (best >= 0) can[i].Add(best); }
            // too small to be worth a click, or too many: it joins what it belongs to
            int[] to = { -1, Top, Top, Legs, Skirt, Top, Leather, -1, Trim, Belt, Leather, Boots, Metal2, Metal, Metal2, Top }; Action<int, int> join = (x, y) => { foreach (var k in keys) if (k.spot == x) k.spot = y; sum[y] += sum[x]; sum[x] = 0; };
            Func<int, int> goal = x => { int y = to[x]; for (int r = 0; r < 4 && y >= 0 && sum[y] <= 0; r++) y = to[y]; if (y < 0 || sum[y] <= 0 || y == x) { y = -1; float b = 0; for (int k = 0; k < Kinds; k++) if (k != x && sum[k] > b && (k == Metal || k == Metal2 || k == Stone) == (x == Metal || x == Metal2 || x == Stone)) { b = sum[k]; y = k; } } return y; };
            for (int x = 0; x < Kinds; x++) if (sum[x] > 0 && sum[x] < whole * (x == Stone ? .0008f : x == Head ? .0012f : x >= Metal ? .004f : .010f)) { int y = goal(x); if (y >= 0) join(x, y); }
            while (true) { int n = 0, x = -1; float w = 9e9f; for (int k = 0; k < Kinds; k++) if (sum[k] > 0) { n++; float v = sum[k] * (k == Stone ? 9 : k == Head ? 14 : k == Metal || k == Trim ? 5 : k == Metal2 || k == Cape || k == Boots ? 2.5f : k == Detail ? .8f : 1); if (k != Top && v < w && goal(k) >= 0) { w = v; x = k; } } if (n <= most || x < 0) break; join(x, goal(x)); }
            // the line
            Key lead = null; foreach (var q in keys) if (q.spot <= Belt && (lead == null || q.a > lead.a)) lead = q; var main_ = lead == null ? new Group { f = new Vector3(9, 9, 9) } : new Group { c = lead.c, f = Feel(lead.c) };
            var c = CultureInfo.InvariantCulture; var b_ = new StringBuilder(id); b_.Append('|'); var no = new int[Kinds]; int count = 0; for (int k = 0; k < Kinds; k++) { no[k] = -1; if (sum[k] <= 0) continue; no[k] = count++; Key big = null; foreach (var q in keys) if (q.spot == k && (big == null || q.a > big.a)) big = q; if (count > 1) b_.Append(' '); b_.Append(k).Append(k <= Belt && Hue(new Group { c = big.c, f = Feel(big.c) }, main_) ? "*:" : ":").Append(Hex(big.c)); }
            b_.Append('|'); for (int i = 0; i < keys.Count; i++) { if (i > 0) b_.Append(' '); b_.Append(no[keys[i].spot]).Append(':').Append(Hex(keys[i].c)).Append(':').Append(((int)(keys[i].l * 100 + .5f)).ToString(c)); } b_.Append('|'); bool more = false; for (int i = 0; i < can.Length; i++) if (can[i].Count > 0) { if (more) b_.Append(' '); more = true; b_.Append(i / Mats * 8 + i % Mats).Append(':'); for (int k = 0; k < Math.Min(Most, can[i].Count); k++) b_.Append(k > 0 ? "," : "").Append(can[i][k]); } return b_.ToString();
        }
        static string Hex(Vector3 c) { Func<float, int> q = v => Math.Min(255, Math.Max(0, (int)(v * 255 + .5f))); return (q(c.x) << 16 | q(c.y) << 8 | q(c.z)).ToString("x6"); }
        // from which files a line was made: their sizes and the name of the paint stand at its end
        public const string Title = "# The spots of the outfits that can be dyed. Made by Editor/SpireDyeSpots.cs, read by Dyes.cs. outfit_body | spot:colour (* main cloth) | keys, spot:colour:light | seat and material:keys | made from"; 
        public static string Sign(long pack, string paint, long pic) { return "|" + pack.ToString(CultureInfo.InvariantCulture) + " " + paint + " " + pic.ToString(CultureInfo.InvariantCulture); }
        public static bool Same(string line, long pack, Func<string, long> pic) { var q = line.Split('|'); if (q.Length != 5) return false; var s = q[4].Split(' '); return s.Length == 3 && s[0] == pack.ToString(CultureInfo.InvariantCulture) && s[2] == pic(s[1]).ToString(CultureInfo.InvariantCulture); }
    }
}
