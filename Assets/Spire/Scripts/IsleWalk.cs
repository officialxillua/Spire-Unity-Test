// Where one can walk on Floor One: the slopes of the land, the bridges, houses, trunks and rocks, the shore, and the way out of the city through the great gate.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public partial class Isle
    {
        readonly Dictionary<long, List<int>> near = new Dictionary<long, List<int>>(); const float Net = 12;
        void Walls()
        {
            near.Clear();
            for (int i = 0; i * 4 < plan.solid.Length; i++) Note(plan.solid[i * 4], plan.solid[i * 4 + 1], plan.solid[i * 4 + 2], i); for (int i = 0; i * 6 < plan.walls.Length; i++) Note(plan.walls[i * 6], plan.walls[i * 6 + 1], new Vector2(plan.walls[i * 6 + 3], plan.walls[i * 6 + 4]).magnitude, -i - 1);
        }
        void Note(float x, float z, float r, int id) { r += .6f; for (int j = Mathf.FloorToInt((z - r) / Net); j <= Mathf.FloorToInt((z + r) / Net); j++) for (int i = Mathf.FloorToInt((x - r) / Net); i <= Mathf.FloorToInt((x + r) / Net); i++) { List<int> l; if (!near.TryGetValue(Key(i, j), out l)) near[Key(i, j)] = l = new List<int>(); l.Add(id); } }
        // past the great gate
        public static bool Outside(Vector3 p) { if (Palace.In(p.x, p.z)) return p.y > Palace.Floor(p.x, p.z) + .9f; /* who stands in the court of the palace is in the city; the eye above him looks round by the rules of the palace (Free) */ if (p.z > 140 && p.z < 164.5f && Mathf.Abs(p.x) < 9) return false; /* the steps of the palace belong to the city */ return p.z < -57 || Mathf.Sqrt(p.x * p.x + p.z * p.z) > 64 && Mathf.Sqrt(p.x * p.x + (p.z - 92) * (p.z - 92)) > 64; }
        // the ten slabs of the causeway before the great gate, measured on the model: how high each one lies at its near and at its far end. The land under them lies lower
        const float DeckEnd = -100.1f; static readonly float[] slabs = { 0.007f, 0.054f, -0.018f, 0.079f, -0.063f, 0.082f, -0.108f, 0.084f, -0.134f, 0.107f, -0.118f, 0.121f, -0.094f, 0.098f, -0.085f, 0.058f, -0.074f, 0.022f, -0.036f, 0.011f };
        static bool OnDeck(float x, float z) { return z < -61.5f && z > DeckEnd && Mathf.Abs(x) < 4.3f; }
        static float Deck(float z) { float t = Mathf.Clamp((-z - 69.49f) / 3.052f, 0, 9.999f); int i = (int)t; float u = t - i, y = Mathf.Lerp(slabs[i * 2], slabs[i * 2 + 1], u); return i > 0 && u < .08f ? Mathf.Lerp(slabs[i * 2 - 1], y, u / .08f) : y; }
        // how high one stands: the land, or the deck of a bridge
        public float Floor(float x, float z)
        {
            if (Palace.In(x, z)) return Palace.Floor(x, z); float h = Ground(x, z); if (OnDeck(x, z)) h = Mathf.Max(h, Deck(z)); var B = plan.bridges; for (int i = 0; i + 4 < B.Length; i += 5) { float X = x - B[i], Z = z - B[i + 1]; if (Mathf.Abs(X) + Mathf.Abs(Z) > 24) continue; float s = Mathf.Sin(B[i + 2]), c = Mathf.Cos(B[i + 2]), u = X * c - Z * s, v = X * s + Z * c, L = B[i + 3]; if (Mathf.Abs(u) > 1.9f || Mathf.Abs(v) > L) continue; float t = Mathf.Abs(v) / L; h = Mathf.Max(h, Mathf.Lerp(B[i + 4] + .35f * (1 - t * t), h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, 1, t)))); }
            // the planks of Pikeholt; who swims is under them
            if (z < -1256 && x > 215 && x < 305 && h < -.58f && !(Afloat.In && Afloat.May(new Vector3(x, 0, z))) && Afloat.OnPlanks(x, z)) h = -.58f;
            // the wide steps before the door of the great tower
            if (z < -692 && z > -712.5f && Mathf.Abs(x) < 19.7f) h = Mathf.Max(h, Mathf.Clamp01((-692 - z) / 10.6f) * 3.2f); return Camps.Floor(x, z, Mathf.Max(h, GreatTower.Floor(x, z)));
        }
        // false: the city's own rules hold
        public bool Keep(ref Vector3 p)
        {
            if (Palace.Keep(ref p)) return true; if (!Outside(p)) return false;
            // who comes along the outside of the railing is led round the foot of the gate towers onto the causeway
            if (p.z > -77 && p.z < -70.5f && Mathf.Abs(p.x) < 8) { float w = Mathf.Lerp(3.9f, 8, (-70.5f - p.z) / 6.5f); p.x = Mathf.Clamp(p.x, -w, w); p.y = OnDeck(p.x, p.z) ? Floor(p.x, p.z) : Mathf.Max(0, Ground(p.x, p.z)); return true; }
            // the causeway, from under the gate to the first grass (only on that side: behind the castle this was a wall nobody could see)
            if (p.z < 0 && p.z > DeckEnd && Mathf.Abs(p.x) < (p.z > -62 ? 8 : p.z > -70.5f ? 6 : 5)) { float w = p.z > -70.5f && p.z < -61.5f ? 4.5f : p.z < -70 ? 4 : 6.4f; p.x = Mathf.Clamp(p.x, -w, w); p.y = OnDeck(p.x, p.z) ? Floor(p.x, p.z) : Mathf.Max(0, Ground(p.x, p.z)); return true; }
            if (p.z < 0 && p.z > DeckEnd && Mathf.Abs(p.x) < 5.8f) p.x = Mathf.Sign(p.x) * 5.8f;
            for (int k = 0; k < 2; k++) { float cz = k * 92, dx = p.x, dz = p.z - cz, r = Mathf.Sqrt(dx * dx + dz * dz); if (r < 65 && r > .1f) { p.x = dx / r * 65; p.z = cz + dz / r * 65; } }
            for (int k = 0; k < 2; k++)
            {
                HouseBlocks.Out(ref p); List<int> l; if (near.TryGetValue(Key(Mathf.FloorToInt(p.x / Net), Mathf.FloorToInt(p.z / Net)), out l)) foreach (int id in l)
                {
                    if (id >= 0) { float dx = p.x - plan.solid[id * 4], dz = p.z - plan.solid[id * 4 + 1], w = plan.solid[id * 4 + 2] + .32f, m = dx * dx + dz * dz; if (m < w * w && m > 1e-5f) { m = Mathf.Sqrt(m); p.x += dx / m * (w - m); p.z += dz / m * (w - m); } }
                    else { int o = (-id - 1) * 6; float X = p.x - plan.walls[o], Z = p.z - plan.walls[o + 1], s = Mathf.Sin(plan.walls[o + 2]), c = Mathf.Cos(plan.walls[o + 2]), u = X * c - Z * s, v = X * s + Z * c, w = plan.walls[o + 3] + .32f, d = plan.walls[o + 4] + .32f; if (Mathf.Abs(u) >= w || Mathf.Abs(v) >= d) continue; if (w - Mathf.Abs(u) < d - Mathf.Abs(v)) u = u < 0 ? -w : w; else v = v < 0 ? -d : d; p.x = plan.walls[o] + u * c + v * s; p.z = plan.walls[o + 1] - u * s + v * c; }
                }
                // too steep to climb, and the edge of the island: the ground itself leads back
                int gi = Mathf.RoundToInt((p.x - X0) / S), gj = Mathf.RoundToInt((p.z - Z0) / S); var n = Normal(gi, gj); if (n.y < .66f) { p.x += n.x * .16f; p.z += n.z * .16f; }
                // no deeper into the water than to the chest
                if (n.y >= .66f && Ground(p.x, p.z) < -2.75f && Floor(p.x, p.z) < -2.7f && !Afloat.May(p)) { var up = new Vector2(-n.x, -n.z); for (int q = 1; q < 12 && up.sqrMagnitude < 1e-5f; q++) { var v = Normal(gi + q, gj); up = new Vector2(-v.x, -v.z); } up.Normalize(); p.x += up.x * .2f; p.z += up.y * .2f; }
                float e = Coast(p.x, p.z); if (e < 2.5f) { float ex = Coast(p.x + 2, p.z) - Coast(p.x - 2, p.z), ez = Coast(p.x, p.z + 2) - Coast(p.x, p.z - 2), m = Mathf.Sqrt(ex * ex + ez * ez); if (m > .01f) { p.x += ex / m * (2.5f - e); p.z += ez / m * (2.5f - e); } }
            }
            Camps.Push(ref p); p.y = Floor(p.x, p.z); if (p.y < -2.9f && Afloat.May(p)) p.y = -2.9f; return true;
        }
        float Coast(float x, float z) { return (Mix(aux, (x - X0) / S, (z - Z0) / S, this).g * 255 - 128) / 4; }
        // how far the camera can go back before it meets a hill or a house
        public float Free(Vector3 at, Vector3 back)
        {
            if (Palace.In(at.x, at.z)) return Palace.Look(at, back);
            for (int i = 1; i <= 12; i++) { var q = at + back * (i / 12f); if (q.y < Floor(q.x, q.z) + .2f || Camps.Hides(q)) return (i - 1) / 12f; List<int> l; if (!near.TryGetValue(Key(Mathf.FloorToInt(q.x / Net), Mathf.FloorToInt(q.z / Net)), out l)) continue; foreach (int id in l) { if (id >= 0) continue; int o = (-id - 1) * 6; float X = q.x - plan.walls[o], Z = q.z - plan.walls[o + 1], s = Mathf.Sin(plan.walls[o + 2]), c = Mathf.Cos(plan.walls[o + 2]); if (Mathf.Abs(X * c - Z * s) < plan.walls[o + 3] + .25f && Mathf.Abs(X * s + Z * c) < plan.walls[o + 4] + .25f && q.y < Ground(q.x, q.z) + plan.walls[o + 5]) return (i - 1) / 12f; } }
            return 1;
        }
    }
}
