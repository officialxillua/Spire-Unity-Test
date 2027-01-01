// Mount races, what one sees: the posts of the gates with their pennants, and the board by Longstride Mounts (Kit, 31 December). Of the same wood and cloth as the flags of the towns (Flags.cs, SpireFlag.shader),
// so they move with the wind. Where a track begins lies a turning ring of yellow light with a chequered flag over it (RaceRing.cs; Owen, 1 January), and only who sits on a horse sees it; on a ride only the next gate and, paler and smaller, the one after it.
// The meshes are made once; a post is only moved and shown. Nothing here is solid: one rides through a post, as through the other riders.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class RaceSeen
    {
        const int Next = 0, After = 1, Start = 2, Finish = 3; const float See = 150; static readonly Mesh[] shape = new Mesh[4]; class Post { public GameObject g; public MeshFilter f; } static readonly List<Post> posts = new List<Post>(); static int used; static long sign = -1; static Transform root; static GameObject board; static Vector3 boardAt; static bool boardHas, rode; static float look;
        static Color K(string s) { return Looks.Hex(s); }

        // ---- one post: a pole with a pennant, in the corners the flag shader reads (COLOR.a: 0 stands, .5 flies from the pole) ----
        static Mesh Shape(int kind)
        {
            if (shape[kind]) return shape[kind]; var p = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            Color wood = K(kind == After ? "#a08f7c" : "#7a5138"), gold = K(kind == After ? "#cfc4a4" : "#e8bd58"), a = K(kind == Next ? "#c9402f" : kind == After ? "#d9d2c2" : kind == Start ? "#2f7fb8" : "#f4f0e6"), b = K(kind == Next ? "#f3c04a" : kind == After ? "#c6bda9" : kind == Start ? "#f3efe2" : "#33304a"); float high = kind == After ? 2.5f : 3.5f, wide = kind == After ? .9f : 1.7f, tall = kind == After ? .45f : .85f, r = kind == After ? .045f : .07f; wood.a = gold.a = 0;
            Action<float, float, float, float, Color> ring = (y0, y1, r0, r1, k) => { int o = p.Count; for (int i = 0; i <= 8; i++) { float g = i * Mathf.PI / 4; var m = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)); p.Add(m * r0 + Vector3.up * y0); p.Add(m * r1 + Vector3.up * y1); n.Add(m); n.Add(m); u.Add(Vector2.zero); u.Add(Vector2.zero); c.Add(k); c.Add(k); if (i > 0) { int q = o + i * 2; t.AddRange(new[] { q - 2, q - 1, q, q, q - 1, q + 1 }); } } };
            ring(-.6f, high, r, r * .7f, wood); ring(-.2f, .4f, r * 1.7f, r * 1.4f, K(kind == After ? "#8c7d6b" : "#4d3529") * new Color(1, 1, 1, 0)); ring(high, high + .09f, r * 1.5f, r * 1.9f, gold); ring(high + .09f, high + .24f, r * 1.9f, .004f, gold);
            // the pennant: a long triangle, striped; the finish is chequered
            const int X = 16, Y = 6; int s0 = p.Count; for (int j = 0; j <= Y; j++) for (int i = 0; i <= X; i++) { float s = i / (float)X, v = j / (float)Y, mid = tall * .5f; p.Add(new Vector3(0, high - .1f - Mathf.Lerp(tall * v, mid, s * .92f), 0)); n.Add(Vector3.forward); u.Add(new Vector2(s * wide + .04f, kind * 1.7f)); var k = kind == Finish ? (i / 3 + j / 2) % 2 == 0 ? a : b : Mathf.Abs(v - .5f) < .2f || s < .08f ? b : a; k.a = .5f; c.Add(k); if (i > 0 && j > 0) { int q = s0 + j * (X + 1) + i; t.AddRange(new[] { q - X - 2, q - 1, q - X - 1, q - X - 1, q - 1, q }); } }
            var M = new Mesh { name = "Race post " + kind }; M.SetVertices(p); M.SetNormals(n); M.SetUVs(0, u); M.SetColors(c); M.SetTriangles(t, 0); M.RecalculateBounds(); var B = M.bounds; B.Expand(4); M.bounds = B; return shape[kind] = M;
        }
        static Transform Root { get { if (!root) { var g = new GameObject("Race tracks"); UnityEngine.Object.DontDestroyOnLoad(g); root = g.transform; } return root; } }
        static void Gate(RaceGate g, int kind)
        {
            for (int side = -1; side < 2; side += 2)
            {
                if (used == posts.Count) { var o = new GameObject("Race post"); o.transform.SetParent(Root, false); var f = o.AddComponent<MeshFilter>(); o.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get("SpireFlag"); posts.Add(new Post { g = o, f = f }); } var q = posts[used++]; float x, z; g.Post(side, out x, out z); var p = new Vector3(x, 0, z); Game.I.Keep(ref p); q.f.sharedMesh = Shape(kind); q.g.transform.position = new Vector3(x, p.y, z); q.g.SetActive(true);
            }
        }
        public static void Hide() { if (sign == -1 && used == 0) return; sign = -1; used = 0; RaceRing.Begin(); RaceRing.End(); foreach (var q in posts) if (q.g) q.g.SetActive(false); if (board) board.SetActive(false); }
        public static void Reset() { RaceRing.Reset(); posts.Clear(); used = 0; sign = -1; root = null; board = null; boardHas = false; look = 0; Array.Clear(shape, 0, 4); }

        /// once a picture: what stands now. Only looked through when something has changed
        public static void Show(bool outdoors, Race.Is st, RaceTrack T, RaceClock clock, RaceTrack draft, List<RaceGate> lay, Vector3 me, bool horse)
        {
            if (!outdoors) { Hide(); return; } RaceRing.Move(); look -= Time.unscaledDeltaTime; bool rides = (st == Race.Is.Wait || st == Race.Is.Rides) && T != null; long s; if (rides) s = 1000000 + (clock != null ? clock.Passed : -1); else if (st == Race.Is.Lays) s = 2000000 + lay.Count; else { if (look > 0 && horse == rode) return; look = .5f; rode = horse; s = horse ? 3000000 : 3000001; if (horse) foreach (var t in Race.Store.Tracks) if (Race.ToStart(t) < See) s = s * 31 + (uint)t.Id.GetHashCode(); if (draft != null) s = s * 31 + draft.G.Length; }
            if (!boardHas) Board(); if (board) { var d = boardAt - me; d.y = 0; bool on = d.sqrMagnitude < 90 * 90; if (board.activeSelf != on) board.SetActive(on); } if (s == sign) return; sign = s; used = 0; RaceRing.Begin();
            if (rides) { int a = clock != null ? clock.Next : T.Gate(1), b = clock != null ? clock.After : 2 <= T.Steps ? T.Gate(2) : -1, left = T.Steps - (clock != null ? clock.Passed : 0); if (clock == null) Gate(T.G[0], Start); Gate(T.G[a], left == 1 ? Finish : Next); if (b >= 0) Gate(T.G[b], After); }
            else if (st == Race.Is.Lays) for (int i = 0; i < lay.Count; i++) Gate(lay[i], i == 0 ? Start : i == lay.Count - 1 ? Next : After);
            else if (horse) { int n = 0; foreach (var t in Race.Store.Tracks) if (n < 8 && Race.ToStart(t) < See) { n++; RaceRing.Put(Root, t.G[0]); } if (draft != null) for (int i = 0; i < draft.G.Length; i++) if (i == 0) RaceRing.Put(Root, draft.G[0]); else Gate(draft.G[i], i == draft.G.Length - 1 && !draft.Round ? Finish : After); }
            RaceRing.End(); for (int i = used; i < posts.Count; i++) if (posts[i].g) posts[i].g.SetActive(false);
        }

        // ---- the board: two posts, planks, a little roof, sheets of paper. It stands at the wall of the stable, left of the door as one looks at it from the street ----
        static void Box(Kit k, Vector3 a, Vector3 b, Color c, Color top) { Func<float, Vector3[]> r = y => new[] { new Vector3(a.x, y, a.z), new Vector3(b.x, y, a.z), new Vector3(b.x, y, b.z), new Vector3(a.x, y, b.z) }; k.Loft(new List<Vector3[]> { r(a.y), r(b.y) }, (i, j) => i == 0 ? c : top, 0, false); }
        static void Board()
        {
            var door = Inside.DoorOf("Longstride Mounts"); if (door == null) return; boardHas = true; var o = Inside.WayOut("Longstride Mounts"); var s = new Vector3(o.z, 0, -o.x); boardAt = door.Value - o * .75f - s * 4.75f; boardAt.y = 0; /* DoorOf is two metres before the door */
            var k = new Kit(77); Color wood = K("#7a5138"), dark = K("#4d3529"), light = K("#9a6b48"), paper = K("#efe3c6"), old = K("#dccba4"), ink = K("#5a4a3c"), red = K("#b8452f"), gold = K("#e8bd58");
            for (int i = -1; i < 2; i += 2) Box(k, new Vector3(i * .92f - .06f, 0, -.06f), new Vector3(i * .92f + .06f, 2.15f, .06f), dark, wood); for (int i = 0; i < 5; i++) Box(k, new Vector3(-.86f, .82f + i * .225f, -.03f), new Vector3(.86f, .82f + i * .225f + .215f, .03f), i % 2 == 0 ? wood : light, i % 2 == 0 ? light : wood);
            // the roof, two slopes
            var A = new Vector3(-1.1f, 2.1f, -.26f); var B = new Vector3(1.1f, 2.1f, -.26f); var C = new Vector3(1.1f, 2.34f, 0); var D = new Vector3(-1.1f, 2.34f, 0); var E = new Vector3(-1.1f, 2.1f, .26f); var F = new Vector3(1.1f, 2.1f, .26f); k.Tri(A, D, C, red, dark, dark); k.Tri(A, C, B, red, dark, red); k.Tri(F, C, D, red, dark, dark); k.Tri(F, D, E, red, dark, red); k.Tri(A, B, F, dark, dark, dark); k.Tri(A, F, E, dark, dark, dark); k.Tri(A, E, D, wood, wood, wood); k.Tri(B, C, F, wood, wood, wood);
            // sheets with lines on them, each pinned with gold; z + is to the street
            var R = new System.Random(5); for (int i = 0; i < 3; i++) { float x = -.56f + i * .56f, y = 1.05f + .05f * i % .08f, w = .21f, h = .62f; Box(k, new Vector3(x - w, y, .032f), new Vector3(x + w, y + h, .042f), i == 1 ? paper : old, i == 1 ? paper : old); Box(k, new Vector3(x - w * .7f, y + h - .12f, .043f), new Vector3(x + w * .7f, y + h - .07f, .047f), red, red); for (int j = 0; j < 6; j++) { float e = w * (.2f + .5f * (float)R.NextDouble()); Box(k, new Vector3(x - w * .75f, y + .06f + j * .068f, .043f), new Vector3(x + e, y + .075f + j * .068f, .046f), ink, ink); } Box(k, new Vector3(x - .018f, y + h - .035f, .043f), new Vector3(x + .018f, y + h + .001f, .06f), gold, gold); }
            board = k.Done("Race board", Root); board.transform.position = boardAt; board.transform.rotation = Quaternion.LookRotation(o);
        }
        public static bool ByBoard(Vector3 p) { if (!boardHas || !board) return false; p -= boardAt; p.y = 0; return p.sqrMagnitude < 2.6f * 2.6f; }
    }
}
