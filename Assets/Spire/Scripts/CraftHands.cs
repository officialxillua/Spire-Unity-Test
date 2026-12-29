// The moment one does with the hands: out in the land, holding E on a plant and letting go in time; at the kettle, keeping the heat where it belongs.
// Nobody has to: a short press gathers as it always did, and the kettle can be left to itself.
using System;
using UnityEngine;

namespace SpireTest
{
    public static class Hands
    {
        // ---- gathering ----
        static Node node; static Action<Node> take; static CLife life; static bool again, clean; static string what; static float t; public static float Mid, Half;
        public static bool Busy { get { return node != null; } } public static float At { get { return life == null ? 0 : Mathf.Clamp01(t / Mathf.Max(.2f, life.seconds)); } } public static string Hint { get { return life == null ? "" : life.hint; } }
        public static void Drop() { node = null; take = null; again = clean = false; }
        /// asked at the head of Wild.Take. true: the hand is at work, take is called again when it is done
        public static bool Ask(Node n, string k, Action<Node> take_)
        {
            if (!Crafts.On || again) return false; if (node != null) return true; var l = Array.Find(Crafts.F.lifes, q => Array.IndexOf(q.nodes, k) >= 0); if (l == null) return false; node = n; what = k; take = take_; life = l; t = 0; clean = false; Half = l.zone + Crafts.Perk(l, "wide"); Mid = UnityEngine.Random.Range(.52f, .90f - Half); return true;
        }
        /// how many more a pick brings
        public static int More { get { if (!again || life == null) return 0; int n = clean ? 1 : 0; if (UnityEngine.Random.value < Crafts.Perk(life, "more") + Crafts.Eye) n++; return n; } }
        public static bool Good(float x) { return Mathf.Abs(x - Mid) <= Half; }
        public static void Tick(float dt)
        {
            if (node == null) return; var P = Fight.P; if (P == null || P.down || P.Striking || Steed.Riding || Hud.Open || !Wild.On || node.g == null || !node.g.activeSelf || Flat(P.pos - node.p) > 2.6f) { Drop(); return; }
            t += dt; bool held = In.Held(Act.Use); if (held && t < life.seconds) return; Finish(!held && t > .15f && Good(At));
        }
        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        static void Finish(bool good)
        {
            var n = node; var f = take; var l = life; string k = what; node = null; take = null; clean = good; again = true; float was = n.back; try { f(n); } finally { again = clean = false; }
            if (n.back == was) return; /* the bag was full: nothing was picked */ if (good) { Bag.Learn(l.k, 7); float b = Crafts.Perk(l, "back"); if (b > 0) n.back = Time.time + (n.back - Time.time) * b; Pops.Say(n.p + Vector3.up * 1.3f, "Clean", Pops.Good); Sfx.Play("level", .22f, 1.5f); } Crafts.Find(l, k, good);
        }

        // ---- the kettle: heat rises while one holds and falls while one does not; the gold wanders ----
        public static CRecipe Pot; public static int Many; static float left, all, inside, speed, phase; public static float Heat, Gold, Wide; public static float PotLeft { get { return all <= 0 ? 0 : left / all; } } public static float PotGood { get { return all - left < .1f ? 0 : inside / (all - left); } }
        public static void Begin(CRecipe r, int n) { Pot = r; Many = n; all = left = Mathf.Max(2, Crafts.Craft(r.c).stir); inside = 0; Heat = .35f; speed = 0; phase = UnityEngine.Random.value * 6; int over = Crafts.Level(r.c) - r.lv; Wide = Mathf.Clamp(.15f + .004f * over, .15f, .21f); Gold = .5f; Sfx.Play("drip", .5f); }
        public static void Away() { Pot = null; }
        /// how good it became: 0 sound, 1 fine, 2 bright
        public static int Fine(float share) { return share >= .75f ? 2 : share >= .45f ? 1 : 0; }
        public static bool Boil(float dt, bool hold)
        {
            if (Pot == null) return false; dt = Mathf.Min(dt, .05f); left -= dt; phase += dt; Gold = .5f + .24f * Mathf.Sin(phase * 1.1f) + .08f * Mathf.Sin(phase * 2.7f); speed = Mathf.Lerp(speed, hold ? .62f : -.55f, 1 - Mathf.Exp(-5 * dt)); Heat = Mathf.Clamp01(Heat + speed * dt); if (Heat <= 0 || Heat >= 1) speed = 0; if (Mathf.Abs(Heat - Gold) <= Wide) inside += dt; if (left > 0) return false;
            var r = Pot; int n = Many, f = Fine(inside / all); Pot = null; if (Crafts.Make(r, n, f)) { Menus.Say(new[] { "Sound: ", "Fine: ", "Bright: " }[f] + Crafts.Name(r.o)); Sfx.Play("level", .3f + .2f * f, 1 + .15f * f); } return true;
        }
    }
}
