// The others see your horse, and you see theirs (Felix, 30 December; Owen: "Other players cant see my horse"). Done the way of PetsSeen.cs:
// a small word to those near when something changes (SteedSeenCore.cs), and they draw it. A ridden horse stands under its rider: his place comes
// with everything else twenty times a second, and since today it is the place of the saddle (NetPlay.Stand, marked NET-STEED), so that he sits
// right, rises with a jump and slides up when he gets on. A horse that comes when called or waits is led after the places the word gives.
// It is only to be seen: nobody can push it or ride it. A game that does not know this file reads over the word and sees the rider sit a little
// more truly than before. Hoofbeats of others are quiet and only near.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class SteedSeen
    {
        class Other { public SteedWord w; public bool any; public Quad q; public int coat = -1, cloth = -1, own = -1, jumps; public Vector3 p, to, off; public float a, yaw, sp, y, jump = -1, heard, beat = 1; public bool placed; }
        static readonly Dictionary<int, Other> others = new Dictionary<int, Other>(); static NetRoom room; static float sendAt; static string sent = "-1"; static Vector3 sentP; static int jumps; static bool inAir; const float Near = 60, Lost = 4.5f; /* NET-WORDS: was 3.2 */
        static bool City { get { return Game.Now == Mode.City && !Cave.On && !Inside.On && !Inn.In; } }
        static bool Place(NetPeer q, out Vector3 at) { at = Vector3.zero; if (q == null || q.last == null || (q.last.flags & 1024) != 0 || !City || q.last.place != 0) return false; at = new Vector3(q.last.x, q.last.y, q.last.z); return true; }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; } static int I(float v) { return Mathf.RoundToInt(v); } static Vector3 Dir(float a) { return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }
        /// TWO: the horse somebody else rides, as this PC draws it (TwoUp.cs)
        public static bool Ridden(int id, out Quad q, out Vector3 p, out float a, out float sp, out float y) { Other o; if (others.Count > 0 && others.TryGetValue(id, out o) && o.q != null && o.w.state == 1 && o.placed) { q = o.q; p = o.p; a = o.a; sp = o.sp; y = o.y; return true; } q = null; p = Vector3.zero; a = sp = y = 0; return false; }
        /// how much higher the name of somebody stands who sits on a horse (NetPlay.OnGUI)
        public static float Lift(int id) { if (TwoUp.Rides(id)) return 1.3f; /* TWO: over the name of the one in front */ Other o; return others.Count > 0 && others.TryGetValue(id, out o) && o.q != null && o.w.state == 1 ? .95f : 0; }

        // ---- mine ----
        static void Mine(float T)
        {
            int st; HorseS s; Vector3 p; float a, jump; bool graze; bool on = Steed.Seen(out st, out s, out p, out a, out jump, out graze) && City; if (on && jump >= 0 && !inAir) jumps = (jumps + 1) % 1000; inAir = on && jump >= 0;
            var w = new SteedWord { state = on ? st : -1 }; if (on) { w.coat = s.coat; w.cloth = s.cloth; w.own = ReferenceEquals(s, SteedSpirit.Lull) ? 1 : 0; w.x = I(p.x * 100); w.z = I(p.z * 100); w.y = I(p.y * 100); w.turn = I(NetSnap.Wrap(a) * 100); w.jumps = jumps; w.graze = graze ? 1 : 0; }
            // what counts as news: another state, another horse, a jump. The place of a ridden horse is no news: the rider's place says it
            string head = on ? st + "|" + w.coat + "|" + w.cloth + "|" + w.own + "|" + jumps + "|" + w.graze : "-1"; bool news = head != sent; if (!news && (!on || T < sendAt)) return; if (!on && sent == "-1") return;
            string m = w.Write(); var at = on ? p : sentP; int n = 0; foreach (var q in room.Peers.Values) { Vector3 he; if (n < 12 && Place(q, out he) && Flat(he, at) < Near) { n++; SeenWords.Tell(room, q.id, m, news); /* NET-WORDS: one budget for all such words (SeenWords.cs) */ } }
            sendAt = T + (on && st == 0 && Flat(p, sentP) > .15f ? .3f : 1); sentP = p; sent = head;
        }

        // ---- theirs ----
        static void Told(NetPeer q, string m)
        {
            if (!SteedWord.Is(m)) return; SteedWord w; if (!SteedWord.Read(m, out w)) return; Other o; others.TryGetValue(q.id, out o); if (w.state < 0) { if (o != null) Go(o); return; }
            Vector3 his; if (!Place(q, out his)) return; var at = new Vector3(w.x / 100f, w.y / 100f, w.z / 100f); if (Flat(his, at) > 100) return; if (o == null) { if (others.Count > 15) return; others[q.id] = o = new Other(); }
            if (o.q == null || o.coat != w.coat || o.cloth != w.cloth || o.own != w.own) { Go(o); o.q = Steed.MakeFor(w.coat, w.cloth, w.own == 1); if (o.q == null) return; o.coat = w.coat; o.cloth = w.cloth; o.own = w.own; o.p = at; o.a = w.turn / 100f; o.jumps = w.jumps; o.placed = false; o.sp = 0; }
            if (w.jumps != o.jumps) { o.jumps = w.jumps; if (o.jump < 0) o.jump = 0; } o.w = w; o.any = true; o.to = at; o.yaw = w.turn / 100f; o.heard = Time.unscaledTime;
        }
        static void Go(Other o) { if (o.q != null) o.q.Destroy(); o.q = null; o.coat = -1; o.any = false; }
        static float Ground(Vector3 p) { var g = p; Game.I.Keep(ref g); return g.y; }
        static readonly List<int> gone = new List<int>();
        static void Theirs(float T, float dt)
        {
            gone.Clear(); var me = Game.I.hero; foreach (var e in others)
            {
                var o = e.Value; NetPeer q; Vector3 he = Vector3.zero; bool there = room.Peers.TryGetValue(e.Key, out q) && Place(q, out he); if (o.q != null && (!there || T > o.heard + Lost)) Go(o); if (o.q == null) { gone.Add(e.Key); continue; }
                Vector3? seat = NetPlay.I ? NetPlay.I.Where(e.Key) : null; bool rides = o.w.state == 1 && (q.last.flags & SteedWord.Rides) != 0 && seat.HasValue; var was = o.p;
                if (rides)
                {
                    // under the rider: his place is the saddle's, so the horse stands that much behind and below
                    var s = seat.Value; var want = new Vector3(s.x - o.off.x, o.p.y, s.z - o.off.z); bool leap = !o.placed || Flat(want, o.p) > 6; o.p.x = want.x; o.p.z = want.z; float gy = Ground(o.p); o.p.y = leap || Mathf.Abs(gy - o.p.y) > 3 ? gy : Mathf.Lerp(o.p.y, gy, 1 - Mathf.Exp(-30 * dt));
                    float up = s.y - o.p.y; o.y = o.jump >= 0 || up > .2f ? Mathf.Max(0, up) : 0; var d = o.p - was; d.y = 0; float v = leap ? 0 : d.magnitude / Mathf.Max(dt, .001f); o.sp = Mathf.Lerp(o.sp, Mathf.Min(v, 18), 1 - Mathf.Exp(-6 * dt)); if (o.sp < .25f) o.sp = 0;
                    float t = o.sp > 1.2f && d.sqrMagnitude > 1e-6f ? Mathf.Atan2(d.x, d.z) : leap ? o.yaw : o.a; if (leap) o.a = t; else o.a += Mathf.DeltaAngle(o.a * Mathf.Rad2Deg, t * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-10 * dt)); o.placed = true;
                }
                else if (o.w.state == 0)
                {
                    // it comes or waits: on towards where it was last heard of, faster when it falls behind
                    float D = Flat(o.p, o.to); if (D > 14 || !o.placed) { o.p = o.to; D = 0; o.a = o.yaw; o.placed = true; } float want = D < .06f ? 0 : Mathf.Clamp(D / .34f, .8f, 14); o.sp = Mathf.Lerp(o.sp, want, 1 - Mathf.Exp(-10 * dt)); var d = o.to - o.p; d.y = 0; if (D > .001f) o.p += d / D * Mathf.Min(D, o.sp * dt); if (D < .06f) o.sp = 0;
                    float gy = Ground(o.p); o.p.y = Mathf.Abs(gy - o.p.y) > 3 ? gy : Mathf.Lerp(o.p.y, gy, 1 - Mathf.Exp(-14 * dt)); o.y = 0; float t = D > .3f ? Mathf.Atan2(d.x, d.z) : o.yaw; o.a += Mathf.DeltaAngle(o.a * Mathf.Rad2Deg, t * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-9 * dt)); if (o.w.graze == 1 && o.sp <= 0) o.q.Set("graze");
                }
                else { o.sp = Mathf.Max(0, o.sp - 12 * dt); o.y = 0; if (!o.placed) { o.p = o.to; o.a = o.yaw; o.placed = true; } o.p.y = Ground(o.p); } // somebody gets on or off: it stands
                if (o.jump >= 0) { o.jump += dt / 1.02f; if (o.jump >= 1) o.jump = -1; }
                // up and down hill it stands along the ground, as one's own does
                float tilt = 0; if (Isle.I && Isle.Outside(o.p)) { var fw = Dir(o.a) * .7f; tilt = Mathf.Clamp(-Mathf.Atan2(Wild.Y(o.p.x + fw.x, o.p.z + fw.z) - Wild.Y(o.p.x - fw.x, o.p.z - fw.z), 1.4f) * Mathf.Rad2Deg, -28, 28); } o.q.pitch = Mathf.Lerp(o.q.pitch, tilt, 1 - Mathf.Exp(-(o.y > 0 ? 4 : 11) * dt));
                o.q.Show(true); o.q.Tick(o.p + Vector3.up * o.y, o.a, o.sp, dt, o.jump); var sd = o.q.Saddle - o.p; sd.y = 0; if (sd.sqrMagnitude < 4) o.off = sd;
                // hoofbeats: quiet, and only near
                if (o.sp > 1 && o.y <= 0 && me != null && Flat(me.pos, o.p) < 26) { o.beat -= dt * (o.sp > 8 ? 5.4f : o.sp > 2.4f ? 4 : 3); if (o.beat <= 0) { o.beat = 1; Sfx.Play(Isle.I && Isle.Outside(o.p) ? "hoofg" : "hoof", Mathf.Clamp(.35f + o.sp * .03f, .3f, .8f) * .4f, Random.Range(.88f, 1.1f), o.p); if (o.sp > 9) Fx.Dust(o.p - Dir(o.a) * .6f, 2, 1.2f, .42f); } }
            }
            foreach (int id in gone) others.Remove(id);
        }
        static void Clear() { foreach (var o in others.Values) Go(o); others.Clear(); sent = "-1"; sendAt = 0; inAir = false; }

        [DefaultExecutionOrder(215)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { others.Clear(); room = null; sent = "-1"; sendAt = 0; if (Application.isBatchMode) return; var g = new GameObject("Horses of the others"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            void LateUpdate() { var r = NetPlay.Live; if (r != room) { if (room != null) room.Told -= Told; Clear(); room = r; if (room != null) room.Told += Told; } if (room == null || Game.I == null || Game.I.hero == null) return; Mine(Time.unscaledTime); SeenWords.Pump(room); /* NET-WORDS */ Theirs(Time.unscaledTime, Mathf.Min(Time.deltaTime, .05f)); }
            void OnDestroy() { if (room != null) room.Told -= Told; room = null; Clear(); }
        }
    }
}
