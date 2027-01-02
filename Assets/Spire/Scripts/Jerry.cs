// Jerry Jr goes along with whoever calls him (Owen, 31 December): book, Players, Party. The game of the one who called him decides everything he does; the others see him by the words of JerrySeen.cs.
// What he does when is in JerryCore.cs (JerryMind), what he is made of in SpireData/decisions.json, how he looks in JerryBody.cs, the page, the orders and the developer menu in JerryPage.cs.
// His blows go the one way every blow of this game goes (Foe.Hurt), so shared enemies (NetFoes.cs) lose what he strikes once, and only here. He takes nothing: no loot, no marks, no experience of anybody.
// Called from: Hero.cs (a blow meant for him), Wild.cs and CampFoes.cs (whom an animal means), NetPlay.cs (orders in the chat), WarlockPets.cs (the numbers while orders are open). All of it marked JERRY.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    [DefaultExecutionOrder(150)]
    public partial class Jerry : MonoBehaviour
    {
        enum Ph { Away, Here, Outside, Leaves }
        static Ph ph; static JerryWays W; static JerryBook B; static JerryMind mind; static JerryTongue tongue; static JerryOuting outing; static readonly JerrySees sees = new JerrySees(); static readonly JerryTrail trail = new JerryTrail(); static JerryBody body; static System.Random dice = new System.Random();
        static Vector3 pos, post, bank, entry, leaveTo, water; static float a, speed, think, clock, lastT, stuck, fell, level_ = 1, outT, leaveT, saveIn, scanIn, tokens = 3; static int place, began, moveNr, flags; static bool onTrail, dirty, fighting, wasRiding, shore; static JerryOrder order; static long born; static double startedAt;
        static JerrySkill cast; static int castHit; static Foe aim; static float wardT, zoneT, zoneTick, bannerT; static Vector3 zoneAt, bannerAt; static JerrySkill zoneOf, bannerOf, wardOf; static float buffT; static float inLevel; static Vector2 inCame; static string lastOn = "";
        public static string Name { get { Load(); return W.name; } } public static bool Called { get { return ph != Ph.Away; } } static bool Bodily { get { return ph == Ph.Here || ph == Ph.Leaves; } }
        static Hero P { get { return Game.I ? Game.I.hero : null; } } static bool Up { get { return ph == Ph.Here && mind != null && !mind.Down; } }
        static float Flat(Vector3 p, Vector3 q) { float x = p.x - q.x, z = p.z - q.z; return Mathf.Sqrt(x * x + z * z); } static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z); } static Vector3 Dir(float g) { return new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); }
        static float Turn(float from, float to) { return Mathf.DeltaAngle(from * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { ph = Ph.Away; W = null; B = null; mind = null; tongue = null; outing = null; body = null; cast = null; held.Clear(); proud.Clear(); known.Clear(); grown.Clear(); born = 0; Forget(); if (Application.isBatchMode) return; var g = new GameObject("Jerry Jr"); DontDestroyOnLoad(g); g.AddComponent<Jerry>(); }

        // ---- what is kept: decisions.json with the game, his levels and his diary on this PC ----
        static string Home { get { return Application.persistentDataPath; } } static string BookFile { get { return Path.Combine(Home, "jerry.json"); } } public static string DiaryFile { get { return Path.Combine(Home, JerryDiary.File); } }
        static void Load()
        {
            if (W != null) return; var t = Resources.Load<TextAsset>("SpireData/decisions"); try { W = t ? JsonUtility.FromJson<JerryWays>(t.text) : null; } catch (Exception e) { Debug.LogException(e); } if (W == null) W = new JerryWays(); var bad = W.Mend(); if (bad.Count > 0) Debug.LogWarning("Spire: decisions.json, not understood: " + string.Join(", ", bad));
            try { if (File.Exists(BookFile) && new FileInfo(BookFile).Length < 65536) B = JsonUtility.FromJson<JerryBook>(File.ReadAllText(BookFile)); } catch (Exception) { } if (B == null) B = new JerryBook(); B.Mend(); tongue = new JerryTongue(W, dice);
        }
        static void Save() { dirty = false; saveIn = 30; if (B == null || In.Robot) return; try { string n = BookFile + ".new"; File.WriteAllText(n, JsonUtility.ToJson(B)); if (File.Exists(BookFile)) File.Delete(BookFile); File.Move(n, BookFile); } catch (Exception) { } }
        static void WriteDown() { if (outing == null) return; var o = outing; outing = null; if (In.Robot || o.Kills == 0 && Time.unscaledTimeAsDouble - startedAt < 90) return; B.outings++; try { var old = File.Exists(DiaryFile) ? File.ReadAllLines(DiaryFile) : null; File.WriteAllLines(DiaryFile, JerryDiary.Add(old, o.Write(DateTime.Now, B, W)).ToArray()); } catch (Exception) { } pageLines = null; }
        // points are only spent on what decisions.json names
        static void Study() { foreach (var s in B.Study(W)) { if (outing != null) outing.Learns(s.name); if (ph == Ph.Here) { Hud.Note(W.name + " has learnt " + s.name, 2.6f); Line("level", true); } dirty = true; } }

        // ---- calling him, sending him home ----
        /// why he cannot come just now; null: he can
        public static string WhyNot()
        {
            var me = P; if (me == null || Game.Now == Mode.Pick) return "Choose a hero first"; if (Called) return null; string with; int lv; if (Claims.Has(Now, out with, out lv) != 0) return W.name + " is with " + with + " just now"; if (me.down) return "Get up first"; if (!May(Where())) return "He does not come in here"; return JerryBody.Ready ? null : "He is getting dressed. A moment";
        }
        public static bool Call()
        {
            Load(); if (Called) return true; string no = WhyNot(); if (no != null) { Hud.Note(no, 2); return false; } var me = P; mind = new JerryMind(W, B, dice); outing = new JerryOuting(); startedAt = Time.unscaledTimeAsDouble; outing.Met(MyName); order = JerryOrder.Follow; born = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); trail.Clear(); known.Clear(); held.Clear(); cast = null; fighting = wasRiding = shore = false; clock = 0; lastT = Fight.T; fell = 0; place = Where(); tokens = 3; water = Vector3.zero; lastOn = "";
            if (!Hidden(me.pos, out pos)) { pos = me.pos - me.Fwd * 2.5f; Keep(ref pos); } a = Yaw(me.pos - pos); speed = 0; inLevel = 0; Stand(); ph = Ph.Here; Study(); At(place); Hud.Note(W.name + " is on his way", 2); greet = true; Proclaim(); return true;
        }
        static bool greet;
        public static void GoHome()
        {
            if (!Called || ph == Ph.Leaves) return; if (ph == Ph.Outside || body == null) { Gone(); return; } Line("bye", true); ph = Ph.Leaves; leaveT = 0; Let(null); Hold_(false); cast = null; if (body != null) body.Stop(); if (!Hidden(pos, out leaveTo)) leaveTo = pos + Dir(Cam.Yaw + Mathf.PI) * 14;
        }
        // away at once: the game ends, another hero, somebody else had called him first
        static void Gone() { if (ph == Ph.Away) return; Let(null); Hold_(false); WriteDown(); if (body != null) body.Destroy(); body = null; ph = Ph.Away; born = 0; if (B != null) Save(); Proclaim(); known.Clear(); choosing = false; }
        static void Stand() { if (body != null) { body.pos = pos; body.Still(); return; } body = new JerryBody(pos, a); }
        static string MyName { get { return Menus.On ? Menus.Name : P != null ? P.c.name : ""; } }

        // ---- where his friend is, and whether he may come along ----
        static int Where() { switch (Game.Now) { case Mode.City: return Cave.On ? 1000 + Mathf.Max(0, Cave.Number) : Inside.On ? 2000 + Inside.Place : Inn.In ? 3000 : 0; case Mode.Spire: return 4000 + Fight.Floor; case Mode.Practice: return 5000; case Mode.Duel: return 6000; } return 7000; }
        static bool May(int w) { return w < 6000; }
        static void At(int w) { if (outing == null) return; outing.At(w == 0 ? "Floor One" : w < 2000 ? Cave.Name : w < 3000 ? "indoors" : w < 4000 ? "the tavern" : w < 5000 ? "level " + (w - 4000) + " of the Spire" : ""); }
        static bool Between { get { return Inside.Auto || Cave.Going || Loading.On; } }
        static void Keep(ref Vector3 p) { if (Between) return; if (Inside.On) Inside.KeepFor(ref p, ref inLevel, ref inCame); else Game.I.Keep(ref p); }
        static bool Clear(Vector3 p) { var q = p; Game.I.Keep(ref q); q.y = p.y; return (q - p).sqrMagnitude < .0025f; }
        // a place out of sight from where one can walk here in a straight line: behind the eye, as far off as there is room
        static readonly float[] Far = { 20, 16, 12, 9, 6, 4 };
        static bool Hidden(Vector3 to, out Vector3 best)
        {
            best = to; if (Inside.On || Inn.In) { best = entry; return Flat(entry, to) > 1 && Flat(entry, to) < 40; } foreach (float d in Far) for (int i = 0; i < 9; i++) { float g = Cam.Yaw + Mathf.PI + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .32f; bool ok = true; for (float r = 1; r <= d && ok; r += .8f) ok = Clear(to + Dir(g) * r); if (!ok) continue; best = to + Dir(g) * d; Game.I.Keep(ref best); return true; } return false;
        }
        static void Anew(Vector3 at) { pos = at; Keep(ref pos); speed = 0; stuck = 0; onTrail = false; trail.Clear(); Stand(); }

        // ---- once a picture, after the fight was reckoned ----
        void LateUpdate()
        {
            var me = P; Bind(); if (me == null || In.Robot || Game.Now == Mode.Pick) { if (Called) Gone(); Seen(Mathf.Min(Time.deltaTime, .05f)); return; } float real = Mathf.Min(Time.deltaTime, .05f), dt = Mathf.Clamp(Fight.T - lastT, 0, .1f); lastT = Fight.T; Keys(); if (Called) Step(me, dt, real); Seen(real); if (Called && dirty && (saveIn -= real) < 0) Save();
        }
        void OnApplicationQuit() { Gone(); } void OnDestroy() { Gone(); Unbind(); }

        static void Step(Hero me, float dt, float real)
        {
            clock += dt; int now = Where(); if (Between) { outT = 0; if (ph == Ph.Outside) entry = me.pos; if (now == place) { if (ph != Ph.Outside) Show(0, real); return; } }
            if (now != place) { place = now; entry = me.pos; outT = 0; Let(null); cast = null; if (body != null) body.Hide(); if (ph == Ph.Leaves) { Gone(); return; } ph = Ph.Outside; known.Clear(); if (!May(now)) { if (now != 7000) Hud.Note(W.name + (now == 6000 ? " watches from the stands" : " waits outside"), 2); } else At(now); }
            if (ph == Ph.Outside) { if (!May(place) || Between) return; outT += dt; if (outT < 1.1f || !JerryBody.Ready) return; inLevel = 0; var at = entry; if (Flat(at, me.pos) < 1.2f) at = me.pos - me.Fwd * 1.6f; ph = Ph.Here; Anew(at); a = Yaw(me.pos - pos); if (order == JerryOrder.Wait) order = JerryOrder.Follow; /* he cannot wait in a place nobody is in */ if (place >= 1000 && place < 2000) Line("cave", true); }
            if (ph == Ph.Leaves) { leaveT += dt; var d = leaveTo - pos; d.y = 0; float m = d.magnitude; if (m < .6f || leaveT > 12 || Flat(pos, me.pos) > 26) { Gone(); return; } Walk(leaveTo, leaveT < 1 ? 1.7f : 4.5f, dt, false); a += Turn(a, Yaw(d)) * (1 - Mathf.Exp(-9 * dt)); Show(0, real); return; }
            // on the water he has no business
            if (Afloat.On != shore) { shore = Afloat.On; if (shore) { bank = pos; Hud.Note(W.name + " waits on the shore", 2); } }
            scanIn -= dt; if (scanIn <= 0) { scanIn = .1f; Scan(me); } if (trail.Put(me.pos.x, me.pos.y, me.pos.z)) onTrail = false;
            if ((think -= dt) <= 0) { Look(me); mind.Think(sees, .1f - think); think = .1f; Decide(me); } Acting(me, dt); Zones(me, dt); Lasting(me, dt); tokens = Mathf.Min(3, tokens + 3 * dt);
            // far off, or stuck for good: he comes round anew, out of sight
            float far = Flat(pos, me.pos); if (order != JerryOrder.Wait && !shore && !mind.Down && (far > W.habits.lost * (Steed.Riding ? 2 : 1) || stuck > 6 && far > 6 || Mathf.Abs(pos.y - me.pos.y) > 30)) { Vector3 at; Anew(Hidden(me.pos, out at) ? at : me.pos - me.Fwd * 2); a = Yaw(me.pos - pos); }
            Going(me, dt); Show(Mine_(), real); if (greet && far < 6) { greet = false; Line("hello", true); }
        }

        // ---- what he sees ----
        static void Look(Hero me)
        {
            var s = sees; s.now = clock; s.x = pos.x; s.z = pos.z; s.a = a; s.order = shore ? JerryOrder.Wait : order; var stay = shore ? bank : post; s.postX = stay.x; s.postZ = stay.z; s.swinging = body != null && body.Move != null; s.rides = Steed.Riding && place == 0;
            var f = s.friends[0]; f.caller = true; f.id = 0; f.x = me.pos.x; f.z = me.pos.z; f.a = me.a; f.speed = Steed.Riding ? Steed.Speed : me.speed; f.hp = me.hp / 100; f.down = me.down; f.level = me.level; s.nFriends = 1; var R = NetPlay.Live;
            if (R != null && place < 4000) foreach (var q in R.Peers.Values) { if (s.nFriends >= s.friends.Length) break; if (q.last == null || q.last.place != 0) continue; var w = NetPlay.I.Where(q.id); if (!w.HasValue || Flat(w.Value, pos) > 40) continue; f = s.friends[s.nFriends++]; f.caller = false; f.id = q.id; f.x = w.Value.x; f.z = w.Value.z; f.a = q.last.yaw; f.speed = q.last.speed; f.hp = q.last.hp / 100; f.down = (q.last.flags & 8) != 0; f.level = Pvp.LevelOf(q.id); Met(q.id, q.name, f.down); }
            level_ = JerryRules.Counts(s.friends, s.nFriends); s.nFoes = 0; bool hunted = false; float T = Fight.T;
            foreach (var e in Fight.Foes)
            {
                if (s.nFoes >= s.foes.Length) break; if (!Means(e)) continue; float d = Flat(e.pos, pos); if (d > 34 && Flat(e.pos, me.pos) > 34) continue; Rec r; if (!known.TryGetValue(e, out r)) continue; var q = s.foes[s.nFoes++]; bool led = NetFoes.Led(e), mine = Holding(e); var an = e as Animal; q.tag = e; q.x = e.pos.x; q.z = e.pos.z; q.r = e.r; q.hp = e.hp; q.max = e.max; q.boss = Big(e); q.strong = q.boss || e.boss || an != null && an.K.po > 0; q.hunting = place >= 4000 || e.Hunting || e is GiantFoe; hunted |= q.hunting; q.touched = r.touched; q.proud = led || e is GiantFoe || Proud(e);
                q.at = !q.hunting ? JerryFoe.Nobody : mine ? JerryFoe.Me : led ? Nearest(e.pos) : e.lureUntil > T ? JerryFoe.Nobody : 0; q.wind = e.st != "wind" ? -1 : e.atk != null ? Mathf.Max(0, e.atk.w - e.t) : an != null && an.NetNow != null ? Mathf.Max(0, an.NetNow.w + .12f - e.t) : -1; q.leave = JerryRules.Blow(10, e.hp, e.max, q.boss, r.touched, Stands, W.habits.bossLast, 1) <= 0;
            }
            s.safe = !hunted && !Fight.Won && (place == 0 || place >= 2000 && place < 4000); s.fire = s.water = false; if (s.safe && place == 0 && me.speed < .3f && !Steed.Riding) { Vector3 at, seat; if (Angler.NearWater(me.pos, 9, out at)) { var side = Dir(Yaw(at - me.pos) + Mathf.PI / 2) * (Vector3.Dot(pos - me.pos, Dir(Yaw(at - me.pos) + Mathf.PI / 2)) >= 0 ? 1.9f : -1.9f); var stand = me.pos + side; if (Clear(stand)) { s.water = true; s.waterX = stand.x; s.waterZ = stand.z; water = at; } } if (!s.water && Towns.FireNear(me.pos, 12, out at, out seat) && Clear(seat)) { s.fire = true; s.fireX = seat.x; s.fireZ = seat.z; water = at; } }
            if (hunted && !fighting) { fighting = true; B.fights++; Line("fight", false); } else if (!hunted && fighting) { fighting = false; if (Stands && !mind.Down) Line("won", false); }
        }
        static bool Stands { get { for (int i = 0; i < sees.nFriends; i++) if (!sees.friends[i].down) return true; return false; } }
        static int Nearest(Vector3 p) { int b = 0; float d = 1e9f; for (int i = 0; i < sees.nFriends; i++) { float x = sees.friends[i].x - p.x, z = sees.friends[i].z - p.z, q = x * x + z * z; if (q < d) { d = q; b = i; } } return b; }
        /// enemies he has anything to do with: no people of an arena, no marked players, nobody who only stands there
        static bool Means(Foe f) { return f != null && f.Hittable && !f.passive && !(f is Duelist) && !(f is PvpFoe); }
        static bool Big(Foe f) { var an = f as Animal; return f.boss || an != null && an.K.po >= 400 || f is GiantFoe; }
        static string Called_(Foe f) { var an = f as Animal; return an != null ? an.K.n : !string.IsNullOrEmpty(f.name) ? f.name : f.boss ? Fight.BossName : f.type == "caster" ? "Caster" : f.type == "skirm" ? "Skirmisher" : "Warrior"; }
        static readonly Dictionary<int, bool> down = new Dictionary<int, bool>(); static void Met(int id, string n, bool isDown) { bool was; if (!down.TryGetValue(id, out was)) { down[id] = isDown; if (outing != null) outing.Met(n); return; } if (was == isDown) return; down[id] = isDown; if (isDown && outing != null) outing.Fell(n, ""); }
        static bool meDown;

        // ---- every enemy near: has a friend struck it, has he, is it beaten ----
        class Rec { public float hp; public bool touched, mine, seen; public string n; public int worth; } static readonly Dictionary<Foe, Rec> known = new Dictionary<Foe, Rec>(); static readonly HashSet<Foe> grown = new HashSet<Foe>(); static readonly List<Foe> over = new List<Foe>();
        static void Scan(Hero me)
        {
            if (me.down != meDown) { meDown = me.down; if (meDown && outing != null) outing.Fell(MyName, lastOn); } bool shared = Wild.On && NetPlay.Served; foreach (var f in Fight.Foes)
            {
                if (!Means(f)) continue; Rec r; if (!known.TryGetValue(f, out r))
                {
                    // a boss has a little more life while he is there: once, when it is still whole, and only if its life is this game's alone
                    bool big = Big(f); if (big && !shared && !(f is GiantFoe) && f.hp >= f.max * .99f && ph == Ph.Here && grown.Add(f)) f.hp = f.max = Mathf.Round(f.max * W.habits.bossLife);
                    var an = f as Animal; int wild = 0; if (an != null) wild = an.K.xp; else { var c = f as CampFoe; if (c != null) wild = c.K.k.xp; else if (Wild.On && !string.IsNullOrEmpty(f.name)) { var k = Wild.Kind(f.name); if (k != null) wild = k.xp; } } known[f] = r = new Rec { hp = f.hp, touched = f.hp < f.max * .995f, n = Called_(f), worth = JerryRules.Worth(f.boss, wild, Fight.Floor) };
                }
                else { if (f.hp < r.hp - .5f) r.touched = true; r.hp = f.hp; }
            }
            over.Clear(); foreach (var e in known) if (!e.Key.Alive) over.Add(e.Key); foreach (var f in over) { var r = known[f]; known.Remove(f); grown.Remove(f); proud.Remove(f); if (f.hp > 0 || !r.mine) continue; if (outing != null) outing.Beat(r.n); int up = B.Gain(r.worth); dirty = true; if (up > 0) { Hud.Note(W.name + " is level " + B.level, 2.2f); if (body != null) Fx.Shock(pos, 2.4f, Fx.Gold, .5f); Study(); Save(); } } if (grown.Count > 200) grown.Clear();
        }

        // ---- enemies that go for him instead of a friend ----
        class Held { public Foe f; public float until; } static readonly List<Held> held = new List<Held>(); static readonly Dictionary<Foe, float> proud = new Dictionary<Foe, float>();
        static bool Proud(Foe f) { float t; return f.boss && proud.TryGetValue(f, out t) && Fight.T < t; }
        static Held Of(Foe f) { for (int i = 0; i < held.Count; i++) if (held[i].f == f) return held[i]; return null; }
        static bool Holding(Foe f) { var h = Of(f); return h != null && Fight.T < h.until && f.Alive; }
        static readonly Func<Vector3?> here = () => Up && body != null ? pos : (Vector3?)null;
        // a true taunt (Foe.Taunt). Lords fall for it for two and a half seconds and then not for nine, as with the pets. Animals and the people of the camps move by themselves: they ask Lure and Takes
        static bool Taunt(Foe f, float s)
        {
            if (!Means(f) || NetFoes.Led(f) || f is GiantFoe || Proud(f)) return false; if (f.boss) { s = Mathf.Min(s, 2.5f); proud[f] = Fight.T + s + 9; } var h = Of(f); if (h == null) held.Add(h = new Held { f = f }); h.until = Mathf.Max(h.until, Fight.T + s); f.cool = Mathf.Min(f.cool, .5f); if (!(f is Animal) && !(f is CampFoe)) { var g = f; f.Taunt(here, s, d => Took(g, d, g.boss)); } return true;
        }
        static void Let(Foe f) { for (int i = held.Count - 1; i >= 0; i--) if (f == null || held[i].f == f) { held[i].f.lureUntil = Mathf.Min(held[i].f.lureUntil, Fight.T); held.RemoveAt(i); } }
        /// JERRY: whom an animal means: the way to him instead of the way to the hero, as long as he holds it
        public static void Lure(Foe f, ref Vector3 to) { if (held.Count == 0 || !Up || body == null) return; if (Holding(f)) to = pos - f.pos; }
        /// JERRY: a blow on the hero: is it one of an animal that he holds? Then it is his
        public static bool Takes(Foe f, float dmg, bool heavy) { if (f == null || ph == Ph.Away) return false; if (held.Count > 0 && Up && (f is Animal || f is CampFoe) && Holding(f) && Flat(f.pos, pos) < f.r + 4.5f) { Took(f, dmg, heavy); return true; } lastOn = Called_(f); return false; }
        static bool Geared { get { return Menus.On && !In.Robot; } }
        static void Took(Foe f, float dmg, bool heavy)
        {
            if (!Up || body == null) return; float part = JerryRules.Takes(dmg, DB.FloorDmg[Mathf.Clamp(Fight.Floor, 1, 10)], (int)level_, Geared ? Bag.Bonus("taken") / Mathf.Max(1, Bag.Bonus("health")) : 1) / 100; if (wardT > 0) part *= wardOf.part; if (bannerT > 0 && Flat(pos, bannerAt) < 4.2f) part *= .75f; float yaw = Yaw(f.pos - pos); int r = mind.Struck(part, heavy, body.Move != null); var at = pos + Vector3.up * 1.2f; if (r < 0) return; if (outing != null) outing.Took(Called_(f), part);
            if (r == 2) { Sfx.Play("parry", .5f, .95f, pos); Pops.Say(pos + Vector3.up * 2, "Parry", Pops.Good); Fx.Flash(at + Dir(yaw) * .8f, 1.2f, Fx.Teal); f.Parried(true); return; } if (r == 1) { Sfx.Play("block", .45f, 1, pos); Fx.Toward(at, yaw, 8, Fx.Gold); Pops.Say(pos + Vector3.up * 2, "Blocked", Pops.Block); body.rig.Shove(yaw + Mathf.PI, .4f); return; }
            body.flash = .13f; body.rig.Shove(yaw + Mathf.PI, heavy ? 1.1f : .6f); Fx.Burst(at, 6, Fx.Fire, 4); Sfx.Play("hurt", .3f, .85f, pos); if (!mind.Down) return; Let(null); cast = null; body.Stop(); Hud.Note(W.name + " is down. " + In.Name(Act.Use) + " beside him helps him up", 3); if (outing != null) outing.Fell("I", Called_(f)); Line("fell", true); dirty = true; fell = clock;
        }

        // ---- what he has decided ----
        static void Decide(Hero me)
        {
            var p = mind.Plan; if (body == null) return; if (mind.Down) { downWas = true; return; } if (downWas) { downWas = false; Fx.Dust(pos, 6, 2); if (!helped) Line("up", true); helped = false; }
            if (p.does == JerryDoes.Strike && body.Move == null && p.foe >= 0) { aim = (Foe)sees.foes[p.foe].tag; Begin(1 + mind.Row); cast = null; if (sees.foes[p.foe].boss) Line("boss", false); }
            else if (p.does == JerryDoes.Skill && body.Move == null && p.skill >= 0) { var k = W.skills[p.skill]; mind.Used(k, clock); aim = p.foe >= 0 ? (Foe)sees.foes[p.foe].tag : null; if (aim != null) a = Yaw(aim.pos - pos); cast = k; Begin(Array.IndexOf(JerryAt.Moves, k.move)); }
            if (p.foe >= 0) { int w = sees.foes[p.foe].at; if (w >= 0 && w < sees.nFriends && sees.friends[w].hp < W.habits.low) Line("low", false); } if (p.does == JerryDoes.Fire) Line("fire", false); else if (p.does == JerryDoes.Fish) Line("fish", false); else if (p.does == JerryDoes.Look) Line("idle", false);
            if (sees.rides && !wasRiding) Line("ride", false); wasRiding = sees.rides; if (Show_) body.under = p.thought; else body.under = "";
        }
        static bool downWas, helped; static float yawIn;
        static void Begin(int move) { if (move < 1) return; body.Do(move); castHit = 0; began = move; moveNr = (moveNr + 1) % 1000; news = true; yawIn = .14f; }

        // ---- a blow or an ability runs ----
        static void Acting(Hero me, float dt)
        {
            var m = body != null ? body.Move : null; if (m == null) { if (began > 0) { began = 0; if (cast == null) mind.Blew(); cast = null; } return; } float t = body.MoveT; if ((yawIn -= dt) > 0 && aim != null && aim.Alive) a += Turn(a, Yaw(aim.pos - pos)) * (1 - Mathf.Exp(-14 * dt));
            if (m.mv.Length > 2 && t > m.mv[0] && t < m.mv[1] && (aim == null || Flat(aim.pos, pos) > aim.r + 1.1f)) { pos += Dir(a) * m.mv[2] * dt * .9f; Keep(ref pos); }
            if (cast == null || cast.kind == "charge") { while (castHit < m.hits.Length && t >= m.hits[castHit].t) { var h = m.hits[castHit++]; Fx.Sweep(pos + Vector3.up * 1.05f, a, h.R, Mathf.Min(h.arc, 5.9f), castHit % 2 > 0 ? .3f : -.3f, Fx.Gold, .2f); Fan(h.R, h.arc, h.dmg, h.kb, cast != null && castHit == m.hits.Length ? .8f : 0, cast != null ? 5 : 1); } return; }
            if (castHit == 0 && t >= (cast.kind == "throw" ? .26f : cast.kind == "judge" ? .5f : .4f)) { castHit = 1; Use(cast, me); }
        }
        static void Fan(float R, float arc, float dmg, float kb, float stun, int most)
        {
            int n = 0; if (aim != null && Means(aim) && Flat(aim.pos, pos) - aim.r < R && Mathf.Abs(Turn(a, Yaw(aim.pos - pos))) < arc / 2 + .3f) { Hit(aim, dmg, kb, stun); n++; } for (int i = Fight.Foes.Count - 1; i >= 0 && n < most; i--) { if (i >= Fight.Foes.Count) continue; var f = Fight.Foes[i]; if (f == aim || !Means(f) || Flat(f.pos, pos) - f.r > R || Mathf.Abs(Turn(a, Yaw(f.pos - pos))) > arc / 2) continue; if (place < 4000 && !f.Hunting && !(f is GiantFoe)) continue; Hit(f, dmg, kb, stun); n++; }
        }
        // the one way his blows go. What he may not finish he does not finish (JerryRules.Blow)
        static void Hit(Foe f, float dmg, float kb, float stun)
        {
            Rec r; if (!Means(f)) return; if (!known.TryGetValue(f, out r)) { scanIn = 0; return; } bool big = Big(f), shared = NetFoes.Holds(f); if (shared && tokens < 1) return; float T = Fight.T, more = (f.st == "stun" ? 1.6f : 1) * (f.openUntil > T ? 1.35f : 1) * (f.markUntil > T ? Mathf.Max(1, f.markD) : 1), q = dmg * JerryRules.Might((int)level_, Geared ? Bag.Bonus("damage") : 1, W.habits.share) * (bannerT > 0 && Flat(pos, bannerAt) < 4.2f ? 1.2f : 1); q = JerryRules.Blow(q, f.hp, f.max, big, r.touched, Stands, W.habits.bossLast, more); if (q <= 0) return; if (f.hp < r.hp - .5f) r.touched = true; if (shared) tokens--;
            bool led = NetFoes.Led(f); if (!f.Hurt(q, Yaw(f.pos - pos), Mathf.Min(3, kb * .4f), 0, false)) return; r.mine = true; r.hp = f.hp; if (stun > 0 && !big && f.hp > 0) f.Stun(stun); if (f.hp > 0 && !led && !f.boss && !Holding(f) && dice.NextDouble() < .25) Taunt(f, 3);
        }
        static void Use(JerrySkill k, Hero me)
        {
            switch (k.kind)
            {
                case "ward": wardOf = k; wardT = k.s; Fx.Pillar(pos, .8f, Fx.Gold); Sfx.Play("holy", .35f, .9f, pos); break;
                case "taunt": { int n = 0; over.Clear(); foreach (var f in Fight.Foes) if (Means(f) && (place >= 4000 || f.Hunting) && Flat(f.pos, pos) - f.r < k.r && !Holding(f)) over.Add(f); over.Sort(Nearer); foreach (var f in over) if (n < k.most && Taunt(f, k.s)) n++; Fx.Shock(pos, k.r, Fx.Gold, .5f); Sfx.Play("roar", .25f, 1.15f, pos); break; }
                case "heal": zoneAt = pos; zoneT = k.s; zoneTick = 0; zoneOf = k; Sfx.Play("holy", .4f, 1, pos); break;
                case "banner": bannerAt = pos + Dir(a) * 1.2f; bannerT = k.s; bannerOf = k; Sfx.Play("holy", .35f, .8f, pos); break;
                case "smite": if (aim != null) { var at = aim.pos; Fx.Pillar(at, k.r, Fx.Gold); Sfx.Play("boom", .3f, 1.1f, at); Hit(aim, k.dmg, 2, k.s); } break;
                case "throw": if (aim != null) { var f = aim; var from = pos + Vector3.up * 1.2f; var to = f.Chest; Fx.Add(.5f, u => { var q = Vector3.Lerp(from, to, u < .5f ? u * 2 : 2 - u * 2); Fx.Dot(q, .34f, Fx.Gold, .9f); Fx.Dot(q, .14f, Fx.White, 1); }); Fight.Later(.25f, () => { if (Up) Hit(f, k.dmg, 3, 0); }); } break;
                case "judge": Fx.Shock(pos + Dir(a) * 1.8f, k.r, Fx.Gold); Fx.Dust(pos + Dir(a) * 1.8f, 10, 5); Sfx.Play("boom", .35f, 1, pos); Fan(k.r, 2.1f, k.dmg, 6, .9f, 5); break;
            }
        }
        static readonly Comparison<Foe> Nearer = (x, y) => Flat(x.pos, pos).CompareTo(Flat(y.pos, pos));
        // what lies on the ground for a while: it mends himself and the one who called him here; the others' games mend their own (JerrySeen.cs)
        static void Zones(Hero me, float dt)
        {
            if (wardT > 0) { wardT -= dt; Fx.Dot(pos + Vector3.up * 1.1f, 1.3f, Fx.Gold, .16f); }
            if (zoneT > 0) { zoneT -= dt; Zone(zoneAt, zoneOf.r, Mathf.Clamp01(zoneT * 2)); float part = zoneOf.part / Mathf.Max(1, zoneOf.s) * dt; if (Flat(me.pos, zoneAt) < zoneOf.r) me.HealQuiet(part * 100); if (Flat(pos, zoneAt) < zoneOf.r) mind.Heal(part); zoneTick -= dt; if (zoneTick <= 0) { zoneTick = 1; for (int i = Fight.Foes.Count - 1; i >= 0; i--) if (i < Fight.Foes.Count) { var f = Fight.Foes[i]; if (Means(f) && (place >= 4000 || f.Hunting) && Flat(f.pos, zoneAt) - f.r < zoneOf.r) Hit(f, zoneOf.dmg, 0, 0); } } }
            if (bannerT > 0) { bannerT -= dt; Banner(bannerAt, bannerOf.r); if ((buffT -= dt) <= 0 && Flat(me.pos, bannerAt) < bannerOf.r) { buffT = .25f; me.AddBuff("jerry", .4f, 1 + bannerOf.part, 1, 1 - bannerOf.part, 1, 0, 0, 0, false); } }
        }
        internal static void Zone(Vector3 at, float r, float k) { var g = at + Vector3.up * .06f; Fx.Ring(g, r - .08f, r, Fx.Gold, .5f * k, .7f * k); Fx.Ring(g, 0, r, Fx.Gold, .04f * k, .18f * k); }
        internal static void Banner(Vector3 q, float r) { Fx.Strip(q, q + Vector3.up * 3.2f, .06f, .06f, Fx.Gold, 1, 1, false); Fx.Strip(q + Vector3.up * 3.1f + Vector3.right * .4f, q + Vector3.up * 1.6f + Vector3.right * .4f, .38f, .34f + .05f * Mathf.Sin(Fight.T * 4), new Color(.24f, .48f, .34f), .95f, .85f, false); Fx.Ring(q + Vector3.up * .06f, r - .06f, r, Fx.Gold, .3f, .4f); }
        // whom he holds: two short strokes over the head, as with the pets; and what casters throw at him
        static void Lasting(Hero me, float dt)
        {
            for (int i = held.Count - 1; i >= 0; i--) { var h = held[i]; if (!h.f.Hittable || Fight.T > h.until || !Up) { if (!Up) h.f.lureUntil = Mathf.Min(h.f.lureUntil, Fight.T); held.RemoveAt(i); continue; } float left = Mathf.Clamp01((h.until - Fight.T) * 3); var o = h.f.pos + Vector3.up * (h.f.height + 2.05f * Mathf.Max(.5f, h.f.d.s)); var s = Dir(Cam.Yaw + 1.57f); Fx.Needle(o - s * .05f, o - s * .15f + Vector3.up * .24f, .015f, .040f, Fx.Gold, .9f * left); Fx.Needle(o + s * .05f, o + s * .15f + Vector3.up * .24f, .015f, .040f, Fx.Gold, .9f * left); }
            if (held.Count > 0) for (int i = Fight.Orbs.Count - 1; i >= 0; i--) { var b = Fight.Orbs[i]; if (b.back || b.from == null || !Holding(b.from) || (b.p - pos - Vector3.up).sqrMagnitude > .8f) continue; Fight.Orbs.RemoveAt(i); Fx.Burst(b.p, 8, b.c, 3); Took(b.from, b.dmg, false); }
        }

        // ---- walking ----
        static void Walk(Vector3 to, float v, float dt, bool crumbs)
        {
            if (dt <= 0) return; var d = to - pos; d.y = 0; float D = d.magnitude; speed = Mathf.Lerp(speed, D < .06f ? 0 : v, 1 - Mathf.Exp(-9 * dt)); if (D < .06f || speed < .05f) { speed = D < .06f ? 0 : speed; return; } var was = pos; var q = pos + d / D * Mathf.Min(D, speed * dt); float y = pos.y; if (crumbs) q.y = to.y; Keep(ref q); pos = new Vector3(q.x, Mathf.Abs(q.y - y) > 3 ? q.y : Mathf.Lerp(y, q.y, 1 - Mathf.Exp(-16 * dt)), q.z); float went = Flat(was, pos); stuck = went < speed * dt * .3f ? stuck + dt : Mathf.Max(0, stuck - dt * 2);
        }
        static void Going(Hero me, float dt)
        {
            var p = mind.Plan; if (mind.Down || body == null || Between) { speed = 0; return; } bool acts = body.Move != null, walks = p.does == JerryDoes.Walk && !acts; Vector3 to = new Vector3(p.x, pos.y, p.z); float v = p.speed; bool line = place == 0 && Giants.Mine; flags = 0;
            // his friend has a giant on the line: behind him, and both hands at it
            if (line) { to = me.pos - me.Fwd * 1.9f; walks = Flat(to, pos) > .5f; v = JerryMind.Foot; if (!walks) { flags |= JerryAt.Hauls; a += Turn(a, me.a) * (1 - Mathf.Exp(-8 * dt)); Line("line", false); } } Hold_(line && !walks);
            if (walks) { if (sees.rides && !body.Mounted) v = Mathf.Min(v, JerryMind.Fast); if (stuck > .7f && !onTrail && p.foe < 0 && order != JerryOrder.Wait) { onTrail = true; trail.Join(pos.x, pos.y, pos.z); stuck = 0; } float tx = 0, ty = 0, tz = 0; onTrail = onTrail && Flat(pos, me.pos) > 2.2f && trail.Next(pos.x, pos.z, out tx, out ty, out tz); if (onTrail) { to = new Vector3(tx, ty, tz); v = Mathf.Max(v, me.speed + .5f); } Walk(to, v, dt, onTrail); }
            else { speed = Mathf.Lerp(speed, 0, 1 - Mathf.Exp(-12 * dt)); if (speed < .05f) speed = 0; stuck = Mathf.Max(0, stuck - dt); var g = pos; Keep(ref g); pos.y = Mathf.Lerp(pos.y, g.y, 1 - Mathf.Exp(-14 * dt)); }
            // never inside anybody
            var s = pos - me.pos; s.y = 0; float m = s.magnitude; if (!line && m < .62f && Mathf.Abs(pos.y - me.pos.y) < 1.5f) { pos += (m > .01f ? s / m : Dir(me.a + 1.57f)) * (.62f - m) * Mathf.Min(1, 10 * dt); } foreach (var f in Fight.Foes) { if (!f.Hittable) continue; s = pos - f.pos; s.y = 0; m = s.magnitude; float w = f.r + .35f; if (m < w && m > .01f) pos += s / m * (w - m) * Mathf.Min(1, 12 * dt); }
            if (!acts && !line) { if (p.turns) a += Turn(a, p.face) * (1 - Mathf.Exp(-10 * dt)); else if (speed > .4f) a += Turn(a, Yaw(to - pos)) * (1 - Mathf.Exp(-10 * dt)); else if (p.does == JerryDoes.Fire || p.does == JerryDoes.Fish) a += Turn(a, Yaw(water - pos)) * (1 - Mathf.Exp(-6 * dt)); else if (p.does == JerryDoes.Look) a += Mathf.Sin(clock * .33f) * .25f * dt; }
        }
        static void Hold_(bool on) { Giants.JerryHolds(on, W != null ? W.habits.line : 0); }
        static int Mine_()
        {
            int f = flags & JerryAt.Hauls; var p = mind.Plan; if (mind.Down) return JerryAt.Lies; bool armed = place >= 4000 || fighting || body.Move != null || P.drawn || !P.peace; if (armed) f |= JerryAt.Armed; if (mind.Blocking && body.Move == null) f |= JerryAt.Blocks | JerryAt.Armed; if (f == 0 && p.does == JerryDoes.Fire) f |= JerryAt.Sits; if (f == 0 && p.does == JerryDoes.Fish) f |= JerryAt.Fishes; if (sees.rides && place == 0) f |= JerryAt.Rides; return f;
        }
        static void Show(int f, float real) { if (body == null) return; if (Between) speed = 0; flagsNow = f; body.Tick(pos, a, speed, f, water, real); } static int flagsNow;

        // ---- a hand for him ----
        static void Keys()
        {
            OrderKeys(); var me = P; if (ph == Ph.Here && mind.Down && body != null && !me.down && !Hud.Open && clock > fell + .6f && mind.DownLeft > W.habits.helped && Flat(me.pos, pos) < 2.2f && Game.I.here == null && In.Down(Act.Use)) { me.Bow = .55f; HelpUp(MyName); }
        }
        internal static void HelpUp(string who) { if (ph != Ph.Here || mind == null || !mind.Down) return; mind.Help(); helped = true; Sfx.Play("mt_cloth_l", .4f, 1, pos); if (outing != null) outing.Ups++; Line("helped", true); }

        // ---- what he says ----
        static bool Quiet { get { return PlayerPrefs.GetInt("spire.jerry.quiet", 0) == 1; } set { PlayerPrefs.SetInt("spire.jerry.quiet", value ? 1 : 0); PlayerPrefs.Save(); } }
        static void Line(string when, bool isNews) { if (body == null || tongue == null || Quiet) return; int i = tongue.Pick(when, Time.unscaledTimeAsDouble, isNews); if (i < 0) return; body.Say(W.lines[i].say); SayOn(i); }
    }
}
