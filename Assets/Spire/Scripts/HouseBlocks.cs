// Blocks for walking that the island had not. By Hugo, for Owen (30 December): "I can walk through this house".
// The thirteen buildings of Fernshade had no block at all, nor had the front of the great tower, some buttresses, the walls of two sheds and one hollow trunk. SpireIsle/shells.txt says where they are (ready/hugo/5/make.py, from the models, which stay as they are).
// They join the walls of the plan, so that the camera and the horse know them too. A house is made of several boxes that overlap: Out leads round all of them together, so that nobody is handed from one box to the next, and whoever stands inside comes out.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class HouseBlocks
    {
        struct Box { public float x, z, s, c, w, d; } static readonly List<Box> boxes = new List<Box>(); static readonly List<Vector2> outside = new List<Vector2>(); const float Wide = .32f;
        /// called by Isle.Make when the plan has been read
        public static void Add(ref float[] solid, ref float[] walls)
        {
            boxes.Clear(); outside.Clear(); var t = Resources.Load<TextAsset>("SpireIsle/shells"); if (!t) { Debug.LogWarning("Spire: SpireIsle/shells is missing, some houses can be walked through"); return; }
            var S = new List<float>(solid); var W = new List<float>(walls); foreach (var l in t.text.Split('\n'))
            {
                var q = l.Trim().Split('|'); if (q.Length < 3 || q[0].Length != 1) continue; Func<int, float> f = k => float.Parse(q[k], System.Globalization.CultureInfo.InvariantCulture); char kind = q[0][0];
                if (kind == 'e') outside.Add(new Vector2(f(1), f(2))); else if (kind == 'r' && q.Length > 4) for (int k = 1; k < 5; k++) S.Add(f(k));
                else if ((kind == 'b' || kind == 'n') && q.Length > 6) { boxes.Add(new Box { x = f(1), z = f(2), s = Mathf.Sin(f(3)), c = Mathf.Cos(f(3)), w = f(4) + Wide, d = f(5) + Wide }); if (kind == 'b') for (int k = 1; k < 7; k++) W.Add(f(k)); }
            }
            solid = S.ToArray(); walls = W.ToArray();
        }
        static bool In(Box b, float x, float z, float m) { x -= b.x; z -= b.z; return Mathf.Abs(x * b.c - z * b.s) < b.w - m && Mathf.Abs(x * b.s + z * b.c) < b.d - m; }
        /// out of all the boxes together, by the shortest way that ends in none of them
        public static void Out(ref Vector3 p)
        {
            float best = 1e9f, bx = 0, bz = 0; bool any = false; for (int i = 0; i < boxes.Count; i++)
            {
                var b = boxes[i]; if (!In(b, p.x, p.z, .001f)) continue; any = true; float X = p.x - b.x, Z = p.z - b.z, u = X * b.c - Z * b.s, v = X * b.s + Z * b.c;
                for (int k = 0; k < 4; k++)
                {
                    float U = k == 0 ? -b.w : k == 1 ? b.w : u, V = k == 2 ? -b.d : k == 3 ? b.d : v, x = b.x + U * b.c + V * b.s, z = b.z - U * b.s + V * b.c, m = (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z); if (m >= best) continue;
                    bool free = true; for (int j = 0; j < boxes.Count && free; j++) if (In(boxes[j], x, z, .002f)) free = false; if (free) { best = m; bx = x; bz = z; }
                }
            }
            if (!any) return; if (best < 1e8f) { p.x = bx; p.z = bz; return; }
            foreach (var e in outside) { float m = (e.x - p.x) * (e.x - p.x) + (e.y - p.z) * (e.y - p.z); if (m < best) { best = m; bx = e.x; bz = e.y; } } if (best < 1e9f) { p.x = bx; p.z = bz; }
        }
    }
}
