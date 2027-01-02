// Players fighting players in the open land (Owen, 31 December; built by Anton): a switch in the book, "Fight other players", off to begin with and kept per character.
// Whoever has it on can MARK another who has it on (look at him, press the key, G unless changed): the marked one is told at once who it is, and only three seconds after that
// do the marker's blows count; the marked one may strike back at once. Without a mark nobody is hurt. The Spire server keeps switch, levels, marks and life and decides
// everything (NetPvpServer.cs); this file asks, shows and lays the answers onto the hero. The rules and numbers are PvpRule (PvpCore.cs), the words PvpNet (PvpNetCore.cs).
// Without the server (alone, from player to player, an older server) none of it exists and the page in the book says so in one line.
// A marked player is a Foe of its own kind in Fight.Foes for as long as he can be hurt: so aiming, blows, areas and bars are as ever, and nothing else can be hit.
// A price on your head (Owen; Anton, 31 December) hangs on this file where a line is marked PRICE: the sign at a name, the list in the book, paying and being paid.
// Called from: NetPlay.cs (the sign at a name, the banner; marked NET-PVP), MenusPages.cs (the page), DevMenu.cs (the stand-in), Boxes.cs (the key is taken). Marked PVP there.
using System;
using System.Collections.Generic;
using UnityEngine;
using SpireRules;

namespace SpireTest
{
    /// another player as something the hero's blows can land on. His figure is NetPlay's; his life is the server's
    public class PvpFoe : Foe
    {
        public readonly NetPeer peer; Vector3 set; bool placed; float pullX, pullZ, pullAt; public bool seen;
        public PvpFoe(NetPeer p) { peer = p; name = p.name; type = "grunt"; d = new KindD { s = 1, r = .42f, hp = 100, sp = 5 }; r = d.r; hp = max = 100; st = "move"; paid = () => { }; }
        public override bool Hunting { get { return true; } }
        public override void Remove() { gone = true; }
        public override void Stun(float s) { if (Hittable) Pvp.Effect(peer.id, 1, s, 0); }
        public override void Break() { Stun(1); }
        public override void Slow(float by, float s) { if (Hittable) Pvp.Effect(peer.id, 2, by, s); }
        public override void Parried(bool near) { Stun(near ? 1.2f : .7f); }
        public override bool Hurt(float dmg, float yaw, float kb, float lift, bool big)
        {
            if (!Hittable || !(dmg > 0)) return false; Pvp.Hit(peer.id, dmg, yaw, kb, lift, big); flash = .13f; var at = pos - new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * .3f + Vector3.up * (1.1f + height); Fx.Hit(at, yaw, big, Fight.P != null ? Fight.P.col : Fx.White); Sfx.Hit(big, at, type, false); return true;
        }
        public override void Tick(float dt)
        {
            t += dt; flash -= dt; var N = NetPlay.I; var w = N ? N.Where(peer.id) : null; rig = N ? N.RigOf(peer.id) : null; seen = w != null && rig != null; if (!seen) { placed = false; return; }
            // what an ability did to where he stands (a pull, a shove) is asked of the server; where he stands is his own game's to say
            if (placed) { float mx = pos.x - set.x, mz = pos.z - set.z; if (mx * mx + mz * mz > .01f) { pullX += mx; pullZ += mz; } if ((pullX * pullX + pullZ * pullZ > .25f) && Time.time > pullAt) { pullAt = Time.time + .35f; Pvp.Effect(peer.id, 3, pullX, pullZ); pullX = pullZ = 0; } }
            pos = w.Value; set = pos; placed = true; height = 0; var s = peer.last; if (s != null) { a = s.yaw; hp = Mathf.Clamp(Pvp.LifeOf(peer.id, s.hp), 1, 100); }
        }
    }

    [DefaultExecutionOrder(-58)] // before the fight is reckoned
    public class Pvp : MonoBehaviour
    {
        static PvpNet net; static NetRoom bound, live; static int lastMe; static readonly Dictionary<int, PvpFoe> foes = new Dictionary<int, PvpFoe>(); static readonly List<int> drop = new List<int>();
        static bool wasSafe = true, capture; static float aimAt, warnAt; static int aimed, lifeOf, lifeIs; static float lifeAt; static string hint = "", hintKey = ""; static Hero keptFor; static bool want;
        /// the marker of this hero that the banner shows, and since when; whom this hero marked
        public static int By, ByLevel, ByNr; public static float ByAt = -99;
        /// what happened between players, as this game hears it (kind: PvpRule.Ev..., by, on, why). "A price on your head" is to be built on this and on the server's own (NetPvpServer.cs, Write)
        public static event Action<int, int, int, int> Happened;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { net = null; bound = live = null; foes.Clear(); wasSafe = true; capture = false; aimed = 0; By = 0; ByAt = -99; keptFor = null; key = 0; hint = ""; if (Application.isBatchMode) return; var g = new GameObject("Players fighting players"); DontDestroyOnLoad(g); g.AddComponent<Pvp>(); }

        // ---- the switch, kept per character on this PC; the key ----
        static string Where(Hero h) { return Who.P + "spire.unity." + Wield.One(h.c.id) + ".pvp"; } // WEAPON
        public static bool Want { get { return want; } set { want = value; var h = Game.I ? Game.I.hero : null; if (h != null && !In.Robot) { PlayerPrefs.SetInt(Where(h), value ? 1 : 0); PlayerPrefs.Save(); } } }
        static int key; public static int Key { get { if (key == 0) { key = In.KeyOf(PlayerPrefs.GetString("spire.pvp.key", "G")); if (key == 0) key = In.KeyOf("G"); } return key; } }
        static string keyName; static int keyNamed; public static string KeyName { get { if (keyNamed != Key) { keyNamed = Key; keyName = In.KeyText(Key); } return keyName; } }
        /// is fighting between players to be had on this line at all?
        public static bool Has { get { return net != null && net.Has; } }
        public static int State { get { return Has ? net.State : 0; } }
        public static PvpNet Net { get { return net; } }

        // ---- what the foes say ----
        public static void Hit(int id, float dmg, float yaw, float kb, float lift, bool big) { if (Has) net.Hit(id, dmg, yaw, kb, lift, big); }
        public static void Effect(int id, int kind, float a, float b) { if (Has) net.Effect(id, kind, a, b); }
        /// the life to show over somebody: what the server said after the last blow, until his own game has caught up
        public static float LifeOf(int id, float his) { return id == lifeOf && Time.time < lifeAt ? Mathf.Min(his, lifeIs) : his; }

        // ---- for NetPlay's names: 0 nothing, 1 has the switch on, 2 can be fought (red), 3 marked by me, 4 has marked me ----
        /// JERRY: the level of another player as far as the server tells it, 0: not known
        public static int LevelOf(int id) { PvpOther o; return net != null && net.Others.TryGetValue(id, out o) ? o.level : 0; }
        public static int Sign(int id) { PvpOther o; if (net == null || !net.Has || !net.Open || net.Others.Count == 0 || !net.Others.TryGetValue(id, out o)) return 0; return o.Mine ? 3 : o.MarksMe ? 4 : o.Red && net.State != 0 && !Friend(id) ? 2 : o.On ? 1 : 0; }
        static bool Friend(int id) { return Friends.Is(id) || TwoUp.Rides(id); }
        // ---- PRICE: what the server is told every four seconds (the hero's marks; who of the room is a friend or rides along), and what the names show ----
        static int PurseNow() { return Game.I != null && Game.I.hero != null ? Bag.Me.m : 0; }
        static void KinNow(List<int> l) { if (live != null) foreach (var p in live.Peers.Values) if (l.Count < 16 && Friend(p.id)) l.Add(p.id); }
        // what was taken and given today stays on this PC, so that leaving and coming back does not start the day anew
        static void CapRead() { var q = PlayerPrefs.GetString(Who.P + "spire.price.day", "").Split('|'); int d, g, p; if (q.Length == 3 && int.TryParse(q[0], out d) && int.TryParse(q[1], out g) && int.TryParse(q[2], out p) && g >= 0 && p >= 0) { net.CapDay = d; net.CapGot = g; net.CapPaid = p; } }
        static void CapKeep() { if (net == null || In.Robot) return; PlayerPrefs.SetString(Who.P + "spire.price.day", net.CapDay + "|" + net.CapGot + "|" + net.CapPaid); PlayerPrefs.Save(); }
        /// the step of the price on somebody's head, 0: none. Only where players fight
        public static int Price(int id) { return net != null && net.Has && net.Open ? net.StepOf(id) : 0; }
        /// the one call for a deed that is not a fight: this hero robbed a townsman of so much. Nothing in the game calls it yet
        public static void Robbed(int worth) { if (net != null) net.Robbed(worth); }

        void Update()
        {
            var r = NetPlay.Live; var G = Game.I; var P = G ? G.hero : null;
            if (r != live) { live = r; if (r != null) { if (r != bound) { if (bound != null) bound.Versus -= Heard; bound = r; r.Versus += Heard; net = new PvpNet(r.Word) { Purse = PurseNow, Kin = KinNow /* PRICE */ }; CapRead(); lastMe = 0; } net.Begin(r.Knows, r.Me == lastMe, r.Me); lastMe = r.Me; } else { if (net != null) net.Lost(); Clear(); } }
            if (P == null) { if (foes.Count > 0) Clear(); return; }
            if (P != keptFor) { keptFor = P; want = !In.Robot && PlayerPrefs.GetInt(Where(P), 0) == 1; wasSafe = true; }
            if (capture) Capture();
            if (net == null || live == null || !net.Has) { if (foes.Count > 0) Clear(); return; }
            net.Want = want; net.Level = Wield.Stand(P); net.Tick(NetRoom.Now); // WEAPON
            while (net.Notes.Count > 0) Take(net.Notes.Dequeue(), P);
            if (net.Mark != markWas) { if (net.Mark != 0) Event(PvpRule.EvMark, live.Me, net.Mark, 0, P); markWas = net.Mark; }
            if (net.Cut >= 0) { if (!P.down && P.hp > net.Cut) P.hp = Mathf.Max(1, net.Cut); net.Cut = -1; }
            if (!net.Open || net.State == 0 && net.Others.Count == 0) { if (foes.Count > 0) Clear(); wasSafe = true; hint = ""; By = 0; return; } // on a floor where nobody fights nothing of it is shown
            // leaving safe ground with the switch on
            bool city = Game.Now == Mode.City; int place = Game.Now == Mode.Spire ? 1 : Game.Now == Mode.Duel ? 11 : 0, flags = (city || place != 0 ? 0 : PvpRule.Elsewhere) | InsideSeen.Bit; bool safe = PvpRule.SafeGround(PvpRule.FloorToday, place, flags, Mathf.RoundToInt(P.pos.x * 100), Mathf.RoundToInt(P.pos.z * 100));
            if (safe != wasSafe) { wasSafe = safe; if (!safe && net.State != 0 && !Loading.On) Hud.Note(PvpRule.Marks ? "Open ground. Players can mark you here" : "Open ground. Players can attack you here", 2.6f); }
            Foes(P, safe); Aim(P, safe);
        }
        static void Heard(string m) { if (net != null) net.Heard(m, NetRoom.Now); }
        static void Clear() { foreach (var f in foes.Values) { f.Remove(); Fight.Foes.Remove(f); if (Fight.Lock == f) Fight.Lock = null; } foes.Clear(); aimed = 0; hint = ""; By = 0; }
        void OnDestroy() { if (bound != null) bound.Versus -= Heard; bound = live = null; }

        // whoever can be hurt just now stands among the hero's foes; nobody else does
        static void Foes(Hero P, bool safe)
        {
            bool can = Wild.On && !safe && !P.down; drop.Clear();
            foreach (var o in net.Others.Values)
            {
                bool open = can && o.Open && (PvpRule.Marks || !Friend(o.id)); PvpFoe f; bool has = foes.TryGetValue(o.id, out f);
                if (!open) { if (has) drop.Add(o.id); continue; }
                if (!has) { NetPeer p; if (live == null || !live.Peers.TryGetValue(o.id, out p)) continue; foes[o.id] = f = new PvpFoe(p); f.Tick(0); }
                if (f.seen) { if (!Fight.Foes.Contains(f)) Fight.Foes.Add(f); } else if (Fight.Foes.Remove(f) && Fight.Lock == f) Fight.Lock = null;
            }
            if (foes.Count > 0) foreach (var e in foes) if (!net.Others.ContainsKey(e.Key) && !drop.Contains(e.Key)) drop.Add(e.Key);
            foreach (int id in drop) { var f = foes[id]; f.Remove(); Fight.Foes.Remove(f); if (Fight.Lock == f) Fight.Lock = null; foes.Remove(id); }
            if (By != 0) { PvpOther o; if (!net.Others.TryGetValue(By, out o) || !o.MarksMe) By = 0; }
        }

        // whom the hero looks at, ten times a second; the key marks him, or takes the mark back before the first blow
        static void Aim(Hero P, bool safe)
        {
            bool keyDown = PvpRule.Marks && !capture && !Hud.Open && !NetPlay.Typing && In.Code(Key);
            if (!PvpRule.Marks || net.State == 0 || !Cam.C || Hud.Open || Game.Now != Mode.City) { aimed = 0; hint = ""; return; }
            if (Time.unscaledTime >= aimAt || keyDown)
            {
                aimAt = Time.unscaledTime + .1f; aimed = 0; float best = .11f; var N = NetPlay.I; var eye = Cam.Eye; var fw = Cam.C.transform.forward;
                if (N) foreach (var o in net.Others.Values)
                {
                    if (!o.On) continue; var w = N.Where(o.id); if (w == null) continue; var d = w.Value + Vector3.up * 1.2f - eye; float m = d.magnitude; if (m < .5f || m > PvpRule.MarkReach / 100f + 8) continue;
                    float off = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d / m, fw), -1, 1)); if (off < best) { best = off; aimed = o.id; }
                }
                Say(P, safe);
            }
            if (!keyDown) return;
            if (net.Mark != 0) { PvpOther m; if (aimed == net.Mark || aimed == 0) { if (net.Others.TryGetValue(net.Mark, out m) && m.Counts) Hud.Note("The mark stands until the fight is over", 1.8f); else { net.Unmark(); Hud.Note("Mark taken back", 1.6f); } } else Hud.Note(PvpRule.Say(PvpRule.OneMark), 1.6f); return; }
            if (aimed == 0) return; PvpOther o2; if (!net.Others.TryGetValue(aimed, out o2)) return; int why = Why(o2, safe); if (why != 0) { Hud.Note(WhyText(why), 1.6f); return; }
            net.MarkHim(aimed); Sfx.Play("tick", .5f);
        }
        const int AFriend = 100;
        static int Why(PvpOther o, bool safe) { return o.MarksMe ? PvpRule.OneMark : Friend(o.id) ? AFriend : safe ? PvpRule.YouSafe : o.why; }
        static string WhyText(int why) { return why == AFriend ? "A friend. Friends are not marked" : PvpRule.Say(why); }
        // the line under the crosshair. Built anew only when it changes
        static void Say(Hero P, bool safe)
        {
            PvpOther o; if (aimed == 0 || !net.Others.TryGetValue(aimed, out o) || live == null) { hint = hintKey = ""; return; } NetPeer p; if (!live.Peers.TryGetValue(aimed, out p)) { hint = hintKey = ""; return; }
            int why = o.Mine ? -1 : o.MarksMe ? -2 : Why(o, safe); int left = o.Mine || o.MarksMe ? (o.ms + 999) / 1000 : 0; int sum = net.SumOf(aimed); /* PRICE */ string k = aimed + "/" + why + "/" + left + "/" + o.level + "/" + (o.Counts ? 1 : 0) + "/" + sum; if (k == hintKey) return; hintKey = k;
            hint = why == -1 ? (o.Counts ? p.name + " is marked. Fight" : p.name + " is marked. Your blows count in " + Mathf.Max(1, left) + " s     " + KeyName + "  take it back")
                : why == -2 ? p.name + " has marked you. Strike back"
                : why == 0 ? KeyName + "  Mark " + p.name + ", level " + o.level + (sum > 0 ? "     a price of " + sum + " marks" : "") : p.name + ", level " + o.level + ": " + WhyText(why);
        }
        public static string Hint { get { return hint; } }

        // ---- the one place where what happened between players is written out on this side ----
        static void Event(int kind, int by, int on, int why, Hero P)
        {
            var h = Happened; if (h != null) h(kind, by, on, why); int me = live != null ? live.Me : 0; string who = Name(by), whom = Name(on);
            switch (kind)
            {
                case PvpRule.EvAlert: Sfx.Play("warn", .45f); NetPlay.PvpSay(who + " has marked you. Their blows count in three seconds"); break;
                case PvpRule.EvMark: Hud.Note("You marked " + whom + ". Your blows count in 3 s", 2.6f); break;
                case PvpRule.EvEnd:
                    if (why == PvpRule.EndFall) break; string how = why == PvpRule.EndIdle ? "no blow for a minute" : why == PvpRule.EndFar ? "too far apart" : why == PvpRule.EndBack ? "taken back" : why == PvpRule.EndSafe ? "safe ground" : why == PvpRule.EndOff ? "switched off" : "gone";
                    if (by == me) Hud.Note("Your mark on " + whom + " is over: " + how, 2.4f); else if (on == me) NetPlay.PvpSay("The mark of " + who + " on you is over: " + how); break;
                case PvpRule.EvFall:
                    if (on == me) NetPlay.PvpSay((who == "" ? "A player" : who) + " defeated you. Nothing is lost"); else if (by == me) { Hud.Note(whom + " falls", 2.2f); NetPlay.PvpSay("You defeated " + whom + ". There is nothing to win by it"); } break;
            }
        }
        static string Name(int id) { NetPeer p; if (live == null) return ""; if (id == live.Me) return "you"; return live.Peers.TryGetValue(id, out p) ? p.name : ""; }
        static string ClassName(string cls) { foreach (var q in DB.Classes) if (q.id == cls) return q.name; return ""; }
        static string banner = ""; public static string Banner { get { return banner; } }
        static int markWas;

        static void Take(PvpNote n, Hero P)
        {
            int me = live != null ? live.Me : 0;
            switch (n.kind)
            {
                case PvpRule.EvAlert: { By = n.by; ByLevel = n.a; ByNr = n.c; ByAt = Time.unscaledTime; NetPeer p; string nm = live != null && live.Peers.TryGetValue(n.by, out p) ? p.name + "  (" + ClassName(p.cls) + ", level " + n.a + ")" : "A player (level " + n.a + ")"; banner = nm + " has marked you"; Event(PvpRule.EvAlert, n.by, me, 0, P); break; }
                case PvpRule.EvEnd: Event(PvpRule.EvEnd, n.by, n.on, n.why, P); break;
                case PvpRule.EvFall:
                    if (n.on == 0 || n.on == me) { if (P.down) break; Event(PvpRule.EvFall, n.by, me, 0, P); Fell(P); } else if (n.by == me) Event(PvpRule.EvFall, me, n.on, 0, P); break;
                case PvpNote.No: Hud.Note(PvpRule.Say(n.why), 1.6f); break;
                // PRICE: marks change hands only here, on the server's word
                case PvpNote.Paid: CapKeep(); Bag.Marks(n.a); Sfx.Play("tick", .6f); NetPlay.PvpSay("You collected the price on " + (Name(n.b) == "" ? "their head" : Name(n.b)) + ": " + n.a + " marks"); break;
                case PvpNote.Pay: { CapKeep(); int take = Mathf.Min(n.a, Bag.Me.m); if (take > 0) Bag.Marks(-take, false); NetPlay.PvpSay((Name(n.b) == "" ? "A hunter" : Name(n.b)) + " collected the price on your head" + (take > 0 ? ": " + take + " of your marks" : "") + ". Your slate is clean"); listAt = -99; break; }
                case PvpNote.Guard: Bag.Marks(-Mathf.Min(n.a, Bag.Me.m), false); Sfx.Play("tick", .6f); NetPlay.PvpSay("The guard takes " + n.a + " marks. Your slate is clean"); listAt = -99; break;
                case PvpNote.GuardNo: Menus.Say(PriceRule.Say(n.a)); break;
                case PvpNote.Rose: Sfx.Play("warn", .4f); NetPlay.PvpSay("There is a price on your head: " + n.b + " marks. Anyone within 3 levels can mark you, whatever your switch says"); listAt = -99; break;
                case PvpNote.NoReward: NetPlay.PvpSay(PriceRule.Say(n.a)); break;
                case PvpNote.Effect: Did(n, P); break;
                case PvpNote.Hit:
                    if (n.on == me) { if (n.why == 0) Took(n, P); else if (n.why == PvpRule.Dodged) Pops.Say(P.pos + Vector3.up * 2, "Dodged", Pops.Good); break; }
                    if (n.by != me) break; PvpFoe f; if (!foes.TryGetValue(n.on, out f)) break;
                    if (n.why == 0) { bool big = n.e >= 1000000; int v = Mathf.Max(1, Mathf.RoundToInt(n.a / 10f)); Pops.Say(f.pos + Vector3.up * 1.9f, Num(v), big ? Pops.Big : Pops.Plain); lifeOf = net.lifeOf; lifeIs = net.lifeIs; lifeAt = Time.time + .6f; }
                    else if (n.why == PvpRule.Dodged) Pops.Say(f.pos + Vector3.up * 2, "Dodged", Pops.Block);
                    else if (Time.unscaledTime > warnAt) { warnAt = Time.unscaledTime + 1.5f; Pops.Say(f.pos + Vector3.up * 2, n.why == PvpRule.Warned ? "Not yet" : n.why == PvpRule.Safe ? "Safe ground" : n.why == PvpRule.TooFar ? "Too far" : "No", Pops.Block); }
                    break;
            }
        }
        static readonly string[] nums = new string[101]; static string Num(int v) { if (v < 0 || v > 100) return v.ToString(); return nums[v] ?? (nums[v] = v.ToString()); }

        // a blow of another player landed: the server has taken the life already (net.Cut); here is what it looks and feels like
        static void Took(PvpNote n, Hero P)
        {
            if (P.down) return; if (Steed.Riding) Steed.Thrown(); /* whoever sits on the same horse falls too, hurt or not */ P.peace = false; Wild.Stir(); bool big = n.e >= 1000000; float yaw = n.b / 100f, lift = n.d / 10f; var dir = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
            if (big) { P.hurt = Mathf.Max(P.hurt, .5f); P.move = null; } P.push = dir * (big ? 11 : 3); Fight.Shake(big ? .8f : .35f); Hud.Red = 1; P.rig.Shove(yaw, big ? 1.3f : .7f); P.rig.Squint(.35f); Sfx.Play(big ? "hurtbig" : "hurt");
            if (big && lift >= 2 && P.height < .1f) P.Jump(Mathf.Min(6.5f, lift)); Pops.Say(P.pos + Vector3.up * 1.9f, Num(Mathf.Max(1, Mathf.RoundToInt(n.a / 10f))), Pops.Bad); Fx.Burst(P.pos + Vector3.up * 1.2f, 12, Fx.Fire, 6);
        }
        static void Did(PvpNote n, Hero P)
        {
            if (P.down) return; if (n.a == 1) { float s = Mathf.Clamp(n.b / 1000f, 0, 1.6f); if (s > .05f) { P.hurt = Mathf.Max(P.hurt, s); P.move = null; } }
            else if (n.a == 2) P.Slow(Mathf.Clamp(n.b / 100f, 0, .6f), Mathf.Clamp(n.c / 1000f, 0, 3));
            else if (n.a == 3) { var d = new Vector3(n.b / 100f, 0, n.c / 100f); if (d.magnitude > 6) d = d.normalized * 6; P.pos += d; Game.I.Keep(ref P.pos); }
        }
        // fallen to a player: nothing is lost and nothing is won; he gets up where the fallen of the open land always get up
        static void Fell(Hero P)
        {
            if (P.down) return; if (!Wild.On) { P.hp = Mathf.Max(P.hp, 60); return; } P.hp = 0; P.down = true; P.move = null; P.height = 0; Game.I.HeroFell();
        }

        // ---- the page in the book (Players, Duels) ----
        static string offText = ""; static int offWas = -1; static float captureAt;
        public static bool Page(float x, float y, float w, float h)
        {
            float X = x + 26, W = w - 52, Y = y + 18; Mx.Section(X, Y, W, "Fight other players"); Y += 44;
            if (!Has)
            {
                Mx.Text(X, Y, W, 60, "Fighting other players needs the Spire server. It is not to be had alone or from player to player.", 19, Mx.Soft, TextAnchor.UpperLeft, null, true); return true;
            }
            if (!net.Open) { Mx.Text(X, Y, W, 40, PvpRule.NotHere, 19, Mx.Soft, TextAnchor.MiddleLeft); if (net.Prices) Mx.Text(X, Y + 38, W, 40, PriceNotHere, 19, Mx.Soft, TextAnchor.MiddleLeft); /* PRICE: the one line */ return true; }
            int st = net.State; if (st == 2 && net.OffIn != offWas) { offWas = net.OffIn; offText = "On. Off in " + offWas / 60 + ":" + (offWas % 60).ToString("00") + ", counted anew from every fight"; }
            Mx.Text(X, Y, W - 250, 40, st == 0 ? (want ? "Turning on" : "Off") : st == 1 ? (want || net.MyStep == 0 ? "On" : "On while the price is on your head" /* PRICE */) : offText, 23, st == 0 ? Mx.Cream : Mx.Rose, TextAnchor.MiddleLeft, Mx.Bold);
            if (Mx.Btn(X + W - 230, Y - 4, 230, 48, want ? "Turn off" : "Turn on", !want, true, 20)) Want = !want; Y += 58;
            Mx.Text(X, Y, W, 150, PvpRule.Marks
                ? "Out in the open land you can mark a player who has this on too and is at most 3 levels from yours: look at them and press " + KeyName + ". They are told at once, and your blows count three seconds later. Nobody is hurt without a mark. Never in the city, indoors, on the levels or in the arena. Falling to a player costs nothing and wins nothing. Turning it off takes five minutes without a fight."
                : "Out in the open land you and players who have this on too, at most 3 levels from yours, can hurt each other. Never in the city, indoors, on the levels or in the arena. Falling to a player costs nothing and wins nothing. Turning it off takes five minutes without a fight.", 18, Mx.Soft, TextAnchor.UpperLeft, null, true); Y += 158;
            if (PvpRule.Marks) { Mx.Text(X, Y, W - 250, 44, capture ? "Press the new key (Esc: leave it)" : "Key to mark a player:  " + KeyName, 19, Mx.Cream, TextAnchor.MiddleLeft); if (Mx.Btn(X + W - 230, Y, 230, 44, capture ? "Leave it" : "Change", false, true, 19)) { capture = !capture; captureAt = Time.unscaledTime; } Y += 56; }
            if (net.Prices) PricePage(X, Y, W, y + h - Y); // PRICE: the list of heads with a price
            return true;
        }
        // ---- PRICE: in the book, under the switch: the price on this hero's head with the guard's button, and the list (name, step, sum, floor). Texts are built when the list comes, not in every picture ----
        const string PriceNotHere = "A price on the head of whoever preys on the weak begins there too.";
        static float listAt = -99; static double listSeen = -1; static int mineWas = -1; static string mineText = "", guardText = ""; static readonly List<string> listText = new List<string>(); static readonly string[] pips = { "", "I", "II", "III", "IV", "V" };
        static void PricePage(float X, float Y, float W, float room)
        {
            if (room < 110) return; if (Time.unscaledTime - listAt > 5) { listAt = Time.unscaledTime; net.AskList(NetRoom.Now); }
            Mx.Section(X, Y, W, "A price on their head"); Y += 40; room -= 40;
            if (net.MyStep * 1000 + net.MySum != mineWas) { mineWas = net.MyStep * 1000 + net.MySum; int cost = PriceRule.PayOff(net.MySum); mineText = net.MyStep == 0 ? "" : "On yours: " + net.MySum + " marks (step " + pips[Mathf.Clamp(net.MyStep, 0, 5)] + "). It fades while you do no harm"; guardText = "Pay the guard " + cost; }
            if (net.MyStep > 0)
            {
                Mx.Text(X, Y, W - 250, 40, mineText, 18, Mx.Rose, TextAnchor.MiddleLeft); int cost = PriceRule.PayOff(net.MySum);
                if (Mx.Btn(X + W - 230, Y - 2, 230, 44, guardText, false, !net.AtGuard, 19)) { if (Bag.Me.m < cost) Menus.Say(PriceRule.Say(PriceRule.TooLittle)); else net.PayGuard(); } Y += 48; room -= 48;
            }
            if (net.WantedAt != listSeen) { listSeen = net.WantedAt; listText.Clear(); foreach (var e in net.Wanted) listText.Add(e.name + "     step " + pips[Mathf.Clamp(e.step, 0, 5)] + "     " + e.sum + " marks     " + PriceRule.Where(e.floor)); }
            if (listText.Count == 0) { Mx.Text(X, Y, W, 34, net.WantedAt < 0 ? "" : "Nobody has a price on their head. Whoever marks and fells the weak gets one, and whoever fells them collects it.", 18, Mx.Soft, TextAnchor.UpperLeft, null, true); return; }
            for (int i = 0; i < listText.Count && room >= 30; i++, Y += 30, room -= 30) Mx.Text(X, Y, W, 30, listText[i], 18, Mx.Cream, TextAnchor.MiddleLeft);
        }
        static void Capture()
        {
            if (Time.unscaledTime > captureAt + 8) { capture = false; return; } int c = In.AnyKey(); if (c == 0) return; capture = false; string wd = In.KeyWord(c); if (wd == "Escape" || wd == "") return;
            string taken = Boxes.Whose(c); if (taken != "") { Menus.Say("That key is for " + taken); return; } key = c; keyNamed = 0; PlayerPrefs.SetString("spire.pvp.key", wd); PlayerPrefs.Save(); Menus.Say("Marking a player is on " + KeyName + " now");
        }
    }

    // ---- on the screen: the sign at a name, the line under the crosshair, the banner of whoever marked this hero. Drawn inside NetPlay's own OnGUI ----
    public partial class NetPlay
    {
        internal static void PvpSay(string s) { if (I) I.Tell(s); else Hud.Note(s, 2.4f); }
        static readonly Color pvpRed = new Color(1, .30f, .26f, 1), pvpSign = new Color(1, .78f, .42f, 1);
        /// the colour of a name, and a small lozenge above it for whoever has the switch on (larger and red: a mark stands between us)
        Color PvpName(int id, float x, float y, Color c)
        {
            int pr = Pvp.Price(id); if (pr > 0) { var o0 = GUI.color; GUI.color = new Color(.16f, .05f, .04f, c.a * .85f); float w0 = pr * 8 + 4; GUI.DrawTexture(new Rect(x - w0 * .5f, y - 60, w0, 10), Texture2D.whiteTexture); GUI.color = new Color(1, .80f, .28f, c.a); for (int i = 0; i < pr; i++) GUI.DrawTexture(new Rect(x - w0 * .5f + 3 + i * 8, y - 58, 6, 6), Texture2D.whiteTexture); GUI.color = o0; } // PRICE: a small dark bar with one gold coin for every step
            int s = Pvp.Sign(id); if (s == 0) return c; bool red = s >= 2; var o = GUI.color; float z = s >= 3 ? 7 : 4.5f, Y = y - 34 - z; GUI.color = red ? new Color(pvpRed.r, pvpRed.g, pvpRed.b, c.a) : new Color(pvpSign.r, pvpSign.g, pvpSign.b, c.a);
            GUI.DrawTexture(new Rect(x - z * .5f, Y - z, z, z * 2), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x - z, Y - z * .5f, z * 2, z), Texture2D.whiteTexture); GUI.color = o; return red ? new Color(pvpRed.r, pvpRed.g, pvpRed.b, c.a) : c;
        }
        void PvpGui(float T)
        {
            if (!Pvp.Has || Game.Now != Mode.City) return; var net = Pvp.Net; if (!net.Open) return; float W = Screen.width / (Screen.height / 1080f);
            string h = Pvp.Hint; if (h != "") { Box(W / 2 - 330, 640, 660, 34, .55f); Put(W / 2 - 330, 640, 660, 34, h, 19, new Color(1, .97f, .88f, 1), TextAnchor.MiddleCenter, false); }
            if (Pvp.By == 0) return; PvpOther o; if (!net.Others.TryGetValue(Pvp.By, out o)) return; var P = Game.I.hero; if (P == null) return;
            // who marked me, how long until their blows count, and where they stand: a dot on a ring, up is where I look
            float x = W / 2 - 330, y = 150; Box(x, y, 660, 74, .78f); Put(x + 84, y + 6, 566, 34, Pvp.Banner, 22, pvpRed, TextAnchor.MiddleLeft, true);
            int left = (o.ms + 999) / 1000; Put(x + 84, y + 38, 566, 30, o.Counts ? "Their blows count now. You may strike back" : pvpLeft[Mathf.Clamp(left, 0, 5)], 18, new Color(1, .97f, .88f, 1), TextAnchor.MiddleLeft, false);
            var at = Where(Pvp.By); var c = GUI.color; GUI.color = new Color(1, 1, 1, .35f); GUI.DrawTexture(new Rect(x + 16, y + 11, 52, 52), Texture2D.whiteTexture); GUI.color = new Color(.07f, .09f, .20f, .9f); GUI.DrawTexture(new Rect(x + 18, y + 13, 48, 48), Texture2D.whiteTexture);
            if (at != null) { var d = at.Value - P.pos; float a = Mathf.Atan2(d.x, d.z) - Cam.Yaw; GUI.color = pvpRed; GUI.DrawTexture(new Rect(x + 42 + Mathf.Sin(a) * 19 - 5, y + 37 - Mathf.Cos(a) * 19 - 5, 10, 10), Texture2D.whiteTexture); } GUI.color = new Color(1, 1, 1, .8f); GUI.DrawTexture(new Rect(x + 40, y + 35, 4, 4), Texture2D.whiteTexture); GUI.color = c;
        }
        static readonly string[] pvpLeft = { "Their blows count now. You may strike back", "Their blows count in 1 s. You may strike back at once", "Their blows count in 2 s. You may strike back at once", "Their blows count in 3 s. You may strike back at once", "Their blows count in 4 s. You may strike back at once", "Their blows count in 5 s. You may strike back at once" };
    }

    public static partial class Hud
    {
        /// developer menu, page Pets: somebody to fight alone (PvpStand.cs)
        static void DevPvp(float X, ref float y, float ww)
        {
#if UNITY_EDITOR
            int q = Row(X, ref y, ww, new[] { "A player to fight: he waits", "A player to fight: he marks me", "A price on my head: he waits", "A price on my head: a hunter comes" /* PRICE */ }, PvpStand.Trying - 1, 2); if (q >= 0) { int how = q + 1; Game.Next = () => { Show(Panel.None); PvpStand.Try(how); }; }
#endif
        }
    }
}
