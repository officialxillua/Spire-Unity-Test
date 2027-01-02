// Shared enemies outdoors (Felix, 30 December): the animals and goblins of the open land are the same for everybody who plays over the Spire server.
// One player's game runs the mind of an enemy as it always did (he LEADS it; as a rule the one it is after). The others have the same Foe object,
// so aiming, blows and bars are as ever, but its place, turn, state and blows come from the leader (FoeNet in NetFoesCore.cs). Whether a blow of the
// enemy hits MY hero is reckoned on my PC by the swing code as it is. The life is one, kept by the server; only the server lets it die.
// Alone, with the server off, on an older server, in caves and in the tower nothing here does anything: every hook below answers "as today".
// The lines in Foe.cs and Wild.cs that call in here are marked NET-FOES. Nothing else in the project knows this file.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [DefaultExecutionOrder(-60)] // before Game: what the others' enemies do is laid on before the fight is reckoned
    public class NetFoes : MonoBehaviour
    {
        class Tr
        {
            public Den den; public Foe f; public int id; public FoeDen d; public bool own, offered, any; public float hold, want, give; public int nr = -1; public readonly FoeShown s = new FoeShown();
            // as leader: which blow, the how-manieth, how fast
            public object blow; public float blowT; public int count; public Vector3 was; public float speed;
        }
        static readonly Dictionary<Foe, Tr> byFoe = new Dictionary<Foe, Tr>(); static readonly Dictionary<int, Tr> byId = new Dictionary<int, Tr>(); static readonly List<Den> shared = new List<Den>(); static readonly List<Tr> gone = new List<Tr>();
        static bool deaf, answered; static float helloAt; /* a server that does not answer the hello knows no enemies: it is not asked again on this line */ static FoeNet net; static NetRoom room;
        // in a cave: its dens have the numbers from 1024 on, 64 to a cave (caves 0 to 9; the great tower is each one's own maze and is not shared)
        public const int CaveBase = 1024, CaveEach = 64; static int cave = -1; static readonly List<Den> inCave = new List<Den>(); static readonly Dictionary<int, float> dead = new Dictionary<int, float>(); /* den number -> Time.time until which the server says it is dead */
        static int CaveNow { get { int n = Cave.On ? Cave.Number : -1; return n >= 0 && n < 10 ? n : -1; } }
        static Den DenOf(int id) { if (id >= 0 && id < CaveBase) return id < shared.Count ? shared[id] : null; int n = (id - CaveBase) / CaveEach, i = (id - CaveBase) % CaveEach; return n == cave && cave >= 0 && i < inCave.Count ? inCave[i] : null; } static readonly Queue<string> inbox = new Queue<string>(); static bool active; static float scan; static string[] blows; static readonly Dictionary<string, int> blowAt = new Dictionary<string, int>();
        /// a blow that another player struck is being laid on (Hurt runs quietly and takes the server's number); a death that pays nothing here
        public static bool Remote, NoPay; static float remoteDmg;
        /// for the corner of the screen and the tests: how many enemies are shared just now, and how many of them this game leads
        public static int Shared, Leading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Forget(); Remote = NoPay = false; room = null; net = null; inbox.Clear(); if (Application.isBatchMode) return; var g = new GameObject("Shared enemies"); DontDestroyOnLoad(g); g.AddComponent<NetFoes>(); }
        static void Forget() { byFoe.Clear(); byId.Clear(); shared.Clear(); inCave.Clear(); cave = -1; dead.Clear(); active = false; Shared = Leading = 0; }
        static void Heard(string m) { if (inbox.Count < 4000) inbox.Enqueue(m); }
        static Tr Of(Foe f) { Tr t; return f != null && byFoe.Count > 0 && byFoe.TryGetValue(f, out t) ? t : null; }
        static bool Shares(Tr t) { return t != null && t.d != null && t.d.answered && net != null && net.On; }

        // ---- what Foe.cs and Wild.cs ask (NET-FOES) ----
        /// somebody else's game runs its mind
        public static bool Led(Foe f) { var t = Of(f); return t != null && t.d != null && t.d.role == FoeRole.Follow; }
        /// its life is the server's: no death here before the server says so
        public static bool Holds(Foe f) { return Shares(Of(f)); }
        /// in Hurt, once the damage is reckoned: tells the server; for another player's blow gives the server's number instead
        public static float Hit(Foe f, float dmg, float yaw, float kb, float lift, bool big)
        {
            if (Remote) return remoteDmg; var t = Of(f); if (!Shares(t)) return dmg; net.Hit(t.d, dmg, yaw, kb, lift, big, NetRoom.Now); if (t.d.role == FoeRole.Follow) t.hold = Time.time + .45f; return dmg;
        }
        /// stun (seconds), slow (part, seconds), parried (near): what this hero does to an enemy another one leads goes to its leader
        public static void Did(Foe f, int kind, float a, float b) { if (Remote) return; var t = Of(f); if (!Shares(t) || t.d.role != FoeRole.Follow) return; net.Did(t.d, kind, Mathf.RoundToInt(kind == 2 ? a * 100 : kind == 1 ? a * 1000 : a), Mathf.RoundToInt(b * 1000)); t.hold = Time.time + Mathf.Clamp(kind == 1 ? a : kind == 3 ? 1 : 0, 0, 1.2f); }
        /// a blow of another player: small and quiet
        public static void Soft(Vector3 at) { Fx.Burst(at, 4, Fx.White, 2.5f, 3, .3f); Sfx.Play("mt_cloth_l", .25f, 1.1f, at); }
        /// a calm one noticed this hero: he would lead it
        public static void Want(Foe f) { var t = Of(f); if (Shares(t)) net.Want(t.d, NetRoom.Now); }
        /// a goblin led by somebody else: is it after somebody?
        public static bool Angry(Foe f, bool now)
        {
            var t = Of(f); if (t == null || !t.any) return now; bool he = (t.s.flags & 1) != 0; if (now == he) return he; if (!now) { Pops.Say(f.pos + Vector3.up * (f.d.s * 1.78f + .5f), "!", Pops.Bad); return true; }
            if (Time.time < t.hold) return true; if (t.want < Time.time - 1) { t.want = Time.time; t.hold = Time.time + 1; Want(f); return true; } return false; // this game made it angry (a blow, a call): it asks for the lead, and for a moment keeps it angry
        }
        /// an animal led by somebody else: its mood comes from the leader; the answer is how fast it goes
        public static float Walk(Animal f, bool notices)
        {
            var t = Of(f); if (t == null || !t.any) return 0; string he = (t.s.flags & 1) != 0 ? "hunt" : (t.s.flags & 2) != 0 ? "flee" : (t.s.flags & 4) != 0 ? "back" : "home", me = f.NetMode; bool calm = he == "home" || he == "back";
            if (calm && (notices || me == "hunt" || me == "flee")) { if (t.want < Time.time - 1) { t.want = Time.time; t.hold = Time.time + 1; Want(f); } if (Time.time < t.hold) return me == "hunt" || me == "flee" ? 0 : t.s.speed; }
            if (me != he && me != "dead") f.NetMode = he; return t.s.speed;
        }
        /// one of the camps led by somebody else, on his feet: his mood comes from the leader; the answer is how fast he goes
        public static float March(CampFoe f, bool notices)
        {
            var t = Of(f); if (t == null || !t.any) return 0; string he = (t.s.flags & 1) != 0 ? "hunt" : (t.s.flags & 4) != 0 ? "back" : "home", me = f.NetMode;
            if (he != "hunt" && (notices || me == "hunt")) { if (t.want < Time.time - 1) { t.want = Time.time; t.hold = Time.time + 1; Want(f); } if (Time.time < t.hold) return t.s.speed; }
            if (me != he && me != "dead") f.NetMode = he; return t.s.speed;
        }
        /// for the test of the camps: how many dens every game knows, and their mark
        public static void World(out int dens, out int mark) { List_(); dens = shared.Count; mark = Mark(); } public static int Number(Den d) { return shared.IndexOf(d); } public static bool Mine(Foe f) { var t = Of(f); return t != null && t.d != null && t.d.role == FoeRole.Lead; }
        /// a goblin led by somebody else, on its feet: the stride that fits how fast it goes
        public static float[] Step(Foe f, float dt) { var t = Of(f); float v = t != null ? t.s.speed : 0; if (v > .3f) return f.rig.Stride(f.d.stand, v / f.d.s, dt); var o = (float[])f.d.stand.Clone(); float b = Mathf.Sin(f.clock * 2.4f); o[4] += .025f * b; o[7] -= .015f * b; o[12] -= .02f * b; o[16] += .02f * b; o[0] -= .008f * (1 + b); return o; }

        /// PART: its number for all games and who leads it; -1: this game's own (BossParts.cs)
        public static int Where(Foe f, out int leader) { var t = Of(f); leader = 0; if (!Shares(t)) return -1; leader = t.d.leader; return t.id; } // PART

        // ---- once a picture ----
        void Update()
        {
            var play = NetPlay.I; var r = play ? play.Room : null; if (r != room) { if (room != null) room.Extra -= Heard; room = r; inbox.Clear(); Alone(); net = null; deaf = false; if (room != null) { var q = room; room.Extra += Heard; net = new FoeNet(s => q.Word(s)); } }
            if (room != null && room.State != NetState.On) deaf = false; if (net != null && net.Asked && !answered && Time.unscaledTime > helloAt + 6) deaf = true;
            bool can = room != null && !deaf && NetPlay.Served && room.State == NetState.On && Wild.On && (!Cave.On || CaveNow >= 0) && Game.Now == Mode.City && Fight.P != null && Wild.Dens.Count > 0;
            if (!can) { if (active || net != null && net.Asked) { if (room != null && room.State == NetState.On && net.On) foreach (var t in byFoe.Values) net.Release(t.d); Alone(); } inbox.Clear(); return; }
            if (!net.Asked) { List_(); net.Me = room.Me; net.Hello(shared.Count, Mark(), Wield.Stand(Fight.P)); active = true; scan = 0; answered = false; helloAt = Time.unscaledTime; } // WEAPON
            net.Me = room.Me; double now = NetRoom.Now; while (inbox.Count > 0) net.Hear(inbox.Dequeue(), now); while (net.Events.Count > 0) Take(net.Events.Dequeue());
            if (!net.On) return; scan -= Time.unscaledDeltaTime; if (scan <= 0) { scan = .2f; Scan(); }
            int n = 0, mine = 0; var P = Fight.P; foreach (var t in byFoe.Values)
            {
                var f = t.f; if (!Shares(t) || !f.Alive) continue; n++; f.hp = Mathf.Min(f.max, t.d.Life);
                if (t.d.role == FoeRole.Lead) { mine++; Say(t, now); if (P.down && Time.time > t.give) { t.give = Time.time + 1; net.Give(t.d); } }
                else if (net.At(t.d, now, t.s)) Show(t);
            }
            Shared = n; Leading = mine; net.Flush(now);
        }
        void OnDestroy() { if (room != null) room.Extra -= Heard; room = null; net = null; Forget(); }
        // every enemy is this game's own again, from where it stands (the line broke, the hero left the open land, the server went)
        static void Alone() { if (net != null) net.Lost(); foreach (var t in byFoe.Values) { Mind(t.f); t.d = null; } byFoe.Clear(); byId.Clear(); active = false; Shared = Leading = 0; }

        // the dens every game has, in the order every game has them; the ones a quest or a cave adds are each game's own
        static int camps = -1; static void List_() { shared.Clear(); var c = Cave.On ? Cave.NetFolk : null; foreach (var d in Wild.Dens) if (!d.extra && d.k != null && (c == null || !c.Contains(d))) shared.Add(d); foreach (var d in CampFoes.Dens()) if (shared.Count < CaveBase) shared.Add(d); camps = CampFoes.Stamp; /* then those who live in the camps. a cave's dens stand in Wild.Dens while one is in it: they are not the land's */ }
        static int Mark() { unchecked { uint h = 2166136261; Action<int> add = v => { h = (h ^ (uint)v) * 16777619; }; add(shared.Count); foreach (var d in shared) { foreach (char c in d.k.n) add(c); add(d.k.hp); add(Mathf.RoundToInt(d.c.x)); add(Mathf.RoundToInt(d.c.z)); } return (int)h; } }
        static void Blows_() { if (blows != null && blows.Length == DB.Blows.Count) return; blows = new List<string>(DB.Blows.Keys).ToArray(); Array.Sort(blows, string.CompareOrdinal); blowAt.Clear(); for (int i = 0; i < blows.Length; i++) blowAt[blows[i]] = i; }

        // who woke here, who is gone here
        static void Scan()
        {
            if (shared.Count == 0 || Wild.Dens.Count == 0 || !Wild.Dens.Contains(shared[0]) || camps != CampFoes.Stamp) { foreach (var t in byFoe.Values) net.Release(t.d); byFoe.Clear(); byId.Clear(); List_(); }
            int cn = CaveNow; if (cn != cave) { cave = cn; inCave.Clear(); if (cn >= 0) { var c = Cave.NetFolk; if (c != null) for (int i = 0; i < c.Count && i < CaveEach; i++) { inCave.Add(c[i]); float until; if (dead.TryGetValue(CaveBase + cn * CaveEach + i, out until) && until > Time.time && c[i].back < 1e8f && c[i].f == null) c[i].back = until; /* what fell for the others while one was elsewhere is dead here too */ } } }
            var list = cave >= 0 ? inCave : shared; int first = cave >= 0 ? CaveBase + cave * CaveEach : 0;
            gone.Clear(); foreach (var t in byFoe.Values) if (t.den.f != t.f || t.f.gone || !t.f.Alive) gone.Add(t); foreach (var t in gone) { net.Release(t.d); t.d = null; byFoe.Remove(t.f); byId.Remove(t.id); }
            for (int j = 0; j < list.Count; j++)
            {
                int i = first + j; var d = list[j]; var f = d.f; if (f == null || f.gone || !f.Alive || byFoe.ContainsKey(f)) continue; float gone_; if (dead.TryGetValue(i, out gone_) && gone_ > Time.time + 1 && f.hp >= f.max && !f.Hunting) { f.Remove(); Fight.Foes.Remove(f); if (Fight.Lock == f) Fight.Lock = null; d.f = null; d.back = gone_; continue; } /* it woke here before this game knew it is dead for all: away with it, unasked, so that the server does not take the asking for a wish to have it back */ var t = new Tr { den = d, f = f, id = i, was = f.pos }; byFoe[f] = t; byId[i] = t;
                bool fresh = f.hp >= f.max && !f.Hunting; t.offered = !fresh; t.d = net.Claim(i, Mathf.Max(1, Mathf.RoundToInt(f.max)), d.k.lv, Mathf.Max(5, Mathf.RoundToInt(Mathf.Min(d.k.res, 86400))), f.pos.x, f.pos.z, fresh ? 0 : Mathf.Max(1, Mathf.RoundToInt(f.hp)));
            }
        }

        // ---- this game leads it: how it stands, for the others ----
        static void Say(Tr t, double now)
        {
            var f = t.f; var an = f as Animal; float dt = Mathf.Max(.001f, Time.deltaTime); var step = f.pos - t.was; step.y = 0; t.was = f.pos; t.speed = Mathf.Lerp(t.speed, Mathf.Min(40, step.magnitude / dt), 1 - Mathf.Exp(-8 * dt));
            var s = new FoeState { x = Mathf.RoundToInt(f.pos.x * 100), z = Mathf.RoundToInt(f.pos.z * 100), yaw = Mathf.RoundToInt(NetSnap.Wrap(f.a) * 100), st = FoeNet.StateOf(f.st), t = Mathf.Clamp(Mathf.RoundToInt(f.t * 1000), 0, 60000) }; object blow = null;
            if (an != null) { var b = an.NetNow; blow = b; s.blow = b == null ? 0 : Mathf.Max(0, Array.IndexOf(an.K.at, b)); string m = an.NetMode; s.flags = m == "hunt" ? 1 : m == "flee" ? 2 : m == "back" ? 4 : 0; s.speed = Mathf.RoundToInt(Mathf.Clamp(an.NetSpeed, 0, 40) * 100); if (b == null && s.st >= 1 && s.st <= 3) s.st = 0; }
            else if (f is CampFoe) { var c = (CampFoe)f; blow = c.NetNow; s.blow = Mathf.Max(0, c.NetBlow); string m = c.NetMode; s.flags = m == "hunt" ? 1 : m == "back" ? 4 : 0; s.speed = Mathf.RoundToInt(t.speed * 100); s.h = Mathf.Clamp(Mathf.RoundToInt((blow != null ? c.NetFar : f.height) * 100), 0, 5000); if (blow != null) s.t = Mathf.Clamp(Mathf.RoundToInt(c.NetAt * 1000), 0, 60000); else if (s.st >= 1 && s.st <= 3) s.st = 0; }
            else { var b = f.atk ?? (f.st == "rec" ? f.after : null); blow = b; Blows_(); int i; s.blow = b != null && blowAt.TryGetValue(b.id, out i) ? Mathf.Min(i, 255) : 255; s.flags = (f.Hunting ? 1 : 0) | (f.rage ? 8 : 0); s.speed = Mathf.RoundToInt(t.speed * 100); s.h = Mathf.Clamp(Mathf.RoundToInt(f.height * 100), 0, 5000); if (b == null && s.st >= 1 && s.st <= 3) s.st = 0; }
            if (blow != null && (blow != t.blow || s.st == 1 && f.t < t.blowT - .05f)) t.count = (t.count + 1) % 100; t.blow = blow; t.blowT = s.st == 1 ? f.t : 99; s.nr = t.count; net.Put(t.d, s, now);
        }

        // ---- somebody else leads it: lay his state onto the Foe, before its Tick ----
        static void Show(Tr t)
        {
            var f = t.f; var s = t.s; var an = f as Animal; bool first = !t.any; t.any = true; f.pos.x = s.x; f.pos.z = s.z; if (first) { f.pos.y = Wild.Y(s.x, s.z); f.vel = Vector3.zero; t.nr = s.nr; } f.a = s.yaw; f.cool = 9; /* its own mind never strikes */ if (Time.time < t.hold) return;
            var camp = f as CampFoe; if (camp != null && s.st >= 1 && s.st <= 3) camp.NetFar = s.h; string me = f.st, he = FoeNet.States[s.st]; bool mine = me == "wind" || me == "swing" || me == "rec";
            if (s.st >= 1 && s.st <= 3)
            {
                if (s.nr == t.nr) return; t.nr = s.nr; if (s.st == 3) return; /* too late for this one */
                if (camp != null) camp.NetGo(s.blow, s.t, s.st == 1); else if (an != null) { if (s.blow < an.K.at.Length) { var b = an.K.at[s.blow]; an.Go(b.n); f.t = s.st == 1 ? Mathf.Min(s.t, b.w) : b.w; } }
                else { Blows_(); if (s.blow < blows.Length) { var b = DB.Blows[blows[s.blow]]; f.NetGo(blows[s.blow], s.st == 1 ? Mathf.Min(s.t, b.w * .95f) : b.w * .95f); } }
                return;
            }
            t.nr = s.nr; if (an == null && camp == null) { f.rage = (s.flags & 8) != 0; if (s.st == 6) { f.height = s.h; f.vel.y = 0; } }
            if (s.st == 0) { if (mine && f.t < 5) return; /* its blow runs out on this PC's own clock */ if (me != "move" && me != "die") { f.st = "move"; f.t = 0; } return; }
            if (he == "die" || he == "spawn") return; if (camp != null) { f.height = s.h; f.vel.y = 0; if ((he == "stun" || he == "hurt") && me != he && me != "die") camp.NetHurt(he); return; } if (me != he && me != "die") { f.st = he; f.t = s.t; f.dur = 99; /* until the leader says otherwise */ }
        }

        // ---- what the server says ----
        static void Take(FoeEvent e)
        {
            Tr t; byId.TryGetValue(e.den, out t); var d = DenOf(e.den); if ((e.kind == FoeEvent.Kill || e.kind == FoeEvent.Dead || e.kind == FoeEvent.No) && e.den >= 0) { if (e.ms > 0) { if (dead.Count > 5000) dead.Clear(); dead[e.den] = Time.time + e.ms / 1000f; } else dead.Remove(e.den); }
            switch (e.kind)
            {
                case FoeEvent.Ready: answered = true; if (e.a == 1) scan = 0; else Alone_(); break;
                case FoeEvent.Role: if (t != null && t.d != null && t.f.Alive) { if (t.d.role == FoeRole.Lead) { Mind(t.f); t.was = t.f.pos; t.speed = 0; t.blow = null; t.count = (t.nr + 1 + 100) % 100; } else { t.any = false; } } break;
                case FoeEvent.Hit:
                    if (t == null || !t.f.Alive) break; var f = t.f;
                    if (t.d != null && t.d.role == FoeRole.Lead) { Remote = true; remoteDmg = e.dmg; try { f.Hurt(e.dmg, e.a / 100f, e.b / 10f, e.c / 10f, e.d == 1); } finally { Remote = false; } }
                    else { f.flash = .13f; var an = f as Animal; var cf = f as CampFoe; float h = an != null ? an.K.h + .5f : cf != null ? cf.K.k.h + .35f : 1.9f + f.height; Pops.Say(f.pos + Vector3.up * h, e.dmg.ToString(), Pops.Plain); Soft(f.pos + Vector3.up * h * .6f); }
                    break;
                case FoeEvent.Kill:
                    if (t != null) { byFoe.Remove(t.f); byId.Remove(t.id); t.d = null; if (t.f.Alive && !t.f.gone) { NoPay = !e.pay; try { t.f.NetDie(); } finally { NoPay = false; } } }
                    if (d != null) d.back = Time.time + e.ms / 1000f; break;
                case FoeEvent.Dead: if (d != null && (t == null || !t.f.Alive)) d.back = e.ms <= 0 ? Mathf.Min(d.back, Time.time) : Time.time + e.ms / 1000f; break;
                case FoeEvent.No:
                    if (t == null) break; byId.Remove(t.id); t.d = null; t.own = true; /* it stays in byFoe so that it is not offered again; its mind and death are this game's own */
                    // dead for the others. Just woken and nobody looks: away with it. In a fight or in sight: it stays this game's own until it falls
                    if (!t.offered && !t.f.Hunting && d != null && d.f == t.f) { byFoe.Remove(t.f); t.f.Remove(); Fight.Foes.Remove(t.f); if (Fight.Lock == t.f) Fight.Lock = null; d.f = null; d.back = Time.time + e.ms / 1000f; }
                    break;
                case FoeEvent.Effect:
                    if (t == null || !t.f.Alive) break; Remote = true; try { if (e.a == 1) t.f.Stun(e.b / 1000f); else if (e.a == 2) t.f.Slow(e.b / 100f, e.c / 1000f); else t.f.Parried(e.b == 1); } finally { Remote = false; } break;
            }
        }
        // the server's world is another one (another release): this game keeps its enemies to itself, as today
        // its own mind takes it again: a state that waited for the leader runs out, and it may strike soon
        static void Mind(Foe f) { if (f == null || !f.Alive) return; if (f.dur > 50) f.dur = .4f; if (f.cool > 4) f.cool = UnityEngine.Random.Range(.4f, 1.2f); }
        static void Alone_() { foreach (var t in byFoe.Values) { Mind(t.f); t.d = null; } byFoe.Clear(); byId.Clear(); Shared = Leading = 0; }
    }
}
