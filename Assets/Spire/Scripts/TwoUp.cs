// Two on one horse, the Unity side (Kit, 31 December; Owen: "One player steers, the other one fights."). The rules and the words are in TwoCore.cs.
// In front: on a horse that stands, look at somebody near and press E. Behind: E says yes, one walks up and climbs on; then the camera, the blows and the abilities are one's own, the way
// is the horse's. J gets either of them off, a blow in the open land throws both.
// The place of the one behind is on every PC the croup of the horse of the one in front, as that PC draws it (Place): there are no two places that could drift apart.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class TwoUp
    {
        enum Ph { No, Come, Up, Sit, Down } const float Thigh = -1.15f, Wide = .80f, Knee = 1.35f, Up1 = 1.05f, Down1 = .86f, Rise = .13f, Near = 60; const int Indoors = 1024 | InsideRule.Indoors;
        static Ph ph; static float t, lost, side = 1; static TwoTalk talk; static NetRoom room; static double Now { get { return Time.unscaledTimeAsDouble; } } static string word = ""; static bool own;
        static readonly float[] pose = new float[29]; static Vector3 seat, ground, put; static float yaw, hip, speed, tilt; static bool there;
        /// this hero is up behind somebody (also while he climbs)
        public static bool Behind { get { return ph > Ph.Come; } } public static bool Ready { get { return ph == Ph.Sit; } } /// so much higher sits his chest than on foot: only for where light and missiles begin. What hits him and whom he hits is reckoned from the ground, as on foot
        public static float High { get { return ph == Ph.Sit ? .85f : 0; } } public static float Speed { get { return speed; } } public static float Yaw { get { return yaw; } }
        /// this hero steers for two, and the other one is not up yet
        public static bool Carries { get { return talk != null && talk.Carries; } } static float board; public static bool Boards { get { return Carries && Now - talk.Since < 5 && board < 1.15f; } }

        // ---- what one sees of the others ----
        static TwoSees Sees(int id)
        {
            NetPeer p; var me = Fight.P; if (room == null || me == null || !room.Peers.TryGetValue(id, out p) || p.last == null) return new TwoSees(); var s = p.last; float x = s.x - me.pos.x, z = s.z - me.pos.z;
            return new TwoSees { here = Game.Now == Mode.City && s.place == 0 && (s.flags & (Indoors | BoatWord.Aboard)) == 0, rides = (s.flags & SteedWord.Rides) != 0, live = NetRoom.Now - p.heard < 2500, far = Mathf.Sqrt(x * x + z * z) };
        }
        static string Name(int id) { NetPeer p; return room != null && room.Peers.TryGetValue(id, out p) && p.name != "" ? p.name : "Your companion"; }
        static bool Out { get { return Game.Now == Mode.City && !Cave.On && !Inside.On && !Inside.Auto && !Inn.In; } }
        static bool Foot { get { var me = Fight.P; return me != null && Out && ph == Ph.No && !me.down && me.hurt <= 0 && me.height <= 0 && !Steed.Riding && !Afloat.On && Folk.Sitting == null && !Acts.On; } }
        static bool Stay { get { var me = Fight.P; return me != null && Out && !me.down && !Afloat.On && lost < 3; } }
        static bool Reins { get { Quad q; Vector3 p; float a, y; return Out && Steed.Room(out q, out p, out a, out y); } }

        // ---- the words ----
        static void Tell(int id, string m, bool news) { if (room != null) SeenWords.Tell(room, id, m, news); }
        static void ToNear(string m, bool news) { var me = Fight.P; if (room == null || me == null) return; int n = 0; foreach (var p in room.Peers.Values) { if (p.last == null || p.last.place != 0 || talk != null && p.id == talk.Other) continue; float x = p.last.x - me.pos.x, z = p.last.z - me.pos.z; if (x * x + z * z < Near * Near && n++ < 12) SeenWords.Tell(room, p.id, m, news); } }
        static void Told(NetPeer p, string m) { if (talk != null && TwoWord.Is(m)) { talk.Me = room.Me; talk.Hear(p.id, m, Now, Reins, Foot); } }
        static void Left(NetPeer p) { if (talk != null) talk.Left(p.id, Now); guests.Remove(p.id); }
        static void Began()
        {
            var me = Fight.P; if (talk.Carries) { board = 0; Hud.Note(Name(talk.Other) + " climbs up behind you", 2.4f); return; } if (me == null) return;
            Acts.Stop(); Folk.Sitting = null; Fight.Lock = null; me.drawn = false; ph = Ph.Come; t = 0; lost = 0; there = false; speed = 0; guide = null; Hud.Note(Name(talk.Other) + " steers, you fight. " + MKeys.Names[(int)MKey.Book] + " gets you off", 4);
        }
        static void Ended(TwoIs was, int who, TwoEnd why)
        {
            if (was == TwoIs.Carries && why == TwoEnd.Thrown && !own && Steed.Reins) Steed.Off(); if (!own && !(was == TwoIs.Carries && why == TwoEnd.Off && !Steed.Reins)) { string s = TwoRules.Says(why, was == TwoIs.Carries || was == TwoIs.Asks, Name(who)); if (s != "") Hud.Note(s, 2); }
            if (was != TwoIs.Sits || ph == Ph.No || ph == Ph.Down) return; if (ph == Ph.Come) { ph = Ph.No; return; } if (why == TwoEnd.Thrown || why == TwoEnd.Place) Land(why == TwoEnd.Thrown || Out); else { ph = Ph.Down; t = 0; Side(); }
        }

        // ---- getting off ----
        /// the key: down from behind the saddle
        public static void Down() { if (talk == null) { ph = Ph.No; return; } if (ph == Ph.No || ph == Ph.Down) return; own = true; talk.Off(Now); own = false; if (ph != Ph.No && ph != Ph.Down) { ph = Ph.Down; t = 0; Side(); } }
        public static bool Comes { get { return ph == Ph.Come; } }
        /// off at once, whatever the reason (a blow, a door, another place). For the one in front only a blow matters: that he is off is seen by itself
        public static void Dropped(bool thrown) { if (talk == null) return; own = true; if (ph != Ph.No) { if (ph != Ph.Come) Land(true); ph = Ph.No; if (talk.Sits) talk.Off(Now, thrown); } else if (thrown && talk.Carries) talk.Off(Now, true); own = false; }
        // the side with more room
        static void Side() { var s = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); if (!Steed.Clear(ground + s * .95f * side) && Steed.Clear(ground - s * .95f * side)) side = -side; }
        static void Land(bool move) { ph = Ph.No; speed = 0; var me = Fight.P; if (!move || me == null || !there) return; Side(); var q = ground + new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)) * .95f * side; Game.I.Keep(ref q); me.pos = q; me.velocity = Vector3.zero; me.height = me.vy = 0; }

        // ---- the horse, as this PC has it. ahead: where it will stand when it is drawn in this picture ----
        static bool Horse(int owner, bool ahead, out Vector3 croup, out Vector3 foot, out float a, out float sp, out float y, out float lean)
        {
            Quad q; Vector3 p; sp = 0; lean = 0; croup = foot = Vector3.zero; if (room != null && owner == room.Me) { if (!Steed.Room(out q, out p, out a, out y)) return false; sp = Steed.Speed; }
            else { if (!SteedSeen.Ridden(owner, out q, out p, out a, out sp, out y) || !q.Two) return false; NetPeer r; Vector3? at = ahead && NetPlay.I ? NetPlay.I.Where(owner) : null; if (at.HasValue && room.Peers.TryGetValue(owner, out r)) { var s = r.At(NetRoom.Now); var d = new Vector3(s.x - at.Value.x, 0, s.z - at.Value.z); if (d.sqrMagnitude < 4) { p += d; croup = d; } } }
            croup += q.Croup; foot = p; lean = q.Tilt; return true;
        }

        // ---- the one behind, on his own PC (Hero.Pillion) ----
        static Vector3? guide; /// the way to the horse, while he goes there
        public static Vector3? Lead(Vector3 pos) { return ph == Ph.Come && guide.HasValue ? guide : (Vector3?)null; }
        static float E(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static bool Saddle_() { Vector3 c, f; float a, sp, y, l; if (!Horse(talk.Other, true, out c, out f, out a, out sp, out y, out l)) return false; seat = new Vector3(c.x, f.y + y, c.z); ground = new Vector3(c.x, f.y, c.z); hip = c.y - seat.y + Rise; yaw = a; speed = sp; tilt = l; there = true; return true; }
        // while he walks there; once a picture
        static void Come(float dt)
        {
            var me = Fight.P; t += dt; if (Saddle_()) lost = 0; else { lost += dt; guide = null; return; } var s = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); if (guide == null) side = Vector3.Dot(me.pos - ground, s) >= 0 ? 1 : -1; var d = ground + s * .85f * side - me.pos; d.y = 0; float D = d.magnitude; if (D < .45f || t > 2.6f) { ph = Ph.Up; t = 0; guide = null; Sfx.Play("mt_cloth_l", .4f); return; } guide = d / D;
        }
        /// one step of the hero up there: his place, how he sits, which way the horse goes. false: he is down again
        public static bool Step(Hero me, float dt, out float[] p, out float body, out float rate, out bool sits)
        {
            p = pose; body = yaw; rate = 18; sits = false; if (ph <= Ph.Come) return false; t += dt; if (ph != Ph.Down) { if (talk == null) { Land(true); return false; } if (Saddle_()) lost = 0; else lost += dt; } if (!there) { if (lost > 1) { ph = Ph.No; return false; } seat = ground = me.pos; hip = .98f; }
            float u = 1; if (ph == Ph.Up) { u = Mathf.Clamp01(t / Up1); if (u >= 1) ph = Ph.Sit; } else if (ph == Ph.Down) { u = 1 - Mathf.Clamp01(t / Down1); if (u <= 0) { Land(true); me.a = yaw; return false; } }
            sits = ph == Ph.Sit; body = yaw; Sit(p, hip, tilt, speed); var at = seat; if (u < 1) Climb(p, u, ref at, ref body); me.pos = new Vector3(ground.x, ground.y, ground.z); if (!sits) me.a = body; Steed.Seat = put = at; rate = u < 1 ? 26 : speed > 5 ? 30 : 18; return true;
        }
        static float Leg(float[] p, int i) { return (.45f * Mathf.Cos(p[i]) + .45f * Mathf.Cos(p[i] + p[i + 3])) * Mathf.Cos(p[i + 2]); }
        // he sits on the croup: legs hang wide, hands at the hips of the one in front. high: his hips over the ground
        static void Sit(float[] p, float high, float lean, float v)
        {
            System.Array.Clear(p, 0, 29); float fast = Mathf.InverseLerp(10, 13, v), go = Mathf.InverseLerp(2, 6, v), beat = Mathf.Sin(Time.time * (v > 6 ? 16 : 12)); p[1] = lean * .72f + .04f + fast * .08f; p[4] = .08f + fast * .16f + go * .03f * beat; p[7] = -.06f - lean * .3f - fast * .14f; p[10] = p[14] = -.80f; p[12] = -.06f; p[16] = .06f; p[13] = p[17] = -.70f;
            p[18] = p[22] = Thigh; p[20] = -Wide; p[24] = Wide; p[21] = p[25] = Knee; p[26] = 1.45f; p[0] = high + go * .015f * Mathf.Max(0, beat) - (Leg(p, 18) + .05f);
        }
        // foot against the flank, up, the other leg over the croup: the climb of Steed.cs, for this seat. Backwards it is the way down
        static readonly float[] stand = new float[29];
        static void Climb(float[] p, float u, ref Vector3 at, ref float body)
        {
            var s = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); float k1 = E(.20f, .62f, u), k2 = E(.42f, .84f, u), turn = E(.16f, .70f, u), n = E(.10f, .26f, u), far = E(.62f, .92f, u), swing = Mathf.Sin(Mathf.PI * E(.34f, .90f, u)), h = Mathf.Lerp(.98f, hip, k1) + .10f * Mathf.Sin(Mathf.PI * k2); at = Vector3.Lerp(ground + s * .80f * side, at, k2); body = yaw - side * Mathf.PI / 2 * (1 - turn);
            var q = stand; System.Array.Clear(q, 0, 29); /* the leg nearer to the horse's head goes up first, the other one swings over the croup, or it would sweep the one in front off his saddle */ int L = side > 0 ? 18 : 22, R = side > 0 ? 22 : 18; float z = side > 0 ? -1 : 1; q[1] = .05f; q[4] = .10f + .3f * swing; q[7] = -.2f * swing; q[10] = q[14] = -1.4f; q[13] = q[17] = -.7f; q[26] = 1.45f; float e = E(.78f, 1, u); for (int i = 0; i < 29; i++) p[i] = Mathf.Lerp(q[i], p[i], e);
            p[L] = Mathf.Lerp(0, Thigh, n); p[L + 2] = Mathf.Lerp(0, Wide * z, k2); p[L + 3] = Mathf.Lerp(.06f, Mathf.Lerp(1.6f, Knee, k2), n); p[R] = Mathf.Lerp(0, .62f, E(.22f, .48f, u)) - (.62f - Thigh) * far; p[R + 2] = -z * (.06f + 1.2f * swing) * (1 - far) - z * Wide * far; p[R + 3] = .06f + (Knee - .06f) * far + .3f * swing; p[0] = h - (Mathf.Max(Leg(p, 18), Leg(p, 22)) + .05f);
        }
        /// arms, weapon and the lean of the chest out of another pose
        public static void Arms(float[] p, float[] from) { for (int i = 10; i < 18; i++) p[i] = from[i]; for (int i = 26; i < 29; i++) p[i] = from[i]; p[4] = Mathf.Clamp(from[4], -.2f, .5f); }
        /// the chest turns to where he looks, the head a little further. turned: how far the pose turns the chest by itself
        public static void Look(float[] p, float to, float turned) { float head, w = TwoRules.Twist(Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad, out head); p[5] = turned - w; p[8] = -head; }

        // ---- the others: whoever sits behind somebody is drawn on that horse (NetPlay.Others) ----
        class Guest { public float up; public Vector3 put; public bool on; public int seen; } static readonly Dictionary<int, Guest> guests = new Dictionary<int, Guest>();
        /// on = true: at and yaw are the place on the horse
        public static bool Place(int id, ref Vector3 at, ref float body)
        {
            if (talk == null) return false; Guest g; guests.TryGetValue(id, out g); double since; int o = talk.OwnerOf(id, Now, out since); NetPeer p; bool up = o != 0 && room.Peers.TryGetValue(id, out p) && p.last != null && (p.last.flags & SteedWord.Rides) != 0; if (!up) { if (g != null) { g.up = 0; g.on = false; } return false; }
            if (g == null) guests[id] = g = new Guest(); g.up += Time.deltaTime; Vector3 c, f; float a, sp, y, l; if (!Horse(o, true, out c, out f, out a, out sp, out y, out l)) { g.on = false; return false; }
            // while he climbs he is where he says he is; then he belongs to the horse
            float k = E(.9f, 1.5f, g.up); var to = new Vector3(c.x, f.y + y, c.z); if ((to - at).sqrMagnitude > 36) k = 1; g.put = to; g.on = k >= 1; at = Vector3.Lerp(at, to, k); body += Mathf.DeltaAngle(body * Mathf.Rad2Deg, a * Mathf.Rad2Deg) * Mathf.Deg2Rad * k; return true;
        }
        /// he sits behind somebody (his name stands higher)
        public static bool Rides(int id) { Guest g; return guests.Count > 0 && guests.TryGetValue(id, out g) && g.up > 0; }
        // the horses of the others are drawn at the very end of a picture: whoever sits on one is moved with it, or he would lag behind by one picture
        static void Settle()
        {
            Vector3 c, f; float a, sp, y, l; foreach (var e in guests) { var g = e.Value; if (!g.on) continue; double s; int o = talk.OwnerOf(e.Key, Now, out s); var r = NetPlay.I ? NetPlay.I.RigOf(e.Key) : null; if (o == 0 || o == room.Me || r == null || !Horse(o, false, out c, out f, out a, out sp, out y, out l)) continue; Move(r, new Vector3(c.x, f.y + y, c.z) - g.put); }
            var me = Fight.P; if (me != null && ph == Ph.Sit && Horse(talk.Other, false, out c, out f, out a, out sp, out y, out l)) Move(me.rig, new Vector3(c.x, f.y + y, c.z) - put);
        }
        static void Move(Rig r, Vector3 d) { if (d.sqrMagnitude < 2 && r.root) r.root.position += d; }

        // ---- asking: the words at the bottom of the screen, and E (from Steed.Tick, so that it comes after everything else that offers E) ----
        static readonly Spot ask = new Spot { r = 30, go = () => { if (talk != null && aim != 0) { string n = Name(aim); if (talk.Ask(aim, Now, Reins)) Hud.Note("You ask " + n + " to ride along", 2.4f); } } }, yes = new Spot { r = 30, go = () => { if (talk != null) talk.Yes(Now, Foot); } }; static int aim, said, asked; static float look;
        public static void Offer(Hero me)
        {
            if (talk == null || me == null || Hud.Open || room.State != NetState.On) return; if (talk.Asker != 0) { if (asked != talk.Asker) { asked = talk.Asker; yes.say = "Climb up behind " + Name(asked); Sfx.Play("tick", .5f); } yes.p = me.pos; Wild.Here = yes; return; } asked = 0;
            if (!Steed.Reins) { aim = 0; return; } look -= Time.deltaTime; if (look <= 0)
            {
                look = .2f; aim = 0; if (Steed.Speed < 2.5f && Reins) { var w = Cam.Look; w.y = 0; w.Normalize(); float best = .5f; foreach (var p in room.Peers.Values) { var s = Sees(p.id); if (!s.here || s.rides || s.far > TwoTalk.AskFar || !talk.MayAsk(p.id, Now)) continue; var d = new Vector3(p.last.x, 0, p.last.z) - Flat(Cam.Eye); float m = d.magnitude, c = m > .01f ? Vector3.Dot(d / m, w) : 0; if (c > best) { best = c; aim = p.id; } } }
                if (aim != 0 && aim != said) { said = aim; ask.say = "Take " + Name(aim) + " up behind you"; }
            }
            if (aim != 0) { ask.p = me.pos; Wild.Here = ask; }
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // ---- with one PC only: a pretended player (TwoStand.cs), from the developer menu ----
        static TwoStand stand_; public static int Trying { get; private set; }
        /// 0 off, 1 he stands beside you and climbs up behind you, 2 he sits on a horse, asks you and rides a circle
        public static void Try(int how)
        {
            if (!Dev.Allowed) return; if (how == Trying) how = 0; bool was = Trying != 0; Steed.Off(); Trying = how; stand_ = null; if (how == 0) { if (was) NetPlay.Usually(); return; }
            NetPlay.Join(() => stand_ = new TwoStand(how == 2, (x, z) => { var q = new Vector3(x, 0, z); if (Game.I) Game.I.Keep(ref q); return q.y; }, Pretend, TwoTalk.Start(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()))); Hud.Note(how == 1 ? "Call your horse (J), get on, look at the stand-in and press E" : "Wait a moment: the stand-in asks you. Press E", 5);
        }
        internal /* RACE: RaceStand.cs sits the same way */ static void Pretend(int kind, float[] p)
        {
            if (kind == 0) { System.Array.Clear(p, 0, 29); p[10] = p[14] = .05f; p[12] = -.14f; p[16] = .14f; p[13] = p[17] = -.2f; p[20] = -.05f; p[24] = .05f; p[26] = 1.45f; return; } float high = 1.78f; Quad q; Vector3 at; float a, sp, y;
            if (kind == 2) { if (Steed.Room(out q, out at, out a, out y)) high = q.Croup.y - at.y - y + Rise; } else if (SteedSeen.Ridden(TwoStand.Him, out q, out at, out a, out sp, out y)) high = q.Saddle.y - at.y - y + Rise; Sit(p, high, 0, 0);
        }

        [DefaultExecutionOrder(218)] // after the horses of the others (SteedSeen 215)
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { Forget(); talk = null; room = null; stand_ = null; Trying = 0; if (Application.isBatchMode) return; var g = new GameObject("Two on one horse"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            static void Forget() { ph = Ph.No; guests.Clear(); aim = said = asked = 0; board = 0; speed = 0; }
            static void Unbind() { if (talk != null) { talk.Clear(Now); talk = null; } if (room != null) { room.Told -= Told; room.Left -= Left; } room = null; if (Behind) Land(true); Forget(); }
            void LateUpdate()
            {
                if (stand_ != null) stand_.Tick(); var r = NetPlay.Live; if (r != room) { Unbind(); room = r; if (room != null) { talk = new TwoTalk(Tell, ToNear, Sees, TwoTalk.Start(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds())); talk.Began += Began; talk.Ended += Ended; room.Told += Told; room.Left += Left; } }
                if (room == null || Fight.P == null) return; float dt = Mathf.Min(Time.deltaTime, .1f); talk.Me = room.Me; talk.Tick(Now, Reins, Foot, Stay); if (talk.Carries && Sees(talk.Other).rides) board += dt; if (ph == Ph.Come) Come(dt); SeenWords.Pump(room); Settle();
            }
            void OnDestroy() { Unbind(); }
        }
    }

    public static partial class Hud
    {
        /// developer menu, page Pets
        static void DevTwo(float X, ref float y, float ww)
        {
#if UNITY_EDITOR
            int q = Row(X, ref y, ww, new[] { "A stand-in rides behind me", "I ride behind a stand-in" }, TwoUp.Trying - 1, 2); if (q >= 0) { int how = q + 1; Game.Next = () => { Show(Panel.None); TwoUp.Try(how); }; }
#endif
        }
    }
}
