// "Here I stand": one more ability to pick from for the Paladin (sk_call). By Abel. It replaces nothing and is off for players (SpireData/abelextras.json); in the Unity editor it can be learned in the one big tree.
// He plants a pillar of light. For four seconds up to five enemies go for it instead of him, truly (Foe.Taunt). What they strike it with is kept, and half of it comes back when it bursts.
// Lords fall for it for two and a half seconds, and then not again for nine. People in a duel do not, there it only bursts. Beasts of the wild move by themselves (Wild.cs): they are only slowed.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;

namespace SpireTest
{
    public static class PaladinCall
    {
        public const string Cls = "shield", Move = "sk_call", File = "abelextras"; const string Borrows = "sk1";
        [Serializable] class OneA { public bool on; public string move; } [Serializable] class ListA { public OneA[] abilities; }
        static bool on, read, lab; public static bool Allowed { get { if (!read) { read = true; var t = Resources.Load<TextAsset>("SpireData/" + File); var l = t ? JsonUtility.FromJson<ListA>(t.text) : null; on = l != null && l.abilities != null && Array.Exists(l.abilities, a => a.move == Move && a.on); } return on || lab; } }
        static SkillD skill;
        public static SkillD Skill { get { return skill ?? (skill = new SkillD { name = "Here I stand", move = Move, cost = 30, cd = 16, lv = 29, hits = new HitD[0], desc = "Plant a pillar of light. For 4 seconds up to five enemies within 7 m strike at it instead of you. Then it bursts, and gives back half of what it took.", mods = new[] { new ModD { n = "Long vigil", t = "Lasts 50% longer.", L = 1.5f }, new ModD { n = "Heard afar", t = "Reaches 30% further.", R = 1.3f }, new ModD { n = "Breather", t = "Also heals you for 12.", h = 12 } } }); } }
        public static void Known()
        {
            if (!Allowed) return; DB.Load(); MoveD o; if (!DB.Moves.ContainsKey(Move) && DB.Moves.TryGetValue(Borrows, out o)) DB.Moves[Move] = new MoveD { id = Move, d = o.d, c = o.c, inv = o.inv, mv = o.mv, spin = o.spin, col = o.col, heavy = o.heavy, hits = new HitD[0], k = o.k };
            var b = Blows.Of(Cls); Blows.Move m; if (b != null && !b.moves.ContainsKey(Move) && b.moves.TryGetValue(Borrows, out m)) b.moves[Move] = m;
        }

        /// comes in by the door that is in Skills.Events already (WarlockWays.Events)
        public static bool Events(Hero h, string m, Ev into) { if (m != Move) return false; if (!Allowed) return true; var at = h.Aim(); var d = at - h.pos; if (d.magnitude > 6) at = h.pos + d.normalized * 6; at = h.Inside(at); at.y = Wild.On ? Wild.Y(at.x, at.z) : h.pos.y; into.Add(new KeyValuePair<float, Action>(.4f, () => Stand(h, at))); return true; }

        static readonly Dictionary<Foe, float> proud = new Dictionary<Foe, float>();
        static void Stand(Hero h, Vector3 at)
        {
            float last = 4 * h.mL, till = Fight.T + last, took = 0, flare = 0; var L = new List<Foe>(); foreach (var f in Fight.Foes) { var d = f.pos - at; d.y = 0; float w; if (f.Hittable && !f.passive && !(f is Duelist) && (!Wild.On || f.Hunting) && d.magnitude - f.r < 7 * h.mR && !(f.boss && proud.TryGetValue(f, out w) && Fight.T < w)) L.Add(f); }
            L.Sort((a, b) => (a.pos - at).sqrMagnitude.CompareTo((b.pos - at).sqrMagnitude)); if (L.Count > 5) L.RemoveRange(5, L.Count - 5); if (proud.Count > 20) proud.Clear();
            Func<Vector3?> goal = () => Fight.T < till && Fight.P == h && !h.down ? at : (Vector3?)null; foreach (var f in L) { if (f is Animal) { f.Slow(.4f, last); continue; } float s = f.boss ? Mathf.Min(2.5f, last) : last; if (f.boss) proud[f] = Fight.T + s + 9; f.Taunt(goal, s, d => { took += d; flare = 1; Fx.Bits(at + Vector3.up * 1.2f, 6, Fx.Gold, 3); Sfx.Play("block", .4f, 1.2f, at); }); }
            Sfx.Play("holy", .8f); Sfx.Play("roar", .35f, 1.2f); Fx.Shock(at, 7 * h.mR, Fx.Gold, .5f); Fight.Shake(.3f);
            var z = h.Ground(at, 1, 4, .05f, Fx.Gold, q => { flare = Mathf.Max(0, flare - .15f); for (int i = Fight.Orbs.Count - 1; i >= 0; i--) { var o = Fight.Orbs[i]; if (o.back || !L.Contains(o.from) || (o.p - at - Vector3.up).magnitude > 1.1f) continue; took += o.dmg; flare = 1; Fx.Burst(o.p, 8, o.c, 3); Fight.Orbs.RemoveAt(i); } }, q =>
            {
                if (Fight.P != h || h.down) return; h.Around(at, 4, 18 + Mathf.Min(60, took * .5f), 7, 2.6f, true); Fx.Pillar(at, 1.6f, Fx.Gold); Fx.Shock(at, 4.6f * h.mR, Fx.Gold, .5f); Sfx.Play("boom", .7f); Fight.Shake(.5f);
            }); z.quiet = true;
            Fx.Add(last, k =>
            {
                if (Fight.P != h) return; float a = Mathf.Min(1, k * last * 5), beat = .8f + .2f * Mathf.Sin(Fight.T * 5); var g = at + Vector3.up * .06f; Fx.Ring(g, .82f, .90f, Fx.Gold, .8f * a, .8f * a); Fx.Ring(g, 0, .85f, Fx.Gold, .30f * a, .05f); for (int i = 0; i < 4; i++) { float t = Fight.T * .5f + i * 1.571f; var o = at + new Vector3(Mathf.Sin(t), 0, Mathf.Cos(t)) * .42f; Fx.Strip(o, o + Vector3.up * 2.3f, .16f, .05f, Fx.Gold, .55f * a * beat, .15f * a); }
                Fx.Strip(at, at + Vector3.up * 2.9f * a, .22f + .16f * flare, .10f, Fx.Gold, .9f, .5f); Fx.Needle(at, at + Vector3.up * 2.7f * a, .07f, .03f, Fx.White, .9f); Fx.Dot(at + Vector3.up * 2.9f * a, .34f + .25f * flare, Fx.Gold, .8f);
                // whom it holds: two short strokes over the head, as with the Warlock's pets
                var s = new Vector3(Mathf.Cos(Cam.Yaw), 0, -Mathf.Sin(Cam.Yaw)); foreach (var f in L) if (f.Hittable && f.lureUntil > Fight.T) { var o = f.pos + Vector3.up * (f.height + 2.05f * Mathf.Max(.5f, f.d.s)); foreach (int e in new[] { -1, 1 }) Fx.Needle(o + s * (.05f * e), o + s * (.15f * e) + Vector3.up * .24f, .015f, .040f, Fx.Gold, .95f); }
            });
        }

        static Texture2D pic; static Texture2D Picture(string m) { if (m != Move) return null; if (pic) return pic; var a = Resources.Load<TextAsset>("SpireMenus/abelcall"); if (!a) return null; pic = new Texture2D(2, 2, TextureFormat.RGBA32, true, Mx.Linear) { wrapMode = TextureWrapMode.Clamp }; pic.LoadImage(a.bytes, false); return pic; }
        class Keeper : MonoBehaviour
        {
            static Keeper I; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
            static void Boot()
            {
                read = lab = false; skill = null; proud.Clear(); if (Application.isBatchMode) return;
#if UNITY_EDITOR
                DevTree.Add(Cls, way => way == 0 ? new[] { Skill } : null, File, b => lab = b, (m, b) => { if (m == Move) { read = true; on = b; } }, Picture);
#else
                if (!Allowed) return;
#endif
                if (I) return; var g = new GameObject("Paladin call keeper"); DontDestroyOnLoad(g); I = g.AddComponent<Keeper>();
            }
            void LateUpdate() { Known(); }
        }
    }
}
