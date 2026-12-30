// The first animal that lives in a house of one's own: the whelp from the Warlock's quest "Do not untie" (Owen, 29 December: no pet for fights any more, but a pet for the house). His body is FiendBody(0), as Abel made it.
// He sleeps by the fire, gets up when his hero comes home, runs to him and is glad, trots after him for a while, looks about the room and lies down again. One can stroke him. He never leaves the house, fights nobody and is in nobody's way.
// Whose he is stands in ClassQuests.WhelpHome. In the editor: Spire > House pet, to have him without the quest.
using System;
using UnityEngine;

namespace SpireTest
{
    public partial class FiendBody
    {
        /// after Set: lies flat and breathes slowly. k: how much, 0 to 1
        static Mesh lid; Transform[] lids;
        // two lids with a dark line where they meet the cheek. Only the whelp has eyes of this size
        void Lids(float k) { if (lids == null) { if (k <= 0) return; if (!lid) { var c = new Wild.Clay(); c.Ball(Vector3.zero, Vector3.one * .078f, "#8a2a74", "#a83a8a", 0, 1, 10); c.Ball(new Vector3(0, -.022f, .062f), new Vector3(.052f, .009f, .024f), "#2a0f2c", null, 0, 1, 7); lid = c.Made("whelp lid"); } lids = new Transform[2]; for (int i = 0; i < 2; i++) lids[i] = Put(lid, up, new Vector3((i * 2 - 1) * Size_[0].x * .39f, Size_[0].y * .55f, Size_[0].z * .74f)); } bool on = k > .02f; foreach (var t in lids) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); /* they come down from above */ t.localScale = new Vector3(1, Mathf.Max(.02f, k), 1); t.localPosition = new Vector3(t.localPosition.x, Size_[0].y * .55f + .07f * (1 - k), Size_[0].z * .74f); } }
        public void Doze(float k) { if (!root) return; Lids(Mathf.Clamp01((k - .35f) / .5f)); if (l.gameObject.activeSelf != k < .9f) { l.gameObject.SetActive(k < .9f); r.gameObject.SetActive(k < .9f); } if (k <= 0) return; /* down onto the belly, the legs drawn in */ var fold = new Vector3(1, 1 - .85f * k, 1); l.localScale = r.localScale = fold; root.position -= Vector3.up * (.155f * k * root.localScale.y); float b = .035f * Mathf.Sin(Time.time * 1.7f); var z = root.localScale; root.localScale = new Vector3(z.x * (1 + .12f * k), z.y * (1 - (.13f - b) * k), z.z * (1 + .10f * k)); up.localRotation = Quaternion.Slerp(up.localRotation, Quaternion.identity, k); low.localRotation = Quaternion.Slerp(low.localRotation, Quaternion.identity, k); }
    }

    public static partial class Nest
    {
        enum Mood { Sleeps, Greets, Follows, Looks, Home } static FiendBody whelp; static Mood mood; static Vector3 wp, goal, bed; static float wa, wv, nap, till, stuck; static bool met; static Spot stroke; static int strokes;
        static readonly string[] Said = { "It leans against your leg", "It purrs. It sounds like a small mill", "It rolls over, and falls asleep for a moment", "It holds your sleeve with its teeth, very gently", "One of its ears turns inside out" };
#if UNITY_EDITOR
        const string PetMenu = "Spire/House pet/Whelp, without the quest"; static bool Always { get { return PlayerPrefs.GetInt("spire.dev.housepet", 0) == 1; } }
        [UnityEditor.MenuItem(PetMenu)] static void PetTurn() { PlayerPrefs.SetInt("spire.dev.housepet", Always ? 0 : 1); PlayerPrefs.Save(); if (!Always) WhelpOff(); Debug.Log(Always ? "The whelp lives in your own house now. Go in, or out and in again" : "The whelp only comes once your Warlock has done the quest Do not untie"); } [UnityEditor.MenuItem(PetMenu, true)] static bool PetTick() { UnityEditor.Menu.SetChecked(PetMenu, Always); return true; }
#else
        const bool Always = false;
#endif
        static bool HasWhelp { get { return H != null && D != null && room && (Always || ClassQuests.WhelpHome); } }
        static Vector3 Floor(float x, float z) { return room.TransformPoint(new Vector3(-x, 0, z)); }
        // may he stand here: on the floor of the room, and in no piece of furniture
        static bool Free_(Vector3 p) { if (!Inside.Clear(p, p)) return false; var q = room.InverseTransformPoint(p); var a = new Vector2(-q.x, q.z); return (Push(a, false) - a).sqrMagnitude < 1e-6f; }
        static bool Place(Vector3 near, float r, out Vector3 p) { for (int i = 0; i < 24; i++) { float g = UnityEngine.Random.value * Mathf.PI * 2, d = r * Mathf.Sqrt(UnityEngine.Random.value) * (.4f + .6f * i / 24f); p = near + new Vector3(Mathf.Sin(g) * d, 0, Mathf.Cos(g) * d); if (Free_(p)) return true; } p = near; return false; }
        static void WhelpIn()
        {
            float a = D.hearth[4]; bed = D.pet != null && D.pet.Length > 1 ? Floor(D.pet[0], D.pet[1]) : Floor(D.hearth[0] + Mathf.Sin(a) * 1.15f + Mathf.Cos(a) * .35f, D.hearth[2] + Mathf.Cos(a) * 1.15f - Mathf.Sin(a) * .35f); if (!Free_(bed)) { Vector3 q; if (!Place(bed, 1.6f, out q) && !Place(Floor((D.R[0] + D.R[1]) / 2, (D.R[2] + D.R[3]) / 2), 2.4f, out q)) return; bed = q; }
            whelp = new FiendBody(0); wp = goal = bed; var o = Floor(D.hearth[0], D.hearth[2]) - bed; wa = Mathf.Atan2(o.x, o.z) + .9f; wv = 0; nap = 1; mood = Mood.Sleeps; met = false; till = 0; stroke = new Spot { p = wp, r = 1.15f, quiet = true, say = "Stroke the whelp", go = Stroke }; if (!Inside.Spots.Contains(stroke)) Inside.Spots.Add(stroke);
        }
        static void WhelpOff() { if (whelp != null) whelp.Destroy(); whelp = null; if (stroke != null) Inside.Spots.Remove(stroke); stroke = null; }
        static void Stroke()
        {
            if (whelp == null) return; bool slept = nap > .3f; met = true; mood = Mood.Follows; till = Time.time + 14; if (!slept) whelp.Show("glee"); /* he turns and gets up in his own time */ Sfx.Play("roar", .10f, 2.1f, wp); var p = wp + Vector3.up * .55f; for (int i = 0; i < 5; i++) { float g = UnityEngine.Random.Range(-.22f, .22f), t = UnityEngine.Random.Range(.7f, 1.2f); Fx.Add(t, k => Fx.Dot(p + new Vector3(g, .55f * k, 0), .09f * (1 - k * .5f), new Color(1, .55f, .70f), .9f * (1 - k))); }
            Menus.Say(Said[strokes++ % Said.Length]);
        }
        // once a picture, while one is in the house and does not decorate
        static void Whelp(float dt)
        {
            if (!HasWhelp) { if (whelp != null) WhelpOff(); return; } if (whelp == null) { if (Time.time < till) return; WhelpIn(); if (whelp == null) { till = Time.time + 5; return; } } if (dt <= 0) return; if (dt > .05f) dt = .05f; if (stroke != null && !Inside.Spots.Contains(stroke)) Inside.Spots.Add(stroke);
            var hero = Game.I.hero.pos; float up_ = hero.y - wp.y, far = Mathf.Abs(up_) > 1.2f ? 99 : Flat(hero, wp), T = Time.time; bool go = false; float pace = 1.5f;
            switch (mood)
            {
                case Mood.Sleeps: if (!met && far < 5.5f || met && far < 1.6f && T > till) { met = true; mood = Mood.Greets; till = T + 6; Sfx.Play("roar", .10f, 1.9f, wp); } break;
                case Mood.Greets: goal = hero; go = far > 1.05f; pace = Mathf.Clamp((far - .8f) * 2.6f, .6f, 4.6f); if (!go && nap <= .05f) { whelp.Show("glee"); mood = Mood.Follows; till = T + UnityEngine.Random.Range(14f, 24f); } else if (T > till) { mood = Mood.Follows; till = T + 10; } break;
                case Mood.Follows: goal = hero; go = far < 99 && far > (wv > .1f ? 1.1f : 1.9f); pace = Mathf.Clamp(far * 1.6f, 1.2f, 5); if (T > till) { mood = Mood.Looks; till = T + UnityEngine.Random.Range(10f, 20f); Place(wp, 3.2f, out goal); } break;
                case Mood.Looks: go = Flat(goal, wp) > .15f; if (!go && UnityEngine.Random.value < dt * .4f) { Vector3 q; if (Place(wp, 3.2f, out q)) goal = q; } if (T > till) { mood = Mood.Home; goal = bed; till = T + 14; } break;
                case Mood.Home: go = Flat(bed, wp) > .12f; if (!go || T > till) { mood = Mood.Sleeps; till = T + UnityEngine.Random.Range(35f, 70f); } break;
            }
            nap = Mathf.MoveTowards(nap, mood == Mood.Sleeps ? 1 : 0, dt * (mood == Mood.Sleeps ? .7f : 2.2f)); if (nap > .25f) go = false; wv = Mathf.Lerp(wv, go ? pace : 0, 1 - Mathf.Exp(-(go ? 9 : 16) * dt)); if (!go && wv < .08f) wv = 0;
            if (go) { var d = goal - wp; float a = Mathf.Atan2(d.x, d.z), step = Mathf.Min(wv * dt, d.magnitude); bool moved = false; for (int i = 0; i < 7 && !moved; i++) { float b = a + (i + 1) / 2 * .55f * (i % 2 == 0 ? 1 : -1); var q = wp + new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * step; if (!Free_(q)) continue; q.y = bed.y; wp = q; moved = true; wa += Mathf.DeltaAngle(wa * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-10 * dt)); } if (!moved) { wv = 0; stuck += dt; if (stuck > 1.5f) { stuck = 0; if (mood == Mood.Home) { wp = bed; } else { mood = Mood.Home; goal = bed; till = Time.time + 6; } } } else stuck = 0; }
            else if (mood == Mood.Greets || mood == Mood.Follows) { var d = hero - wp; if (far < 6) wa += Mathf.DeltaAngle(wa * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-5 * dt)); }
            whelp.Set(wp, wa, wv, 0, 0, .82f, dt); whelp.Doze(nap * nap * (3 - 2 * nap)); if (stroke != null) stroke.p = wp;
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
    }
}
