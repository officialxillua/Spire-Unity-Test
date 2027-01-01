// The doors of the villages and of the houses in the open land. By Hugo, for Owen (30 December): "The doors in the village need to be fixed and bug checked everywhere".
// At half of these houses the stones and boards of the wall grew through the painted door, at all of them its foot lay behind the plinth, and the Mossy Lantern had no door at all.
// So every door has a front of its own now, just before the wall and inside the old frame (SpireRooms/fronts.bytes), and the leaf that moves (SpireRooms/leaves.bytes) is made of the very same boards.
// Both come from ready/hugo/3/land.py, which only reads the models of the island. Run it again when a house outside the city changes.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static class LandDoors
    {
        // ---- the frame inside the room ----
        // Its posts stood 12 cm into the way on either side and its lintel 35 cm too low: the leaf cut through both, and was squeezed to four fifths of its width to hide it.
        // They are moved out and up when the room is read. rows: 28 bytes to a corner, place first, colour from 16 on (Inside.Unpack). door: where the door lies in the plan, how wide and how high.
        // A room that was built with room enough has no such corners, and nothing happens
        public static void Wide(byte[] v, int n, float[] door)
        {
            if (v == null || door == null || door.Length < 4) return; bool big = door[2] > 1.5f, round = big || door[3] > 2.14f; float lintel = big ? 2.375f : 2.195f, near = big ? .93f : .625f;
            // the round row of stones: inner and outer half width and height, how high it begins, how high the posts go
            float ax = big ? .72f : .45f, ay = big ? .53f : .41f, ox = big ? .923f : .573f, oy = big ? .70f : .645f, cy = big ? 1.47f : 1.36f, py = big ? 1.501f : 1.395f, wide = big ? 1.13f : .72f, step = big ? .225f : .15f;
            for (int i = 0; i < n; i++)
            {
                int o = i * 28; float y = BitConverter.ToSingle(v, o + 4); if (y < -.05f || y > 2.4f) continue; float z = -(BitConverter.ToSingle(v, o + 8) - door[1] + .2f); if (z > .01f || z < -.45f) continue; float x = BitConverter.ToSingle(v, o) + door[0], a = Mathf.Abs(x); if (a > 1.01f) continue;
                bool post = v[o + 16] == 123 && v[o + 17] == 84 && v[o + 18] == 58 && z < -.235f && z > -.445f && a < near && y < 2.2f; if (!post) { if (a < (big ? 1.01f : .69f) && y > lintel - .12f && y < lintel) Set(v, o + 4, lintel); continue; }
                float X, Y; if (round)
                {
                    if (y < py && a > ax - .01f) { X = a + step; Y = y * lintel / py; }
                    else { float up = Mathf.Max(y - cy, 0), f = Mathf.Atan2(up, a), c = Mathf.Cos(f), s = Mathf.Sin(f), ri = 1 / Mathf.Sqrt(c * c / (ax * ax) + s * s / (ay * ay)), ro = 1 / Mathf.Sqrt(c * c / (ox * ox) + s * s / (oy * oy)); X = wide * (1 - Mathf.Atan2(s / ay, c / ax) / (Mathf.PI / 2)); Y = lintel + .15f * Mathf.Clamp01((Mathf.Sqrt(a * a + up * up) - ri) / (ro - ri)); }
                }
                else { X = a + .15f * Mathf.Min(1, a / .45f); Y = y < 1.849f ? y * lintel / 1.849f : y + lintel - 1.849f; }
                Set(v, o, (x < 0 ? -X : X) - door[0]); Set(v, o + 4, Y);
            }
        }
        static void Set(byte[] v, int o, float f) { int q = BitConverter.SingleToInt32Bits(f); v[o] = (byte)q; v[o + 1] = (byte)(q >> 8); v[o + 2] = (byte)(q >> 16); v[o + 3] = (byte)(q >> 24); }

        // ---- doors that do not open (yet) ----
        // Owen, 30 December: "Can you work on all doors of every building in floor 1". SpireRooms/knocks.txt (ready/hugo/4/kn.py) says where one stands before each: x, z, how near, and what it is:
        // h a house, s a shop, q a house where nobody lives, m the windmill, k the smoke house, p the palace. One knocks, and now and then somebody answers
        struct Post { public Vector2 at; public float r; public char k; } static List<Post> posts; static float knocked = -9; static int last = -1, turn;
        static readonly string[] None = { "Nobody is at home", "Nobody answers", "All quiet in there" }, DayHouse = { "\"Not today, thank you!\"", "\"One moment!\" ... Nobody comes", "\"Wrong door, dear!\"", "\"I am in the bath!\"", "\"The bread is in the oven, come back later!\"" },
            NightHouse = { "\"Do you know what time it is?\"", "\"Mmh ... tomorrow ...\"", "You hear somebody snoring", "\"Go to bed!\"" }, DayShop = { "\"We open soon!\"", "\"Counting stock, please come back!\"", "The sign says: back in a moment" }, NightShop = { "Closed for the night", "Closed. A light burns in the back" },
            Mill = { "The millstones are too loud, nobody hears you", "\"Mind the flour!\"" }, Smoke = { "Only fish in there. It smells of smoke", "No answer. The fish are shy" }, Court = { "The guard inside: \"The palace receives nobody today\"", "\"By invitation only!\"" };
        static void Posts()
        {
            posts = new List<Post>(); var t = Resources.Load<TextAsset>("SpireRooms/knocks"); if (!t) return; foreach (var l in t.text.Split('\n')) { var q = l.Trim().Split('|'); if (q.Length < 4 || q[3].Length != 1) continue; Func<int, float> f = k => float.Parse(q[k], System.Globalization.CultureInfo.InvariantCulture); posts.Add(new Post { at = new Vector2(f(0), f(1)), r = f(2), k = q[3][0] }); }
        }
        static string Answer(char k)
        {
            bool night = Weather.Night > .5f; turn++; var L = k == 'q' ? null : k == 'm' ? Mill : k == 'k' ? Smoke : k == 'p' ? Court : k == 's' ? night ? NightShop : DayShop : night ? NightHouse : DayHouse; if (L == null || (k == 'h' || k == 's' && !night) && UnityEngine.Random.value < .45f) L = None; return L[turn % L.Length];
        }
        /// offers to knock where nothing else is offered. Whoever stands there and trades or talks comes after this and wins
        public static void Knock(Vector3 p)
        {
            if (Wild.Here != null) return; if (posts == null) Posts(); int b = -1; float bd = 1e9f; for (int i = 0; i < posts.Count; i++) { float x = posts[i].at.x - p.x, z = posts[i].at.y - p.z, d = x * x + z * z; if (d < posts[i].r * posts[i].r && d < bd) { bd = d; b = i; } } if (b < 0) return;
            var q = posts[b]; Wild.Here = new Spot { p = p, r = 3, quiet = true, say = "Knock", go = () => { if (Time.time >= knocked && Time.time < knocked + 2.5f) return; knocked = Time.time; last = b; var at = new Vector3(q.at.x, p.y + 1, q.at.y); Sfx.Play("door_c", .3f, 1.5f, at); Fight.Later(.9f, () => { if (last == b && Game.Now == Mode.City) Menus.Say(Answer(q.k)); }); } };
        }

        // ---- the Mossy Lantern ----
        // Its two leaves stood open against the wall for ever, with an open hole between them. They hang in the doorway now, so the painted ones go: whatever is red or iron in the two boxes beside the door.
        // The model as it lies in its file: the middle of the door, and the way along the front
        static readonly Vector3 lantern = new Vector3(5.116f, .16f, -1.6041f), along = new Vector3(-.89527f, 0, -.44553f), before = new Vector3(.44553f, 0, -.89527f);
        /// how many of the corners stay (the first ones); called for every model of the island while it is read
        public static int Cut(string name, byte[] p, int at, int n, Vector4 foot, uint[] wide, ushort[] small)
        {
            if (name != "part147") return n; int k = 0; for (int i = 0; i + 2 < n; i += 3)
            {
                int a = wide != null ? (int)wide[i] : small[i], b = wide != null ? (int)wide[i + 1] : small[i + 1], c = wide != null ? (int)wide[i + 2] : small[i + 2]; int s = Leaf(p, at + a * 16, foot); if (s != 0 && s == Leaf(p, at + b * 16, foot) && s == Leaf(p, at + c * 16, foot)) continue;
                if (wide != null) { wide[k] = (uint)a; wide[k + 1] = (uint)b; wide[k + 2] = (uint)c; } else { small[k] = (ushort)a; small[k + 1] = (ushort)b; small[k + 2] = (ushort)c; } k += 3;
            }
            return k;
        }
        static int Leaf(byte[] p, int e, Vector4 foot)
        {
            int r = p[e + 12], g = p[e + 13], b = p[e + 14]; if (!(r > g * 1.6f || Mathf.Abs(r - 60) < 8 && Mathf.Abs(g - 69) < 8 && Mathf.Abs(b - 67) < 8)) return 0;
            var q = new Vector3((p[e] | p[e + 1] << 8) / 65535f * foot.w + foot.x, (p[e + 2] | p[e + 3] << 8) / 65535f * foot.w + foot.y, (p[e + 4] | p[e + 5] << 8) / 65535f * foot.w + foot.z) - lantern; float x = Vector3.Dot(q, along), z = Vector3.Dot(q, before), w = Mathf.Abs(x);
            return w > 1.20f && w < 2.21f && q.y > -.12f && q.y < 2.40f && z > -.17f && z < .28f ? x < 0 ? -1 : 1 : 0;
        }
    }

    public partial class Isle
    {
        static readonly VertexAttributeDescriptor[] FrontRow = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
        /// a front for every door outside the city, drawn like the houses themselves. fronts.bytes: how many, then for each its number, place and way out, corners (20 bytes each) and triangles
        void Fronts()
        {
            var t = Resources.Load<TextAsset>("SpireRooms/fronts"); if (!t) { Debug.LogWarning("Spire: SpireRooms/fronts is missing, the village doors stay painted"); return; } var z = t.bytes; Resources.UnloadAsset(t);
            try
            {
                byte[] b; using (var o = new MemoryStream()) { using (var g = new GZipStream(new MemoryStream(z), CompressionMode.Decompress)) g.CopyTo(o); b = o.ToArray(); }
                var up = new GameObject("Doors of the villages").transform; up.SetParent(transform, false); int at = 4, n = BitConverter.ToInt32(b, 0); for (int i = 0; i < n; i++)
                {
                    int e = at; Func<int, float> f = k => BitConverter.ToSingle(b, e + k * 4); int nv = BitConverter.ToInt32(b, at + 28), ni = BitConverter.ToInt32(b, at + 32), id = BitConverter.ToInt32(b, at); var p = new Vector3(f(1), f(2), f(3)); var way = new Vector3(f(4), 0, f(6)); at += 36;
                    var m = new Mesh { name = "Door " + id }; m.SetVertexBufferParams(nv, FrontRow); m.SetVertexBufferData(b, at, 0, nv * 20, 0, MeshUpdateFlags.DontRecalculateBounds); at += nv * 20; var I = new ushort[ni]; Buffer.BlockCopy(b, at, I, 0, ni * 2); at += (ni * 2 + 3) & ~3; m.SetIndices(I, MeshTopology.Triangles, 0, true); m.RecalculateBounds(); made.Add(m);
                    var piv = new GameObject("Door " + id).transform; piv.SetParent(up, false); piv.localPosition = p; piv.localRotation = Quaternion.LookRotation(way); Put(new Thing { m = new[] { m } }, "front", piv, Vector4.zero, props);
                }
            }
            catch (Exception e) { Debug.LogError("Spire: the doors of the villages could not be read (" + e.Message + ")"); }
        }
    }
}
