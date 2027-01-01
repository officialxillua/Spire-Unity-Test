// The Warlock's second and third way: Fiendcaller (wl1_0 to wl1_10, WarlockFiends.cs) and Hexer (wl2_0 to wl2_9, WarlockHexes.cs). By Abel.
// Names, texts, costs, cooldowns and levels come from SpireData/otherways.json; what the upgrades do in numbers stands here, in Mods.
// Every ability has its own switch in SpireData/abelskills.json, all of them off to begin with. One that is off is not known to the game at all: no move, no skill, no effect.
// Hooked in by one line in Skills.Events. Everything that lives on after the cast (fiends, knots, coins) hangs on one quiet Zone of the fight:
// when the fight is cleared, a round begins anew or another hero stands there, that Zone is gone, and Keeper sweeps up what is left.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        public const string Cls = "warlock";

        // ---- the switches ----
        [Serializable] class OneA { public bool on; public string move, tree, name, text; } [Serializable] class ListA { public OneA[] abilities; }
        static HashSet<string> chosen; static bool lab;
        /// has this ability been switched on? In the Unity editor they can all be tried from the skills page (DevTree.cs)
        public static bool Allowed(string move) { if (move == null || !Like.ContainsKey(move)) return false; return lab || Chosen.Contains(move); }
        static HashSet<string> Chosen { get { if (chosen != null) return chosen; chosen = new HashSet<string>(); foreach (var n in new[] { "abelskills", "abelpets" }) { var t = Resources.Load<TextAsset>("SpireData/" + n); var l = t ? JsonUtility.FromJson<ListA>(t.text) : null; if (l != null && l.abilities != null) foreach (var a in l.abilities) if (a.on) chosen.Add(a.move); } return chosen; } }

        // ---- the numbers of the upgrades, three for each skill, in the order of otherways.json ----
        static ModD M(float R = 1, float D = 1, float T = 1, float L = 1, float num = 0, float x = 0, float b = 0, float s = 0, float H = 0, float i = 0, float v = 0, float h = 0) { return new ModD { R = R, D = D, T = T, L = L, num = num, x = x, b = b, s = s, H = H, i = i, v = v, h = h }; }
        static readonly Dictionary<string, ModD[]> Mods = new Dictionary<string, ModD[]>
        {
            { "wl1_0", new[] { M(x: 1), M(R: 1.3f), M(D: 1.3f) } }, { "wl1_1", new[] { M(D: 1.3f), M(L: 2), M(T: .65f) } }, { "wl1_2", new[] { M(b: 5), M(R: 1.3f), M(s: .35f) } },
            { "wl1_3", new[] { M(D: 1.35f), M(i: .5f), M(R: 1.35f) } }, { "wl1_4", new[] { M(L: 1.5f), M(x: 1), M(T: .7f) } }, { "wl1_5", new[] { M(R: 1.35f), M(D: 1.4f), M(x: 1) } },
            { "wl1_6", new[] { M(L: 1.5f), M(R: 1.3f), M(D: 1.25f) } }, { "wl1_7", new[] { M(L: 1.5f), M(h: 12), M(x: 1) } }, { "wl1_8", new[] { M(R: 1.3f), M(D: 1.25f), M(x: 1) } },
            { "wl1_9", new[] { M(R: 1.25f), M(L: 1.4f), M(x: 1) } }, { "wl1_10", new[] { M(L: 1.4f), M(D: 1.3f), M(x: 1) } },
            { "wl2_0", new[] { M(num: 1), M(D: 1.3f), M(R: 1.35f) } }, { "wl2_1", new[] { M(x: 1), M(R: 1.4f), M(L: 1.5f) } }, { "wl2_2", new[] { M(D: 1.25f), M(s: .4f), M(x: 1) } },
            { "wl2_3", new[] { M(x: 1), M(D: 1.6f), M(T: .7f) } }, { "wl2_4", new[] { M(R: 1.4f), M(D: 1.6f), M(x: 1) } }, { "wl2_5", new[] { M(num: 4), M(D: 1.25f), M(H: .15f) } },
            { "wl2_6", new[] { M(R: 1.3f), M(L: 1.5f), M(D: 1.4f) } }, { "wl2_7", new[] { M(L: 1.5f), M(h: 14), M(v: 5) } }, { "wl2_8", new[] { M(num: 3), M(D: 1.25f), M(b: 5) } },
            { "wl2_9", new[] { M(R: 1.25f), M(D: 1.25f), M(x: 1) } }
        };

        // ---- which recording of the first way each of them borrows. The skill strikes at the moment that recording strikes ----
        static readonly Dictionary<string, string> Like = new Dictionary<string, string>
        {
            { "wl1_0", "xk2" }, { "wl1_1", "xT5" }, { "wl1_2", "xT7" }, { "wl1_3", "xT4" }, { "wl1_4", "xT8" }, { "wl1_5", "xT3" }, { "wl1_6", "x3" }, { "wl1_7", "xT8" }, { "wl1_8", "xLA" }, { "wl1_9", "xT6" }, { "wl1_10", "xk1" },
            { "wl2_0", "x1" }, { "wl2_1", "xLA" }, { "wl2_2", "xT3" }, { "wl2_3", "x3" }, { "wl2_4", "xT7" }, { "wl2_5", "xk0" }, { "wl2_6", "xk1" }, { "wl2_7", "xT8" }, { "wl2_8", "x2" }, { "wl2_9", "xT9" }
        };
        /// the moves have to be known before the first of them is begun, and on every computer, so that others see them too. As soon as a move has a recording of its own in fights.bytes, or a line in moves.json, that one is taken
        public static void Known()
        {
            if (!lab && Chosen.Count == 0) return; DB.Load(); foreach (var q in Like) { MoveD o; if (!Allowed(q.Key)) continue; if (DB.Moves.ContainsKey(q.Key) || !DB.Moves.TryGetValue(q.Value, out o)) continue; DB.Moves[q.Key] = new MoveD { id = q.Key, d = o.d, c = o.c, inv = o.inv, mv = o.mv, spin = o.spin, col = o.col, heavy = o.heavy, hits = new HitD[0], k = o.k }; }
            var b = Blows.Of(Cls); if (b == null) return; foreach (var q in Like) { Blows.Move o; if (Allowed(q.Key) && !b.moves.ContainsKey(q.Key) && b.moves.TryGetValue(q.Value, out o)) b.moves[q.Key] = o; }
        }

        /// the ten or eleven skills of a way (1 or 2), ready to be used: words from otherways.json, numbers from above
        public static SkillD[] Skills_(int way)
        {
            SkillD[] a; if (made.TryGetValue(way, out a)) return a; var W = Ways.Of(Cls, way); if (W == null || way < 1) return null; a = new SkillD[W.skills.Length];
            for (int i = 0; i < a.Length; i++) { var s = W.skills[i]; ModD[] m; Mods.TryGetValue(s.move, out m); a[i] = new SkillD { name = s.name, move = s.move, desc = s.desc, cost = s.cost, cd = s.cd, lv = s.lv, hits = new HitD[0], mods = new ModD[s.mods.Length] }; for (int j = 0; j < s.mods.Length; j++) { var q = m != null && j < m.Length ? m[j] : new ModD(); a[i].mods[j] = new ModD { n = s.mods[j].n, t = s.mods[j].t, R = q.R, D = q.D, T = q.T, C = q.C, L = q.L, k = q.k, num = q.num, x = q.x, g = q.g, b = q.b, s = q.s, H = q.H, i = q.i, v = q.v, h = q.h, l = q.l, u = q.u }; } Reword(a[i]); }
            return made[way] = a;
        }
        static readonly Dictionary<int, SkillD[]> made = new Dictionary<int, SkillD[]>(); static readonly Dictionary<int, ClassD> worn = new Dictionary<int, ClassD>();
        /// the Warlock as he is in this way: the same stance and basic attacks, other skills. 0: as he always was
        public static ClassD Class(int way)
        {
            Known(); var o = Array.Find(DB.Classes, c => c.id == Cls); if (way == 0) return o; ClassD k; if (worn.TryGetValue(way, out k) && k != null) return k; var S = Skills_(way); if (S == null) return o; var W = Ways.Of(Cls, way);
            // eleven places, as before. Where an ability is switched off, or the way has none, the first way's skill of that place stays: nothing moves about, and nothing is lost
            var N = (SkillD[])o.skills.Clone(); bool any = false; for (int i = 0; i < N.Length && i < S.Length; i++) if (Allowed(S[i].move)) { N[i] = S[i]; any = true; } if (!any) return o;
            return worn[way] = new ClassD { id = o.id, name = o.name, blurb = o.blurb, res = o.res, launch = o.launch, zName = o.zName, color = o.color, way = W.n, role = W.r, wayDesc = W.d, rng = o.rng, def_ = o.def_, sp = o.sp, lc = o.lc, zCd = o.zCd, dash = o.dash, far = o.far, block = o.block, chain = o.chain, air = o.air, stance = o.stance, runA = o.runA, runB = o.runB, skills = N };
        }

        // ---- what a cast does ----
        static Ev E; static Hero P;
        static void At(float t, Action f) { E.Add(new KeyValuePair<float, Action>(t, f)); }
        static void L(float t, Action f) { Fight.Later(t, f); }
        /// true when the move belongs to one of the two ways; its events are then in the list
        public static bool Events(Hero p, string m, Ev into)
        {
            if (LittleFox.Events(p, m, into)) return true; // the Enchantress's fox comes in by the same door
            if (PaladinCall.Events(p, m, into)) return true; // and the Paladin's one more
            WarlockLook.Events(p, m, into); // light only, for the abilities that have a new look
            if (m == null || m.Length < 5 || m[0] != 'w' || m[1] != 'l' || !Allowed(m)) return false; P = p; E = into; Wake(p); return m[2] == '1' ? Fiendcaller(p, m) : m[2] == '2' && Hexer(p, m);
        }

        // ---- small tools ----
        static Vector3 Dir(float a, float r) { return new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); }
        static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z); }
        static float R(float a, float b) { return UnityEngine.Random.Range(a, b); }
        static float Far(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        static Vector3 On(Vector3 p) { p.y = Wild.On || me == null ? Wild.Y(p.x, p.z) : me.pos.y; return p; }
        static readonly Color Plum = new Color(.34f, .10f, .34f), Tooth = new Color(1, .93f, .86f);
        static void Boom(float v) { Sfx.Play("boom", v); Fight.Shake(v); }
        static Vector3 Palm(Hero p) { var h = p.rig != null && p.rig.man != null ? p.rig.man.Find("RightMiddleProximal") : null; return h ? h.position : p.Chest + p.Fwd * .5f; }
        // too heavy to be dragged about, or somebody whose own game says where he stands
        static bool Rooted(Foe f) { var a = f as Animal; var d = f as Duelist; return f.boss || a != null && a.K.po > 0 || d != null && d.peer != null; }
        static float Worth(string stat) { return Menus.On && !In.Robot ? Bag.Bonus(stat) : 1; }
        /// nothing there to do it to: the mana comes back, and the skill with it
        static void Back(Hero p, string why)
        {
            Hud.Note(why, 1.2f); var x = Fight.cx; if (x == null || x.s == null) return; p.energy = Mathf.Min(100, p.energy + x.s.cost * x.C / p.Pool / Mathf.Max(.1f, Worth("energy"))); int i = Array.IndexOf(p.c.skills, x.s); if (i >= 0 && i < p.ready.Length) p.ready[i] = Fight.T + .4f;
        }
        /// a target that is worth a spell: the one marked, or nobody
        static Foe Target(Hero p, float reach) { var f = p.target != null && p.target.Hittable ? p.target : p.Mark(reach); return f != null && f.Hittable && Far(f.pos, p.pos) - f.r <= reach ? f : null; }
        static Foe At_(Vector3 at, float r) { Foe b = null; float bd = r; foreach (var f in Fight.Foes) if (f.Hittable) { float d = Far(f.pos, at) - f.r; if (d < bd) { bd = d; b = f; } } return b; }

        // ---- small bites. Fiends and knots bite often, and must neither stop the picture, nor shake it, nor hold an enemy down for ever ----
        class Purse { public Foe f; public float d, at; } static readonly List<Purse> purses = new List<Purse>(); static Cast plain;
        static void Nip(Foe f, float dmg) { if (f == null || !f.Hittable || !Awake()) return; Purse q = null; foreach (var o in purses) if (o.f == f) { q = o; break; } if (q == null) purses.Add(q = new Purse { f = f }); q.d += dmg; Pay(q); }
        static void Pay(Purse q)
        {
            if (q.d <= 0 || Fight.T < q.at || !q.f.Hittable || q.f.height > .1f) return; float d = q.d; q.d = 0; q.at = Fight.T + (q.f is Duelist ? 1.6f : q.f is Animal ? .9f : .12f); Fight.Soft(() => Quiet(q.f, d, Yaw(q.f.pos - me.pos), plain));
        }
        static void Quiet(Foe f, float dmg, float yaw, Cast x) { float s = Fight.stop, t = Fight.trauma; var p = me; if (PetsOwn) WarlockLook.Small(); Fight.In(x, () => p.Strike(f, dmg, yaw, 0, 0, false)); if (f.Alive) { Fight.stop = s; Fight.trauma = t; } }

        // ---- a change in the hero that lasts as long as it is said anew ----
        static void Hold(ref Buff b, string key, float D, float G) { if (b == null || !me.buffs.Contains(b)) { b = new Buff { key = key }; me.buffs.Add(b); } b.D = D; b.G = G; b.until = Fight.T + .2f; }

        // ---- the heart: beats once in every tick of the fight, and only as long as there is something to do ----
        static Zone heart; static Hero me; static float was, lastHp;
        static void Wake(Hero p)
        {
            if (heart != null && me == p && Fight.Zones.Contains(heart)) return; Wipe(); me = p; was = Fight.T; lastHp = p.hp; plain = new Cast(); heart = new Zone { p = p.pos, life = 1e9f, quiet = true, c = Fx.Hex, fn = Beat }; Fight.Zones.Add(heart); Keeper.Begin();
        }
        // what comes late (a pit that spits out whelps, a thread still flying) may find the heart asleep. False: this is no time for it
        static bool Awake() { var p = Fight.P; if (p == null || p.down || Duel.Hold || p.c.id != Cls) return false; Wake(p); return true; }
        static void Beat(Zone z)
        {
            if (z != heart) { z.life = 0; return; } float dt = Fight.T - was; was = Fight.T; if (dt <= 0) return; if (dt > .2f) dt = .2f;
            if (Fight.P != me || me.down || Duel.Hold) { Wipe(); z.life = 0; return; }
            z.p = me.pos; Fiends(dt); Knots(dt); foreach (var q in purses) Pay(q); purses.RemoveAll(q => !q.f.Alive || q.d <= 0 && Fight.T > q.at + 3); lastHp = me.hp;
            if (!Busy) { z.life = 0; heart = null; }
        }
        static bool Busy { get { return fiends.Count > 0 || Fight.T < hideUntil || ties.Count > 0 || coins.Count > 0 || web != null || Fight.T < loanUntil || purses.Count > 0 || me.move != null; } }
        /// everything gone at once: a new fight, a new hero, the end of a round
        public static void Wipe() { Mind(Main); OwnWipe(); foreach (var f in fiends) f.body.Destroy(); fiends.Clear(); ties.Clear(); coins.Clear(); purses.Clear(); knownOrbs.Clear(); web = null; hideUntil = loanUntil = sicUntil = 0; sic = null; hideX = false; hideB = loanB = weakB = null; heart = null; }

        class Keeper : MonoBehaviour
        {
            static Keeper I; public static void Begin() { if (I) return; var g = new GameObject("Warlock ways"); DontDestroyOnLoad(g); I = g.AddComponent<Keeper>(); I.useGUILayout = false; /* HUD-LAY: nothing here is laid out by Unity: one pass less for every picture */ }
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { made.Clear(); saidFor = -9; worn.Clear(); chosen = null; lab = false; WarlockLook.Reset(); Wipe(); PetsAnew(); if (Application.isBatchMode) return;
#if UNITY_EDITOR
                Begin(); DevTree.Add(Cls, Skills_, "abelskills,abelpets", Lab, Picked);
#else
                if (Chosen.Count > 0 || WarlockLook.Any) Begin();
#endif
            }
            void LateUpdate()
            {
                WarlockLook.Keep();
                if ((fiends.Count > 0 || ties.Count > 0 || coins.Count > 0) && (heart == null || Fight.P != me || !Fight.Zones.Contains(heart))) Wipe(); var P = Fight.P; if (P == null) return; Known(); PetHand();
            }
            void OnGUI() { if (Event.current.type == EventType.Repaint && !Loading.Hides) PetSigns(); }
            void OnDestroy() { WarlockLook.Reset(); Wipe(); }
        }

#if UNITY_EDITOR
        // to try them out: the skills page and F8, see DevTree.cs
        static void Lab(bool on) { if (lab == on) return; lab = on; worn.Clear(); if (on) Known(); else Wipe(); }
        static void Picked(string move, bool on) { if (on) Chosen.Add(move); else Chosen.Remove(move); worn.Clear(); }
#endif
        /// puts a hero into a way. Skills in the middle of being cast are let go
        public static void Wear(Hero p, int way) { if (p == null || p.c.id != Cls) return; p.move = null; p.c = Class(way); Array.Clear(p.ready, 0, p.ready.Length); }

        // ---- somebody else casts: the little of it that others have to see to be able to answer. For Duel.Stroke and NetPlay, see plan.md. No sound but one, nothing that hurts, and not much light ----
        public static bool Seen(string m, Vector3 at, float yaw)
        {
            string o; if (!Allowed(m) || !Like.TryGetValue(m, out o)) return false; MoveD v; float t = DB.Moves.TryGetValue(m, out v) ? v.d * .42f : .4f; var hand = at + Dir(yaw, .6f) + Vector3.up * 1.3f; Fx.Add(t, k => Fx.Dot(hand, .15f + .35f * k, Fx.Hex, .3f + .5f * k));
            L(t, () =>
            {
                switch (m)
                {
                    case "wl1_2": Breath(at, yaw, 5.5f, 10); break; case "wl2_9": Rope(at, 8, 2); break;
                    case "wl1_9": case "wl2_6": case "wl1_10": case "wl1_6": Fx.Shock(at, 2.4f, Fx.Hex); break;
                    case "wl2_0": case "wl2_8": case "wl1_1": { var a = hand; Fx.Add(.35f, k => { var q = a + Dir(yaw, 13 * k); Fx.Strip(q - Dir(yaw, 1.4f), q, .02f, .07f, Fx.Hex, .1f, .9f); Fx.Dot(q, .18f, Fx.Hex, .9f); }); } break;
                    default: Fx.Burst(hand, 10, Fx.Hex, 3); break;
                }
                Sfx.Play("cast", .5f, 1, at);
            }); return true;
        }
    }
}
