// What a lord leaves behind: it springs out of him, lies there for a breath in the colour of how rare it is, and flies to the hero. And weapons that show how good they are.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Loot
    {
        class Drop { public Vector3 p, v; public float t, wait; public int code, marks, rare; } static readonly List<Drop> all = new List<Drop>(); public static int Taken;
        public static void Reset() { all.Clear(); }
        public static void Spill(int floor, Vector3 at)
        {
            Taken = 0; int marks = 20 + 15 * floor, n = 5 + floor / 2; for (int i = 0; i < n; i++) Fling(at, 0, i == 0 ? marks - marks / n * (n - 1) : marks / n, 0); foreach (int c in Bag.Roll(floor)) Fling(at, c, 0, Gear.Rarity(Bag.Class, c)); Sfx.Play("coin", .8f);
        }
        /// for the tests: one of each colour
        public static void Show(Vector3 at) { for (int r = 0; r < 5; r++) Fling(at, 0, 1, r); }
        static void Fling(Vector3 at, int code, int marks, int rare) { float a = Random.value * 6.283f, v = Random.Range(2.2f, 4.2f); all.Add(new Drop { p = at + Vector3.up * 1.4f, v = new Vector3(Mathf.Sin(a) * v, Random.Range(4.5f, 6.5f), Mathf.Cos(a) * v), code = code, marks = marks, rare = rare, wait = code != 0 ? 1.5f : Random.Range(.8f, 1.1f) }); }
        public static bool Any { get { return all.Count > 0; } }
        public static void Tick(float dt)
        {
            var P = Fight.P; if (P == null) return; for (int i = all.Count - 1; i >= 0; i--)
            {
                var d = all[i]; d.t += dt; bool gear = d.code != 0 || d.rare > 0; var c = gear ? Gear.RareC[d.rare] : new Color(1, .82f, .36f); float ground = Wild.Y(d.p.x, d.p.z) + .28f;
                if (d.t < d.wait || P.down) { d.v.y -= 16 * dt; d.p += d.v * dt; if (d.p.y < ground) { d.p.y = ground; if (d.v.y < -2) { d.v.y *= -.35f; Sfx.Play(gear ? "metal" : "coin", .25f, 1, d.p); } else d.v.y = 0; d.v.x *= .6f; d.v.z *= .6f; } }
                else { var to = P.Chest - d.p; float v = Mathf.Lerp(4, 22, Mathf.Clamp01((d.t - d.wait) * 1.6f)); if (to.magnitude < .45f || d.t > d.wait + 4) { all.RemoveAt(i); Taken++; if (d.code != 0) Bag.Give(d.code, true); if (d.marks > 0 && d.rare == 0) Bag.Marks(d.marks); Fx.Bits(P.Chest, gear ? 16 : 5, c, gear ? 3 : 1.6f, 3, .6f, .05f); Sfx.Play(gear ? "level" : "coin", gear ? .5f : .4f); continue; } d.p += to.normalized * v * dt; }
                if (gear) { float h = 2.2f + d.rare * .9f, a = Mathf.Clamp01(d.t * 3); Fx.Strip(d.p, d.p + Vector3.up * h, .10f + .03f * d.rare, .02f, c, .75f * a, 0); Fx.Strip(d.p, d.p + Vector3.up * h * .7f, .035f, .01f, Color.white, .8f * a, 0); Fx.Ring(new Vector3(d.p.x, ground - .22f, d.p.z), .34f, .42f, c, .8f * a, .8f * a); Gem(d.p, .17f + .02f * d.rare, c, d.t * 2.4f); if (d.rare > 2 && Random.value < dt * 14) Fx.Bits(d.p + Random.insideUnitSphere * .3f, 1, c, .8f, -1.5f, .9f, .04f); }
                else { Gem(d.p, .085f, c, d.t * 7 + i); if (Random.value < dt * 3) Fx.Bits(d.p, 1, c, .5f, 0, .4f, .03f); }
            }
        }
        // a small cut stone of light: eight sides
        static void Gem(Vector3 p, float r, Color c, float turn) { var up = Vector3.up * r * 1.35f; for (int i = 0; i < 4; i++) { float a = turn + i * Mathf.PI / 2; var s = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r; var s2 = new Vector3(Mathf.Sin(a + Mathf.PI / 2), 0, Mathf.Cos(a + Mathf.PI / 2)) * r; Fx.Strip(p + up, p + s, .012f, .03f, Color.Lerp(c, Color.white, .5f), 1, 1, false); Fx.Strip(p - up, p + s, .012f, .03f, c, 1, 1, false); Fx.Strip(p + s, p + s2, .03f, .03f, Color.Lerp(c, Color.white, .25f), 1, 1, false); } Fx.Dot(p, r * 1.5f, c, .55f); Fx.Dot(p, r * .7f, Color.white, .8f); }

        // ---- the weapon in the hand: from Uncommon on a thin line of light along it, Epic and Legendary shed sparks ----
        public static void Glow(Hero P, float dt)
        {
            if (!Menus.On || P.down || P.peace && !P.drawn || Steed.Riding || Acts.On || !P.rig.root.gameObject.activeInHierarchy) return; var w = Bag.Me.w; if (w == null || w.Length < 8 || w[7] == 0) return; int r = Gear.Rarity(P.c.id, w[7]); if (r < 1) return; var c = Gear.RareC[r]; float k = .16f + .07f * r + .05f * Mathf.Sin(Time.time * 2.2f); int n = P.c.id == "dance" || P.c.id == "ironfist" ? 2 : 1; for (int i = 0; i < n; i++) { Vector3 a, b; P.rig.Edge(i, out a, out b); if ((b - a).sqrMagnitude < .01f) continue; Fx.Strip(a, b, .05f + .012f * r, .03f, c, k * .8f, k * .5f); if (r > 2 && Random.value < dt * (r > 3 ? 9 : 4)) Fx.Bits(Vector3.Lerp(a, b, Random.value), 1, c, .35f, -.6f, .8f, .028f); }
        }
    }
}
