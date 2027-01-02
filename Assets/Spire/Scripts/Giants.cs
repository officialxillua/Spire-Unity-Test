// Fishing with giants, in the game (Felix, 31 December; Owen: "Most fish are normal. Now and then somebody hooks one so big that other players have to help
// pull it in." and "big fish that will sometimes surface as a mini boss"). The rules, the numbers and the words are in GiantCore.cs, the look in GiantBody.cs,
// the fish on the bank in GiantFoe.cs. Fishing itself is as it was: Acts.cs calls in here at four places marked GIANT (the strike, the reeling, the body, the panel).
// The angler: at a strike it may be a giant (Struck). Then the line is held in time with the beats shown in the panel (E), not reeled.
// Everybody near: reads the call, walks up to the angler, E takes hold of the line, then the same beats.
// Alone: Old Wen comes over and takes hold too when he is near, as long as no player does. Since 1 January giants are only in the Broadmere, not in ponds and brooks (Owen), so that is hardly ever now.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Giants
    {
        const float Near = 60, Reach = 3.4f, Leash = 45; const int Wen = -1, StandIn = -2;
        static GiantHost host; static NetRoom room; static readonly Dictionary<int, GiantSeen> seen = new Dictionary<int, GiantSeen>(); static GiantSeen mine; static Vector3 spot, stood; static double joinAt, sayAt, lastPress = -99; static int lastHow, said = -1, tickBeat = -1; static bool wen, wenOut; static Vector3 wenHome; static float standHit;
        /// for the developer: the next strike is a giant of this step (-1: not), it comes up to fight (-1 by chance, 0 no, 1 yes), a stand-in pulls with me
#if UNITY_EDITOR
        /// a test pulls by itself, in time
        public static bool Bot; static int botN = -1;
#endif
        public static int NextStep = -1, NextBoss = -1; public static bool Stand;
        static double Now { get { return Time.timeAsDouble; } } static int Me { get { return room != null ? room.Me : 1; } } static int I(float v) { return Mathf.RoundToInt(v); }
        /// the angler holds a giant on his line
        public static bool Mine { get { return host != null && host.Phase == GiantPhase.Pull; } }
        /// this hero holds somebody else's line
        public static bool Helping { get { return mine != null && mine.Want && mine.Phase == GiantPhase.Pull; } }
        public static bool Pulling { get { return Mine || Helping; } }
        static bool Outdoors { get { return Wild.On && Game.Now == Mode.City && !Cave.On && !Inside.On && !Inn.In; } }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        static long Unix { get { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds; } }
        static string NameOf(int id) { NetPeer p; return room != null && room.Peers.TryGetValue(id, out p) && p.name != "" ? p.name : "Somebody"; }
        static bool Where(int id, out Vector3 at) { at = Vector3.zero; NetPeer q; if (room == null || !room.Peers.TryGetValue(id, out q) || q.last == null || q.last.place != 0 || (q.last.flags & 1024) != 0) return false; var w = NetPlay.I ? NetPlay.I.Where(id) : null; at = w ?? new Vector3(q.last.x, q.last.y, q.last.z); return true; }

        // ---- the book and the bag ----
        /// how many fish he has caught in his life (the giants not counted)
        static int Catches() { int n = 0; foreach (var f in Bag.Me.fi) if (GiantRules.KindOfKey(f.k) < 0) n += f.n; return n; }
        /// how many giants stand in the fish records: they are no kinds of the fish book
        public static int Known(BagS b) { int n = 0; if (b != null && b.fi != null) foreach (var f in b.fi) if (GiantRules.KindOfKey(f.k) >= 0) n++; return n; }
        static readonly Dictionary<string, ItemD> items = new Dictionary<string, ItemD>();
        /// the things that stand in no table: the trophy (its name says which fish, how long, which day) and the giant itself as the longest fish of the book. Null: not one of mine
        public static ItemD Item(string k)
        {
            if (k == null || k.Length < 4 || k[0] != 'g') return null; ItemD i; if (items.TryGetValue(k, out i)) return i; int kind, step, cm, day;
            if (GiantRules.ReadTrophy(k, out kind, out step, out cm, out day)) { var f = MD.Item(GiantRules.Kinds[kind].fish); i = new ItemD { k = k, n = GiantRules.TrophyName(kind, cm), t = GiantRules.TrophyText(kind, step, cm, day), kind = "trophy", v = 0, b = 0, r = Mathf.Min(4, step + 1), ic = f != null ? f.ic : 0 }; }
            else { kind = GiantRules.KindOfKey(k); if (kind < 0) return null; var K = GiantRules.Kinds[kind]; var f = MD.Item(K.fish); i = new ItemD { k = k, n = K.name, t = K.says, kind = "fish", v = 0, b = 0, r = 4, ic = f != null ? f.ic : 0 }; }
            if (items.Count < 400) items[k] = i; return i;
        }
        // what everybody gets who helped a fair part. hooked: it was on my line, so its length goes into my book
        static void Reward(int kind, int step, int cm, bool hooked, bool beaten)
        {
            if (!Menus.On || In.Robot) return; var K = GiantRules.Kinds[kind]; step = Mathf.Clamp(step, 0, GiantRules.Steps - 1); var f = MD.Item(K.fish); int n = GiantRules.Pieces[step] + (beaten ? 1 : 0);
            if (f != null) { int low = f.r, r = Mathf.Max(low, GiantRules.Rarity[step]); while (r > low && !Bag.Fits(FoodCore.Key(K.fish, r, low), n)) r--; Bag.Put(FoodCore.Key(K.fish, r, low), n, true); }
            if (step >= GiantRules.TrophyFrom) { var d = DateTime.Now; if (Bag.Put(GiantRules.Trophy(kind, step, cm, d.Year % 100 * 10000 + d.Month * 100 + d.Day), 1, true) < 1) Bag.Tell("No room in the bag for the trophy"); }
            Bag.Learn("fish", GiantRules.Points[step]); if (Fight.P != null) Fight.P.GainXp(GiantRules.Xp[step]);
            if (hooked) { var r = Bag.Fish(K.key); if (r == null) { r = new FishS { k = K.key }; Bag.Me.fi = Bag.Add(Bag.Me.fi, r); } r.n++; r.cm = Mathf.Max(r.cm, cm); }
            Bag.Save(); Sfx.Play("level", .4f, .9f);
        }

        // ---- the strike (Acts.cs, Angler.Press): is it a giant? ----
        public static bool Struck(string water, Vector3 at)
        {
            if (host != null || mine != null || !Outdoors || Fight.P == null) return false; int kind = GiantRules.Pick(water, UnityEngine.Random.value); if (kind < 0) return false; bool forced = NextStep >= 0;
            if (!forced)
            {
                int c = Catches(), was = PlayerPrefs.GetInt("giant.catches", -1000); long when; long.TryParse(PlayerPrefs.GetString("giant.when", "0"), out when); if (was > c) was = -1000; /* another hero */
                if (!GiantRules.Hooks(c, c - was, Unix - when, Bag.LifeLevel(Bag.Life("fish")), UnityEngine.Random.value)) return false; foreach (var s in seen.Values) if (!s.Over) return false; /* one at a time where people fish together */
                PlayerPrefs.SetInt("giant.catches", c); PlayerPrefs.SetString("giant.when", Unix.ToString()); PlayerPrefs.Save();
            }
            int step = forced ? NextStep : GiantRules.Step(UnityEngine.Random.value); bool boss = forced && NextBoss >= 0 ? NextBoss == 1 : GiantRules.Boss(step, UnityEngine.Random.value); NextStep = -1;
            host = new GiantHost(GiantHost.Start(Unix), kind, step, boss, UnityEngine.Random.Range(1, 2000000), Me, Now) { X = I(at.x * 100), Z = I(at.z * 100), Y = I(at.y * 100) }; spot = at; stood = Fight.P.pos; wen = false; said = -1; sayAt = 0; tickBeat = -1; lastHow = 0; standHit = 0;
            host.Ended += HostEnded; host.Rose += HostRose; host.Struck += HostStrikes; if (Stand) host.Ghost(StandIn, .85, Now);
            Hud.Note("Something huge is on your line! Pull in time (" + In.Name(Act.Use) + ")", 4); Sfx.Play("strap", .8f, .6f); Sfx.Play("splash", .6f, .7f, at); return true;
        }
        static void HostRose()
        {
            var P = Fight.P; var to = spot - P.pos; to.y = 0; float D = to.magnitude; if (D > .1f) to /= D; else to = P.Fwd; var bank = P.pos + to * Mathf.Min(2.4f, D * .4f); /* at the angler's feet, where everybody can stand */ host.Bx = I(bank.x * 100); host.Bz = I(bank.z * 100); host.Byaw = I(Mathf.Atan2(-to.x, -to.z) * 100);
            GiantFilm.Show(host.Kind, host.Cm, GiantRules.Kinds[host.Kind].name, "It comes up to fight", spot); Angler.GiantOver(2, null); Hud.Note(GiantRules.Kinds[host.Kind].name + " comes up to fight!", 3.2f); Sfx.Play("splash", .9f, .6f, bank);
        }
        static readonly List<Vector3> aims = new List<Vector3>();
        // a blow begins: at whom? Somebody near the bank, mostly the nearest
        static void HostStrikes()
        {
            var bank = new Vector3(host.Bx / 100f, 0, host.Bz / 100f); aims.Clear(); var P = Fight.P; if (P != null && !P.down && Flat(P.pos, bank) < 16) aims.Add(P.pos); if (room != null) foreach (var q in room.Peers.Values) { Vector3 he; if (aims.Count < 12 && q.last != null && q.last.hp > 0 && Where(q.id, out he) && Flat(he, bank) < 16) aims.Add(he); }
            if (aims.Count == 0) { host.AtkYaw = host.Byaw / 100f; return; } var to = aims[UnityEngine.Random.Range(0, aims.Count)] - bank; host.AtkYaw = Mathf.Atan2(to.x, to.z);
        }
        static void HostEnded()
        {
            string s = GiantRules.Why(host.Why); var K = GiantRules.Kinds[host.Kind]; bool pull = Angler.On; wen = false; float film_ = host.Why == 0 && pull && GiantFilm.Show(host.Kind, host.Cm, K.name, "You pulled it out. " + host.Cm + " cm", spot) ? GiantFilm.Long : 0; /* he pulls it out of the water: a short scene */
            if (host.Why <= 1) { Reward(host.Kind, host.Step, host.Cm, true, host.Why == 1); s = K.name + ", " + host.Cm + " cm. " + s; if (pull) Angler.GiantOver(1, null); } else if (pull) Angler.GiantOver(0, null);
            Hud.Note(s, 3.6f + film_); if (host.Why > 1) Sfx.Play("cork", .6f, .7f);
        }

        // ---- reeling (Acts.cs, Angler.Run): the line is not reeled, it is held ----
        public static void Reel(out float ten, out float dst, out bool pull, out bool hold)
        {
            double t = host.T(Now); double off; int n = GiantRules.Nearest(host.Kind, t, out off); bool run = GiantRules.BeatKind(host.Kind, host.Seed, n) == GiantRules.Run && Math.Abs(off) < .6;
            dst = (float)host.Line; pull = run || host.Last < 0 && t - GiantRules.ReckonAt(host.Kind, host.Seed, Math.Max(0, host.Beat - 1)) < .7; hold = Now - lastPress < .55 && lastHow == 1 || host.Mine.Holding; ten = Mathf.Clamp(.45f + (pull ? .3f : 0) + (hold ? .12f : 0), 0, .95f);
        }
        /// what the hands of a helper do: the pose of reeling, as the angler has it
        public static bool Body(Hero me, float dt, out float[] p, out float rate)
        {
            p = pose; rate = 16; Array.Clear(p, 0, p.Length); float T = Time.time; bool h = Now - lastPress < .55 && lastHow == 1 || mine != null && mine.Mine != null && mine.Mine.Holding; lean = Mathf.Lerp(lean, h ? 1 : 0, 1 - Mathf.Exp(-10 * dt));
            p[4] = -.10f - .20f * lean; p[5] = .05f * Mathf.Sin(T * 2.2f); p[7] = .02f; p[10] = -.95f - .40f * lean; p[11] = .16f; p[12] = -.12f; p[13] = -1.20f; p[14] = -1.00f - .34f * lean; p[15] = -.42f; p[16] = .12f; p[17] = -1.22f;
            float bn = .42f + .10f * lean; p[18] = -.18f - bn * .55f; p[21] = bn * 1.1f; p[22] = .16f - bn * .55f; p[25] = bn * 1.1f + .05f; p[20] = me.female ? -.05f : -.13f; p[24] = me.female ? .05f : .13f; p[26] = 1.45f;
            if (mine != null) { var w = new Vector3(mine.W.x / 100f, 0, mine.W.z / 100f); float a = Mathf.Atan2(w.x - me.pos.x, w.z - me.pos.z); me.a += Mathf.DeltaAngle(me.a * Mathf.Rad2Deg, a * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-8 * dt)); } return true;
        }
        static readonly float[] pose = new float[29]; static float lean;
        /// he lets go of somebody's line (he walked, was hit, did something else)
        public static void LetGo() { if (mine != null) mine.Take(false); mine = null; }

        // ---- every picture out of doors, before the fight is reckoned (Acts.cs, Angler.Tick): the keys, and the offer to take hold ----
        static Spot offer; static GiantSeen offered;
        public static void Early(float dt)
        {
            var P = Fight.P; if (P == null || !Outdoors) return; bool press = (In.Down(Act.Use) || In.FireDown) && !Hud.Open, down = (In.Held(Act.Use) || In.Fire) && !Hud.Open;
            if (wenOut && !(wen && host != null && host.Phase == GiantPhase.Pull)) { var w0 = Wild.Wen; if (w0 == null) wenOut = false; else { w0.Follow(wenHome, dt, .15f); if (Flat(w0.p, wenHome) < .5f) { wenOut = false; w0.sp = 0; } } } /* Old Wen walks back to his place */
            if (host != null && host.Phase == GiantPhase.Pull)
            {
                if (!Angler.On || P.down) { host.Drop(Now); return; } double t = host.T(Now);
#if UNITY_EDITOR
                if (Bot) { double o_; int n_ = GiantRules.Nearest(host.Kind, t, out o_), k_ = GiantRules.BeatKind(host.Kind, host.Seed, n_); press = k_ != GiantRules.Run && botN != n_ && o_ > -.04 && o_ < .3; if (press) botN = n_; down = k_ == GiantRules.Hold && o_ > -.04 && o_ < 1.05; }
#endif
                if (press) Pressed(host.Mine.Press(t)); host.Mine.Held(t, down); Beats(host.Kind, host.Seed, t);
                // alone at Clover pond: Old Wen comes over and takes hold
                var w = Wild.Wen; int others = host.Holding - 1 - (wen ? 1 : 0) - (jerry ? 1 : 0) /* JERRY: half a helper does not keep Old Wen away */; if (!wen && others == 0 && w != null && t > 4 && Flat(w.p, P.pos) < 34) { wen = true; if (!wenOut) { wenOut = true; wenHome = w.p; } host.Ghost(Wen, .8, Now); Hud.Note("Old Wen comes running and takes hold of your line", 3); } else if (wen && others > 0) { wen = false; host.GhostOff(Wen); }
                if (wen && w != null) { w.Follow(P.pos - P.Fwd * .9f, dt, .5f); if (w.sp < .15f) w.Face(spot, dt, 6); } return;
            }
            if (mine != null)
            {
                if (mine.Phase != GiantPhase.Pull || !seen.ContainsKey(mine.Host)) { mine = null; return; } if (P.down || !P.peace) { LetGo(); return; } Wild.Here = null; double t = mine.T(Now);
                if (Now - joinAt > 3 && !mine.Holds) { Hud.Note("No room at the line", 2); LetGo(); return; } if (Now - joinAt > .25 && mine.Holds) { if (press) Pressed(mine.Mine.Press(t)); mine.Mine.Held(t, down); } Beats(mine.W.kind, mine.W.seed, t); return;
            }
            // somebody near holds a giant: walk up, take hold
            if (host != null || Acts.On || Steed.Riding || P.down || P.height > 0 || Hud.Open || Wild.Here != null && !Wild.Here.say.StartsWith("Trade")) return; GiantSeen best = null; float bd = Reach; Vector3 bp = Vector3.zero;
            foreach (var s in seen.Values) { Vector3 he; if (s.Phase != GiantPhase.Pull || !Where(s.Host, out he)) continue; float d = Flat(he, P.pos); if (d < bd) { bd = d; best = s; bp = he; } }
            if (best == null) return; if (offer == null) offer = new Spot { r = Reach + .4f, go = Take }; offered = best; offer.p = bp; offer.say = "Take hold of the line"; Wild.Here = offer;
        }
        static void Take()
        {
            var P = Fight.P; var s = offered; if (s == null || P == null || s.Phase != GiantPhase.Pull || host != null) return; Acts.Stop(); Folk.Sitting = null; P.drawn = false; P.peace = true; P.velocity = Vector3.zero; mine = s; s.Me = Me; s.Take(true); joinAt = Now; lastHow = 0; tickBeat = -1; Sfx.Play("strap", .6f, .8f);
        }
        static void Pressed(int how) { lastHow = how; lastPress = Now; if (how == 1 || how == 5) Sfx.Play("strap", .45f, 1.1f); else if (how == 2) Sfx.Play("cork", .4f, .8f); }
        // a quiet tick at every beat, so that one can pull by ear
        static void Beats(int kind, int seed, double t) { double off; int n = GiantRules.Nearest(kind, t, out off); if (off >= 0 && n != tickBeat && t >= GiantRules.Lead - .01) { tickBeat = n; int k = GiantRules.BeatKind(kind, seed, n); if (k != GiantRules.Run) Sfx.Play("tick", .5f, k == GiantRules.Hold ? .6f : .8f); } }

        /// JERRY: he takes hold of my line, or lets go. skill: how many of the beats he pulls at (Old Wen .8). A player who wants the last place gets it
        public static void JerryHolds(bool on, double skill) { if (host == null || host.Phase != GiantPhase.Pull) { jerry = false; return; } bool may = on && host.Holding < GiantRules.MostHands + (jerry ? 0 : -1); if (may == jerry) return; jerry = may; if (may) host.Ghost(Jerry_, skill, Now); else host.GhostOff(Jerry_); } static bool jerry; const int Jerry_ = -3;
        // ---- the words ----
        static void Told(NetPeer q, string m)
        {
            if (GiantPullWord.Is(m)) { if (host != null) host.Hear(q.id, m, Now); return; } if (!GiantWord.Is(m)) return; GiantWord w; if (!GiantWord.Read(m, out w) || Fight.P == null || !Outdoors) return;
            var at = new Vector3(w.x / 100f, w.y / 100f, w.z / 100f); Vector3 he; if (Flat(at, Fight.P.pos) > Near + 30 || !Where(q.id, out he) || Flat(he, at) > Leash + 15) return;
            GiantSeen s; if (!seen.TryGetValue(q.id, out s)) { if (seen.Count >= 3 || w.phase >= 4) return; seen[q.id] = s = new GiantSeen(q.id); } int was = s.W.nr; var before = s.Phase; s.Me = Me; if (!s.Hear(w, Now)) return;
            var K = GiantRules.Kinds[w.kind];
            if (w.nr != was && w.phase == 1) { Hud.Note(NameOf(q.id) + " has hooked something huge at " + K.water + "! Help pull: walk up, " + In.Name(Act.Use), 5); Sfx.Play("splash", .5f, .7f, at); }
            else if (s.Phase != before) { if (s.Phase == GiantPhase.Rises) Hud.Note(K.name + " comes up to fight!", 3.2f); else if (s.Over && (s == mine || Flat(at, Fight.P.pos) < Near)) Hud.Note(w.phase == 4 ? K.name + ", " + w.cm + " cm. " + GiantRules.Why(w.why) : GiantRules.Why(w.why), 3.6f); }
        }
        static void Left(NetPeer q) { if (host != null) host.Left(q.id); GiantSeen s; if (seen.TryGetValue(q.id, out s)) { if (mine == s) { Hud.Note(GiantRules.Why(4), 3); mine = null; } seen.Remove(q.id); } }
        static void Bind(NetRoom r) { if (room != null) { room.Told -= Told; room.Left -= Left; } if (host != null && room != null) host.Drop(Now); seen.Clear(); mine = null; room = r; if (room != null) { room.Told += Told; room.Left += Left; } }

        // ---- every picture, after everybody has moved ----
        static readonly List<int> gone = new List<int>();
        static void Late(float dt)
        {
            var r = NetPlay.Live; if (r != room) Bind(r); var P = Fight.P; double now = Now;
            if (host != null)
            {
                bool there = P != null && Outdoors && Flat(P.pos, stood) < Leash; if (!host.Over && !there) host.Drop(now);
                if (host.Phase == GiantPhase.Bank && Stand) { standHit += host.Max * .025f * dt; if (standHit >= 1) { int d = (int)standHit; standHit -= d; host.Hit(d, now); } }
                host.Tick(now);
                if (room != null && P != null) { int sig = (int)host.Phase * 1000000 + host.Holding * 100000 + host.Atk * 1000 + host.Beat % 1000; bool news = sig / 1000 != said / 1000; if (news || sig != said && now > sayAt - GiantRules.Every + .45 || now >= sayAt) { said = sig; sayAt = now + GiantRules.Every; string m = host.Word(now); int n = 0; foreach (var q in room.Peers.Values) { Vector3 he; if (n < 12 && Where(q.id, out he) && Flat(he, stood) < Near) { n++; SeenWords.Tell(room, q.id, m, news); } } } }
                if (host.Over && now - host.Since > GiantRules.EndFor) host = null;
            }
            gone.Clear(); foreach (var e in seen)
            {
                var s = e.Value; if (s.Silent(now) || !Outdoors) { gone.Add(e.Key); continue; } s.Me = Me;
                if (s.MyShare && !s.Paid) { s.Paid = true; Reward(s.W.kind, s.W.step, s.W.cm, false, s.W.why == 1); }
                if (room != null) { bool news; string m = s.Say(now, out news); if (m != null) SeenWords.Tell(room, s.Host, m, news); }
            }
            foreach (int id in gone) { if (mine != null && mine.Host == id) { if (!mine.Over) Hud.Note(GiantRules.Why(4), 3); mine = null; } seen.Remove(id); }
            if (room != null) SeenWords.Pump(room); Draw(dt);
        }

        // ---- what one sees: the fish of every fight near ----
        class Show { public GiantBody body; public GiantFoe foe; public bool on; public int beat = -1, nr; public float endT; }
        static readonly Dictionary<int, Show> shows = new Dictionary<int, Show>(); static readonly List<int> drop = new List<int>();
        static void Draw(float dt)
        {
            foreach (var s in shows.Values) s.on = false; var P = Fight.P;
            if (host != null && P != null) One(0, host.Nr, host.Kind, host.Step, host.Phase, (float)host.Line, spot, host.Phase == GiantPhase.Pull ? P.pos : stood, host.T(Now), host.Seed, new Vector3(host.Bx / 100f, 0, host.Bz / 100f), host.Byaw / 100f, (float)(Now - host.Since), host.Hp, host.Max, host.Atk, host.AtkKind, (float)(Now - host.AtkAt), (float)host.AtkYaw, host.Why, host.Cm, dt);
            foreach (var e in seen) { var s = e.Value; var w = s.W; if (w.nr == 0) continue; Vector3 he; var at = new Vector3(w.x / 100f, w.y / 100f, w.z / 100f); if (!Where(s.Host, out he)) he = at + Vector3.forward * 6; One(e.Key, w.nr, w.kind, w.step, s.Phase, w.line / 1000f, at, he, s.T(Now), w.seed, new Vector3(w.bx / 100f, 0, w.bz / 100f), w.byaw / 100f, s.Over ? (float)(Now - s.EndAt) : -1, w.hp, w.max, s.AtkSeen, w.akind, (float)(Now - s.AtkAt), w.ayaw / 100f, w.why, w.cm, dt); }
            drop.Clear(); foreach (var e in shows) { var s = e.Value; if (s.foe != null && !s.foe.gone && !Fight.Foes.Contains(s.foe)) s.foe.Remove(); /* the open land was left: its enemies are cleared away */ if (!s.on) { End(s); drop.Add(e.Key); } } foreach (int k in drop) shows.Remove(k);
        }
        static void End(Show s) { if (s.foe != null) { if (!s.foe.gone) s.foe.Remove(); Fight.Foes.Remove(s.foe); s.foe = null; s.body = null; } if (s.body != null) s.body.Destroy(); s.body = null; }
        static void One(int key, int nr, int kind, int step, GiantPhase ph, float line, Vector3 at, Vector3 shore, double t, int seed, Vector3 bank, float byaw, float age, int hp, int max, int atk, int akind, float atkAge, float ayaw, int why, int cm, float dt)
        {
            Show s; if (!shows.TryGetValue(key, out s)) shows[key] = s = new Show(); if (s.nr != nr) { End(s); s.nr = nr; s.beat = -1; s.endT = 0; } s.on = true; var me = Fight.P;
            if (Cine.Is("giant")) { if (s.body != null) s.body.Place(at + Vector3.down * (s.body.High * 2 + 1), s.body.Yaw, 0, 0); return; } /* the scene has a fish of its own (GiantFilm.cs) */ if (s.body == null) { if (ph != GiantPhase.Pull && ph != GiantPhase.Rises && ph != GiantPhase.Bank) return; s.body = new GiantBody(kind, cm > 0 ? cm : GiantRules.Cm(step, .5)); var to = shore - at; to.y = 0; s.body.Place(at + Vector3.down * s.body.High, Mathf.Atan2(to.z, -to.x), 0, 0); }
            if (ph == GiantPhase.Pull)
            {
                double off; int n = GiantRules.Nearest(kind, t, out off); int k = GiantRules.BeatKind(kind, seed, n); bool surge = k == GiantRules.Run ? Math.Abs(off) < .7 : off > -.2 && off < .5; s.body.Swim(at, shore, line, surge, dt);
                if (off >= 0 && n != s.beat && t >= GiantRules.Lead - .01) { s.beat = n; s.body.Swell(at, k == GiantRules.Run ? 1.4f : 1); if (me != null && Flat(me.pos, at) < 30) Sfx.Play("drip", .5f, .7f, at); }
                // the line from every helper's hands to the angler's
                if (key != 0 && mine != null && mine.Host == key && mine.Holds && me != null && me.rig != null && me.rig.b != null) Cord(me.rig.b[11].position, shore + Vector3.up * 1.15f);
                return;
            }
            bool up = ph == GiantPhase.Rises || ph == GiantPhase.Bank || s.foe != null;
            if (up)
            {
                if (s.foe == null) { s.foe = new GiantFoe(s.body, kind, step, bank, byaw, at.y); if (key == 0) s.foe.harm = d => { if (host != null) host.Hit(d, Now); }; else { int who = key; s.foe.harm = d => { GiantSeen q; if (seen.TryGetValue(who, out q) && q.Mine != null) q.Mine.Dmg += d; }; } Fight.Foes.Add(s.foe); }
                int mode = ph == GiantPhase.Rises ? 0 : ph == GiantPhase.Bank ? 1 : ph == GiantPhase.Landed ? 2 : 3; s.foe.Sync(mode, Mathf.Max(0, age), hp, max, atk, akind, atkAge, ayaw);
                if (mode == 3 && age > 2.8f || mode == 2 && age > GiantRules.EndFor - .5f) { s.on = false; } return;
            }
            // over while it was still in the water: hauled onto the bank, or down and away
            s.endT += dt; if (ph == GiantPhase.Landed) { float k = Mathf.Clamp01(s.endT / 1.2f); var to = shore - at; to.y = 0; var p = Vector3.Lerp(s.body.Pos, shore - to.normalized * 2.2f + Vector3.up * (s.body.Wide * .45f - shore.y + Mathf.Max(Wild.Y(shore.x, shore.z), at.y)), 1 - Mathf.Exp(-3 * dt)); s.body.Place(p, s.body.Yaw, 0, 85 * k); } else s.body.Sink(at.y, Mathf.Clamp01(s.endT / 2), dt);
        }
        static void Cord(Vector3 a, Vector3 b) { Fx.Strip(a, b, .006f, .006f, new Color(.96f, .94f, .88f), .9f, .9f, false); }

        // ---- the panel (Acts.cs, Menus.Fishing_, and for a helper MenusCraft.cs): what to do, and how it stands ----
        public static bool Panel(out int kind, out int step, out int seed, out double t, out float line, out int hands, out int how, out float since, out bool holding)
        {
            kind = step = seed = hands = how = 0; t = 0; line = 0; since = 99; holding = false;
            if (Mine) { kind = host.Kind; step = host.Step; seed = host.Seed; t = host.T(Now); line = (float)host.Line; hands = host.Holding; holding = host.Mine.Holding; }
            else if (Helping) { kind = mine.W.kind; step = mine.W.step; seed = mine.W.seed; t = mine.T(Now); line = mine.W.line / 1000f; hands = (mine.W.hands != null ? mine.W.hands.Length : 0) + 1; holding = mine.Mine != null && mine.Mine.Holding; if (!mine.Holds) how = -1; }
            else return false; if (how == 0) how = lastHow; since = (float)(Now - lastPress); return true;
        }

        [DefaultExecutionOrder(219)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { host = null; room = null; mine = null; seen.Clear(); shows.Clear(); items.Clear(); offer = null; GiantBody.Reset(); NextStep = -1; NextBoss = -1; Stand = false; if (Application.isBatchMode) return; var g = new GameObject("Giants of the lakes"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            void LateUpdate() { if (Game.I == null || Game.I.hero == null) { if (host != null || seen.Count > 0 || shows.Count > 0) { host = null; seen.Clear(); mine = null; foreach (var s in shows.Values) End(s); shows.Clear(); } return; } Late(Mathf.Min(Time.deltaTime, .05f)); }
            void OnDestroy() { if (room != null) { room.Told -= Told; room.Left -= Left; } room = null; }
        }
    }

    public static partial class Menus
    {
        static int giantStep = -1, giantHands = -1; static string giantLine = "";
        static readonly string[] GiantHow = { "", "In time!", "It ran, you pulled. Let it run", "Out of time", "Let go too soon", "Hold on…" };
        /// the panel of the giant, in the place of the angler's. False: there is none just now
        static bool GiantPanel_()
        {
            int kind, step, seed, hands, how; double t; float line, since; bool holding; if (win != SpireTest.Win.None || !Giants.Panel(out kind, out step, out seed, out t, out line, out hands, out how, out since, out holding)) return false;
            float w = 620, x = Cx - w / 2, y = H - 208, bx = x + 30, bw = w - 60; Mx.Plate(x, y, w, 118, .93f); var K = GiantRules.Kinds[kind]; double off; int n = GiantRules.Nearest(kind, t + GiantRules.BeatLen(kind) * .5 - GiantRules.Window, out off); int k = GiantRules.BeatKind(kind, seed, n); double to = GiantRules.BeatAt(kind, n) - t;
            string say = how < 0 ? "Taking hold…" : since < .9f && how > 0 ? GiantHow[how] : holding ? "Hold on…" : k == GiantRules.Run ? "It darts off. Let it run!" : to > .5 ? (t < GiantRules.Lead ? "Something huge. Get ready" : k == GiantRules.Hold ? "Ready to haul…" : "Ready…") : k == GiantRules.Hold ? "Haul and hold!" : "Heave!";
            Mx.Text(bx, y + 10, w - 250, 34, say, 24, since < .9f && how == 1 ? Mx.Mint : k == GiantRules.Run || since < .9f && how > 1 ? Mx.Gold : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (step != giantStep || hands != giantHands) { giantStep = step; giantHands = hands; giantLine = "A " + GiantRules.StepName[step] + " one: takes " + GiantRules.People[step] + ". " + hands + " at the line"; } /* made once, not in every picture */ Mx.Text(x + w - 330, y + 10, 300, 34, giantLine, 15, Mx.Soft, TextAnchor.MiddleRight);
            Mx.Bar(bx, y + 52, bw, 12, 1 - line, Mx.Mint);
            // the beats come from the right to the mark
            float ty = y + 76, mark = bx + bw * .16f, per = bw * .84f / 4.2f, win_ = (float)GiantRules.Window * per; Mx.Nine("bar", bx - 2, ty, bw + 4, 24, 24, 8, Color.white); Mx.Box(mark - win_, ty + 4, win_ * 2, 16, new Color(.35f, .85f, .75f, .45f), 6);
            int first = Mathf.Max(0, (int)Math.Floor((t - GiantRules.Lead - .6) / GiantRules.BeatLen(kind))); for (int i = first; i < first + 5; i++)
            {
                float px = mark + (float)(GiantRules.BeatAt(kind, i) - t) * per; if (px < bx - 4 || px > bx + bw - 8) continue; int q = GiantRules.BeatKind(kind, seed, i);
                if (q == GiantRules.Run) Mx.Box(px - 12, ty + 4, 24, 16, new Color(1, .35f, .35f, .7f), 6); else { if (q == GiantRules.Hold) Mx.Box(px, ty + 8, Mathf.Min((float)GiantRules.HoldFor * per, bx + bw - px), 8, new Color(1, .82f, .35f, .55f), 4); Mx.Img("pip", px - 12, ty, 24, 24, Mx.Gold); }
            }
            Mx.KeyCap(x + w - 64, y + 84, "E", 28); return true;
        }
        /// for a helper, who has no line of his own out (called from the panel of the crafts, MenusCraft.cs)
        static void GiantHud_() { if (Angler.On || !Giants.Helping || win != SpireTest.Win.None) return; if (Put("fish")) { GiantPanel_(); Off(); } }
    }

    public static partial class Hud
    {
        /// developer menu, page Pets: "The next fish is a giant", and a stand-in who helps
        static void DevGiant(float X, ref float y, float ww)
        {
#if UNITY_EDITOR
            int s = Giants.NextStep, b = Giants.NextBoss; int q = Row(X, ref y, ww, new[] { s < 0 ? "The next fish is a giant" : "The next fish: a " + GiantRules.StepName[s] + " giant", b < 0 ? "It comes up to fight: by chance" : b == 1 ? "It comes up to fight: yes" : "It comes up to fight: no", Giants.Stand ? "A stand-in helps: yes" : "A stand-in helps: no" }, s >= 0 ? 0 : -1, 3);
            if (q == 0) Giants.NextStep = s + 1 >= GiantRules.Steps ? -1 : s + 1; else if (q == 1) Giants.NextBoss = b == 1 ? -1 : b + 1; else if (q == 2) Giants.Stand = !Giants.Stand;
#endif
        }
    }
}
