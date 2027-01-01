// The Enchantress's little fox (hn1_10). By Abel. One ability: a tap sends it where she aims, a tap calls it back.
// It has no numbers of its own for healing and help: where it shines, her own Sanctuary (hk1) opens round it, with the upgrades she has, and whoever stands in it has her Swift grace (hT7).
// Both are asked of Skills.cs every time, so whatever is changed there is changed here.
// Fair: its light lasts ten seconds and needs fourteen to come back. Where its circle and her own Sanctuary overlap, only a fifth of its healing is added.
// Friends: her abilities reach nobody but herself in the game as it is. The fox tells the others where it is; a game that knows it shows it and heals its own hero in the circle.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;

namespace SpireTest
{
    public static class LittleFox
    {
        public const string Cls = "healer", Move = "hn1_10", File = "abelfox"; const string Circle_ = "hk1", Grace = "hT7", Borrows = "hT4";
        const float Shines = 10, Needs = 14, Both = .2f, Far = 15;

        // ---- the ability and its switch ----
        [Serializable] class OneA { public bool on; public string move; } [Serializable] class ListA { public OneA[] abilities; }
        static bool on, read, lab; public static bool Allowed { get { if (!read) { read = true; var t = Resources.Load<TextAsset>("SpireData/" + File); var l = t ? JsonUtility.FromJson<ListA>(t.text) : null; on = l != null && l.abilities != null && Array.Exists(l.abilities, a => a.move == Move && a.on); } return on || lab; } }
        static SkillD skill;
        /// ready to be put into a tree, its eleventh place
        public static SkillD Skill { get { return skill ?? (skill = new SkillD { name = "Little fox", move = Move, cost = 22, cd = 3, lv = 9, hits = new HitD[0], desc = "Send your fox where you aim, or to a friend. Your Sanctuary opens round it and moves with it, and whoever stands inside runs like your Swift grace. Its light lasts 10 seconds. Again: it comes back and gathers new light.", mods = new[] { new ModD { n = "Bright tails", t = "Its light lasts 50% longer.", L = 1.5f }, new ModD { n = "Wide fan", t = "Reaches 30% further.", R = 1.3f }, new ModD { n = "Quick nap", t = "Its light comes back twice as fast.", x = 1 } } }); } }
        public static void Known()
        {
            if (!Allowed) return; DB.Load(); MoveD o; if (!DB.Moves.ContainsKey(Move) && DB.Moves.TryGetValue(Borrows, out o)) DB.Moves[Move] = new MoveD { id = Move, d = o.d, c = o.c, inv = o.inv, mv = o.mv, spin = o.spin, col = o.col, heavy = o.heavy, hits = new HitD[0], k = o.k };
            var b = Blows.Of(Cls); Blows.Move m; if (b != null && !b.moves.ContainsKey(Move) && b.moves.TryGetValue(Borrows, out m)) b.moves[Move] = m;
        }

        // ---- the fox ----
        enum Do { Side, Spot, Friend, Her } static FoxBody body; static Hero me; static Zone heart, circle; static Do task; static int friend = -1; static Vector3 p, spot; static float a, v, was, light = 1, last_ = 1, back = Needs, glow; static bool shines; static float heal, speed = 1, force = 1, reach; static bool mends; static Buff buff;
        public static bool Out { get { return body != null; } } public static bool Sent { get { return task != Do.Side; } } public static float Light { get { return light; } } public static bool Shining { get { return shines; } }
        static float Flat(Vector3 q, Vector3 r) { q.y = r.y = 0; return (q - r).magnitude; }
        static Vector3 On(Vector3 q) { q.y = Wild.On ? Wild.Y(q.x, q.z) : me != null ? me.pos.y : 0; return q; }
        // it is hers when the ability is learned and lies on a key
        static bool Hers(Hero h)
        {
#if UNITY_EDITOR
            if (DevSummon.Fox && h != null && h.c.id == Cls) return true; // dev mode, page Pets
#endif
            if (h == null || h.c.id != Cls || !Allowed) return false; int i = Array.FindIndex(h.c.skills, s => s.move == Move); return i >= 0 && i < h.own.Length && h.own[i] >= 0 && Array.IndexOf(h.slots, i) >= 0; }

        /// called by the hook of WarlockWays in Skills.Events
        public static bool Events(Hero h, string m, Ev into)
        {
            if (m != Move) return false; if (!Allowed) return true; Foe f; var at = h.Aim(out f, Far); int who = Friend(at); bool gone = Sent && Out; var x = Fight.cx;
            into.Add(new KeyValuePair<float, Action>(.14f, () => { if (!gone) return; Come(); Fx.Burst(h.Chest, 8, Fx.Gold, 2); Sfx.Play("heal", .3f, 1.5f); if (x != null && x.s != null) { h.energy = Mathf.Min(100, h.energy + x.s.cost * x.C / h.Pool); int i = Array.IndexOf(h.c.skills, x.s); if (i >= 0) h.ready[i] = Fight.T + .5f; } }));
            into.Add(new KeyValuePair<float, Action>(.4f, () => { if (!gone) Send(h, at, who, x); })); return true;
        }
        static void Send(Hero h, Vector3 at, int who, Cast x)
        {
            if (!Tend() || body == null) { Hud.Note("Your fox cannot come here", 1.2f); return; } last_ = x != null ? x.L : 1; back = x != null && x.x ? Needs / 2 : Needs; wide = x != null ? x.R : 1; friend = who; spot = On(h.Inside(at)); task = who >= 0 ? Do.Friend : Flat(at, h.pos) < 2 ? Do.Her : Do.Spot; Sfx.Play("heal", .4f, 1.3f); var s = spot; if (task == Do.Spot) Fx.Add(.5f, k => Fx.Ring(s + Vector3.up * .07f, 1.2f * (1 - k), 1.2f * (1 - k) + .1f, Fx.Gold, .9f, .9f)); if (light < .3f) Hud.Note("It still gathers light", 1.2f);
        }
        static float wide = 1;
        /// back to her side
        public static void Come() { task = Do.Side; friend = -1; Dark(); }

        // ---- the light: her own Sanctuary, opened where the fox is ----
        static Cast As(Hero h, string move) { for (int i = 0; i < h.c.skills.Length && i < h.own.Length; i++) if (h.c.skills[i].move == move && h.own[i] >= 0) return Grades.Echo(h.CastOf(i)) /* MASTERY */; var c = Array.Find(DB.Classes, q => q.id == Cls); var s = Array.Find(c.skills, q => q.move == move); return new Cast { s = s }; }
        // what one of her abilities would do if she stood here. Her health, her strength and what she wears stay as they were
        static void Ask(Hero h, string move, Action look)
        {
            var at = h.pos; float hp = h.hp, en = h.energy, re = h.regenT, wa = h.ward, sl = h.slowUntil; var b = new List<Buff>(h.buffs); h.pos = p; try { Fight.In(As(h, move), () => { foreach (var e in Skills.Events(h, move).ToArray()) e.Value(); }); look(); } finally { h.pos = at; h.hp = hp; h.energy = en; h.regenT = re; h.ward = wa; h.slowUntil = sl; h.buffs.Clear(); h.buffs.AddRange(b); }
        }
        static void Shine(Hero h)
        {
            int n = Fight.Zones.Count; Zone z = null; heal = 0; Ask(h, Circle_, () => { if (Fight.Zones.Count > n) z = Fight.Zones[Fight.Zones.Count - 1]; if (z != null && z.fn != null) { h.hp = 50; h.down = false; z.n = 2; z.fn(z); heal = Mathf.Max(0, h.hp - 50); z.n = 0; } });
            if (z == null) { shines = false; task = Do.Side; Hud.Note("There is no Sanctuary to carry", 1.2f); return; }
            var old = new HashSet<Buff>(h.buffs); float had = h.regenT; speed = force = 1; mends = false; Ask(h, Grace, () => { foreach (var b in h.buffs) if (!old.Contains(b)) { speed *= b.S; force *= b.D; } mends = h.regenT > Mathf.Max(had, Fight.T); });
            z.r *= wide; z.life = 1e9f; z.p = p; var does = z.fn; z.fn = q => { float hp = h.hp; does(q); float got = h.hp - hp; if (got > 0 && Hallowed(h, q)) h.hp = hp + got * Both; }; circle = z; reach = z.r; shines = true; cap = Shines * last_ * z.cx.L; Fx.Shock(p, z.r, Fx.Gold, .5f); Sfx.Play("holy", .5f, 1.4f, p);
        }
        static float cap = Shines;
        static void Dark() { shines = false; if (circle != null) { circle.life = Mathf.Min(circle.life, circle.t + .35f); circle.fn = null; circle = null; } }
        /// does she stand in a Sanctuary of her own already
        static bool Hallowed(Hero h, Zone but) { foreach (var z in Fight.Zones) if (z != but && z != circle && z.fn != null && z.cx != null && z.cx.s != null && z.cx.s.move == Circle_ && (h.pos - z.p).magnitude < z.r) return true; return false; }
        // Swift grace for as long as one is inside, and never twice
        static void Bless(Hero h, float S, float D, bool mend) { if (h.down || h.buffs.Exists(b => b.key == "grace")) return; if (buff == null || !h.buffs.Contains(buff)) { buff = new Buff { key = "fox" }; h.buffs.Add(buff); } buff.S = S; buff.D = D; buff.until = Fight.T + .3f; if (mend) h.regenT = Mathf.Max(h.regenT, Fight.T + .3f); }

        // ---- being there ----
        static bool Tend()
        {
            var h = Fight.P; if (!Hers(h) || !WarlockWays.CanBe(h)) { if (body != null) Away(); return false; } if (body != null && me == h && heart != null && Fight.Zones.Contains(heart)) return true;
            bool same = me == h; Away(); me = h; if (!same) light = 1; p = On(h.Inside(h.pos - h.Fwd * 1.1f + new Vector3(h.Fwd.z, 0, -h.Fwd.x) * .7f)); a = h.a; was = Fight.T; body = new FoxBody(); heart = new Zone { p = p, life = 1e9f, quiet = true, c = Fx.Gold, fn = Beat }; Fight.Zones.Add(heart); Fx.Burst(p + Vector3.up * .3f, 12, Fx.Gold, 2, -2); return true;
        }
        static void Away() { Dark(); if (heart != null) { heart.life = 0; heart.fn = null; } heart = null; if (body != null) { Fx.Burst(p + Vector3.up * .3f, 8, Fx.Gold, 2, -2); body.Destroy(); body = null; } task = Do.Side; friend = -1; buff = null; }
        static void Beat(Zone z)
        {
            if (z != heart) { z.life = 0; return; } float dt = Fight.T - was; was = Fight.T; if (dt <= 0) return; dt = Mathf.Min(dt, .2f); var h = me; if (Fight.P != h || h.down || Duel.Hold) { Away(); return; } z.p = p;
            Vector3 goal, w; bool side = false; if (task == Do.Friend) { if (Place(friend, out w) && Flat(w, h.pos) < 40) goal = w + (Flat(p, w) > .1f ? (p - w).normalized : h.Fwd) * .9f; else { Come(); goal = h.pos; } } else goal = spot;
            if (task == Do.Spot && Flat(spot, h.pos) > 40) Come(); if (task == Do.Side || task == Do.Her) { side = true; goal = h.pos - h.Fwd * .7f + new Vector3(h.Fwd.z, 0, -h.Fwd.x) * 1.0f; if (Flat(p, h.pos) > 24) { p = On(h.Inside(goal)); Fx.Burst(p + Vector3.up * .3f, 8, Fx.Gold, 2, -2); } }
            var d = goal - p; d.y = 0; float D = d.magnitude, stop = side ? .35f : .12f, was_ = v; v = 0; if (D > (was_ > 0 ? stop : stop + .5f)) { v = Mathf.Min((side ? Mathf.Max(4.5f, h.speed) : 7.5f) * Mathf.Min(2, 1 + Mathf.Max(0, D - 2.5f) * .2f), D / Mathf.Max(dt, .001f)); p += d / D * v * dt; a += Mathf.DeltaAngle(a * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-11 * dt)); }
            Game.I.Keep(ref p); p = On(p); if (Fight.T > stuckT) { if (task == Do.Spot && D > .8f && Flat(p, stuckP) < .3f) spot = p; stuckP = p; stuckT = Fight.T + 1; }
            // the light burns while it is out, and comes back while it rests
            bool there = task == Do.Spot ? D < 1.2f : task == Do.Friend || task == Do.Her; if (circle != null && !Fight.Zones.Contains(circle)) { circle = null; shines = false; } if (shines) { light -= dt / cap; circle.p = p; if (light <= 0) { light = 0; Dark(); Sfx.Play("heal", .25f, .8f, p); } } else { light = Mathf.Min(1, light + dt / back); if (there && light >= .3f) Shine(h); }
            if (shines && (h.pos - p).magnitude < reach) Bless(h, speed, force, mends);
            if (shines) for (int i = 0; i < 9; i++) { float g = i * .698f + Fight.T * .35f; if (i / 9f > light) break; Fx.Dot(p + new Vector3(Mathf.Sin(g) * reach, .22f + .06f * Mathf.Sin(Fight.T * 2 + i), Mathf.Cos(g) * reach), .13f, Petal(i), .95f); }
            glow = Mathf.MoveTowards(glow, shines ? 1 : 0, dt * 3); var to = h.pos - p; float look = Mathf.Clamp(Mathf.DeltaAngle(a * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) / 90, -1, 1); body.Set(p, a, v, look, glow, dt);
        }
        static float stuckT; static Vector3 stuckP; static readonly Color[] petal = { new Color(1, .62f, .70f), new Color(1, .70f, .56f), new Color(1, .82f, .48f), new Color(.95f, .90f, .54f), new Color(.75f, .90f, .56f), new Color(.56f, .88f, .74f), new Color(.58f, .82f, .94f), new Color(.70f, .71f, .96f), new Color(.89f, .65f, .92f) }; static Color Petal(int i) { return petal[i % 9]; }

        // ---- the others. Only in the city and on the island does one see each other, so only there ----
        class Other { public NetPeer peer; public FoxBody body; public Vector3 p, to; public float a, yaw, r, heal, S, D, heard, glow; public bool lit, mend; } static readonly Dictionary<int, Other> others = new Dictionary<int, Other>(); static NetRoom room; static float sendAt, healAt; static Vector3 sentP; static bool sentLit;
        static bool Meets { get { return Game.Now == Mode.City && !Cave.On; } } // NET-IN: indoors too; who is seen there is InsideSeen's to say
        static bool Place(int id, out Vector3 at) { at = Vector3.zero; NetPeer q; if (!Meets || room == null || !room.Peers.TryGetValue(id, out q) || q.last == null || q.last.place != 0 || (q.last.flags & 1024) != 0 || !InsideSeen.Shows(q) /* NET-IN */) return false; at = new Vector3(q.last.x, q.last.y, q.last.z); return true; }
        static int Friend(Vector3 at) { int b = -1; float bd = 2.2f; if (room != null) foreach (var id in room.Peers.Keys) { Vector3 w; if (!Place(id, out w)) continue; float d = Flat(w, at); var e = w + Vector3.up * 1.1f - Cam.Eye; float u = Vector3.Dot(e, Cam.Look); if (u > 1 && u < 26 && me != null && Flat(w, me.pos) < Far + 3) d = Mathf.Min(d, (e - Cam.Look * u).magnitude * 1.8f); if (d < bd) { bd = d; b = id; } } return b; }
        static int I(float x) { return Mathf.RoundToInt(x); }
        static void Net()
        {
            var r = NetPlay.Live; if (r != room) { if (room != null) room.Told -= Told; room = r; if (room != null) room.Told += Told; foreach (var o in others.Values) o.body.Destroy(); others.Clear(); } if (room == null) return; float T = Time.unscaledTime;
            if (body != null && Meets && T > sendAt) { bool lastLit = sentLit; bool moves = Flat(p, sentP) > .4f || shines != sentLit; sendAt = T + (moves ? .34f : 1); sentP = p; sentLit = shines; string s = "fox|" + I(p.x * 10) + "|" + I(p.z * 10) + "|" + I(a * 100) + "|" + (shines ? 1 : 0) + "|" + I(reach * 10) + "|" + I(heal * 10) + "|" + I(speed * 100) + "|" + I(force * 100) + "|" + (mends ? 1 : 0); int n = 0; foreach (var id in room.Peers.Keys) { Vector3 w; if (n < 12 && Place(id, out w) && Flat(w, p) < 45) { n++; SeenWords.Tell(room, id, s, shines != lastLit); /* NET-WORDS: one budget for all such words (SeenWords.cs) */ } } }
            var h = Fight.P; Other best = null; List<int> gone = null; foreach (var q in others) { var o = q.Value; if (T > o.heard + 4.5f /* NET-WORDS: was 2.6 */ || !Meets) { (gone = gone ?? new List<int>()).Add(q.Key); continue; } float dt = Mathf.Min(Time.deltaTime, .05f); var was_ = o.p; o.p = Flat(o.p, o.to) > 8 ? o.to : Vector3.Lerp(o.p, o.to, 1 - Mathf.Exp(-5 * dt)); o.p.y = Wild.On ? Wild.Y(o.p.x, o.p.z) : 0; o.a += Mathf.DeltaAngle(o.a * Mathf.Rad2Deg, o.yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-8 * dt)); o.glow = Mathf.MoveTowards(o.glow, o.lit ? 1 : 0, dt * 3); o.body.Set(o.p, o.a, dt > 0 ? Flat(o.p, was_) / dt : 0, 0, o.glow, dt); if (o.glow > 0) { var g = o.p + Vector3.up * .06f; Fx.Ring(g, 0, o.r, Fx.Gold, .05f * o.glow, .28f * o.glow); Fx.Ring(g, o.r - .1f, o.r, Fx.Gold, .7f * o.glow, .9f * o.glow); } if (o.lit && h != null && !h.down && Flat(h.pos, o.p) < o.r && Mathf.Abs(h.pos.y - o.p.y) < 3 && (best == null || o.heal > best.heal)) best = o; }
            if (gone != null) foreach (int id in gone) { others[id].body.Destroy(); others.Remove(id); }
            // of several foxes only the best counts, and beside a circle of one's own only a fifth
            if (best != null) { bool own = shines && (h.pos - p).magnitude < reach || Hallowed(h, null); if (!own) Bless(h, best.S, best.D, best.mend); if (Fight.T > healAt || Fight.T < healAt - 1) { healAt = Fight.T + .5f; h.HealQuiet(best.heal * (own ? Both : 1)); } }
        }
        static void Told(NetPeer q, string m)
        {
            if (m == null || !m.StartsWith("fox|") || q.cls != Cls || !Awake || !Meets) return; var s = m.Split('|'); if (s.Length != 10) return; var n = new int[10]; for (int i = 1; i < 10; i++) if (!int.TryParse(s[i], out n[i])) return; Func<int, int, int, int> C = (i, lo, hi) => Mathf.Clamp(n[i], lo, hi);
            // near its mistress, or it is not hers. And nobody gives more than her abilities can
            Vector3 her; var at = new Vector3(C(1, -20000, 20000) / 10f, 0, C(2, -20000, 20000) / 10f); if (!Place(q.id, out her) || Flat(her, at) > 60) return; Other o; if (!others.TryGetValue(q.id, out o)) { if (others.Count > 11) return; others[q.id] = o = new Other { peer = q, body = new FoxBody(), p = at }; }
            o.to = at; o.yaw = C(3, -700, 700) / 100f; o.lit = n[4] == 1; o.r = C(5, 0, 80) / 10f; o.heal = C(6, 0, 40) / 10f; o.S = C(7, 100, 140) / 100f; o.D = C(8, 100, 120) / 100f; o.mend = n[9] == 1; o.heard = Time.unscaledTime;
        }
        // does this game know the fox at all: where it is switched off, another's fox does nothing here either
#if UNITY_EDITOR
        static bool Awake { get { return true; } }
#else
        static bool Awake { get { return Allowed; } }
#endif

        // ---- a small sign over the key bar: how much light it has ----
        static void Sign()
        {
            var h = Fight.P; if (body == null || h == null || !Menus.Mine || Hud.Open || MapView.Open || Menus.win != Win.None || Cam.Watch != null || Game.NoHud || Dev.NoText) return; Menus.HudScale(); if (!Menus.PutIn("petsign")) { GUI.matrix = Matrix4x4.identity; return; } /* HUD-LAY */ float s = 42, x = Mx.W / 2 - 530 - s - 10, y = Mx.H - 88; Mx.Img("disc", x, y, s, s, Color.white); if (shines) Mx.Img("glow", x - 16, y - 16, s + 32, s + 32, Mx.Of(Mx.Gold, .8f)); Mx.Sign(Sent ? "flask" : "paw", x + 9, y + 9, s - 18, shines ? Mx.Gold : Mx.Soft); Mx.Bar(x + 2, y + s + 5, s - 4, 5, light, shines ? Mx.Gold : Mx.Mint); Menus.PutOut(); /* HUD-LAY */ Mx.Click = false; Mx.A = 1; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity;
        }
        /// its picture on the keys
        static Texture2D pic; public static Texture2D Picture(string move) { if (move != Move) return null; if (pic) return pic; var a = Resources.Load<TextAsset>("SpireMenus/abelfox"); if (!a) return null; pic = new Texture2D(2, 2, TextureFormat.RGBA32, true, Mx.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; pic.LoadImage(a.bytes, true); return pic; }

        [DefaultExecutionOrder(200)]
        class Keeper : MonoBehaviour
        {
            static Keeper I; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
            static void Boot()
            {
                Away(); me = null; light = 1; read = lab = false; skill = null; room = null; others.Clear(); healAt = sendAt = stuckT = 0; if (Application.isBatchMode) return;
#if UNITY_EDITOR
                DevTree.Add(Cls, way => way == 0 ? new[] { Skill } : null, File, b => { if (lab != b) { lab = b; if (!b && !Allowed) Away(); } }, (m, b) => { if (m == Move) { read = true; on = b; } }, Picture);
#else
                if (!Allowed) return;
#endif
                if (I) return; var g = new GameObject("Little fox keeper"); DontDestroyOnLoad(g); I = g.AddComponent<Keeper>(); I.useGUILayout = false; /* HUD-LAY: one pass less for every picture */
            }
            void LateUpdate() { Known(); if (Fight.P != null && !In.Robot) Tend(); Net(); }
            void OnGUI() { if (Event.current.type == EventType.Repaint && !Loading.Hides) Sign(); }
            void OnDestroy() { if (room != null) room.Told -= Told; room = null; Away(); foreach (var o in others.Values) o.body.Destroy(); others.Clear(); }
        }
    }
}
