// The others see you in your boat, and you see them in theirs (Felix, 30 December). By the recipe of the horse (SteedSeen.cs): a small word through
// SeenWords when something changes and once a second (BoatSeenCore.cs), and the boat itself is drawn under its sailor, whose place comes with
// everything else. The six boats of the Broadmere are on every PC, so it is the same boat that moves, and it lies for everybody where it was left;
// who left one says so every few seconds while he is at the lake, for those who come later. A boat somebody else is in cannot be taken; if two take
// the same one in the same moment, the one with the higher number steps out again. Old games read over the word.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class BoatSeen
    {
        class Other { public BoatWord w; public Vector3 p, off; public float a, v, om, heard; public bool placed, leads; }
        static readonly Dictionary<int, Other> others = new Dictionary<int, Other>(); static NetRoom room; static float sendAt; static string sent = ""; static int last = -1; static Vector3 sentP; const float Near = 90, Lost = 4.5f;
        static bool Lake { get { var h = Game.I.hero; return Game.Now == Mode.City && Isle.I && !Cave.On && !Inside.On && h.pos.z < -900; } }
        static bool Place(NetPeer q, out Vector3 at) { at = Vector3.zero; if (q == null || q.last == null || (q.last.flags & 1024) != 0 || q.last.place != 0) return false; at = new Vector3(q.last.x, q.last.y, q.last.z); return true; }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; } static int I(float v) { return Mathf.RoundToInt(v); }
        /// somebody else is in this boat (Afloat does not offer it then)
        public static bool Taken(int which) { foreach (var o in others.Values) if (o.w.state == 1 && o.w.which == which) return true; return false; }

        // ---- mine ----
        static void Mine(float T)
        {
            Vector3 p; float a, v, om; int i = Lake ? Afloat.Mine : -1; bool on = i >= 0; if (on) last = i; else if (last >= 0 && (!Lake || Taken(last))) last = -1; int k = on ? i : last; if (k < 0 || !Afloat.Told(k, out p, out a, out v, out om)) { sent = ""; return; }
            string head = (on ? "1|" : "0|") + k; bool news = head != sent; if (!news && T < sendAt) return; var w = new BoatWord { state = on ? 1 : 0, which = k, x = I(p.x * 100), z = I(p.z * 100), turn = I(NetSnap.Wrap(a) * 100), speed = I(Mathf.Clamp(v, 0, 20) * 100), veer = I(Mathf.Clamp(om, -3, 3) * 100) };
            string m = w.Write(); int n = 0; foreach (var q in room.Peers.Values) { Vector3 he; if (n < 23 && Place(q, out he) && Flat(he, p) < Near) { n++; SeenWords.Tell(room, q.id, m, news); } } // everybody near: it is one word a second, and SeenWords keeps the count
            sendAt = T + (on ? 1 : 4); sent = head; sentP = p;
        }

        // ---- theirs ----
        static void Told(NetPeer q, string m)
        {
            if (!BoatWord.Is(m)) return; BoatWord w; if (!BoatWord.Read(m, out w)) return; Vector3 his; if (!Place(q, out his)) return; var at = new Vector3(w.x / 100f, 0, w.z / 100f); if (w.state == 1 && Flat(his, at) > 30) return; Other o; if (!others.TryGetValue(q.id, out o)) { if (others.Count > 15) return; others[q.id] = o = new Other(); }
            if (o.leads && (o.w.which != w.which || w.state == 0)) { Afloat.Leave(o.w.which, q.id); o.leads = false; } if (o.w.which != w.which || o.w.state != w.state) o.placed = false; o.w = w; o.heard = Time.unscaledTime;
            if (w.state == 0) { if (Lake && !Taken(w.which)) Afloat.Lie(w.which, at, w.turn / 100f); others.Remove(q.id); return; } // it lies there now, for everybody
            // two in the same boat in the same moment: the lower number keeps it
            if (Afloat.Mine == w.which && q.id < room.Me) Afloat.Out();
        }
        static readonly List<int> gone = new List<int>();
        static void Theirs(float T, float dt)
        {
            gone.Clear(); bool lake = Lake; foreach (var e in others)
            {
                var o = e.Value; NetPeer q; Vector3 he = Vector3.zero; bool there = lake && room.Peers.TryGetValue(e.Key, out q) && Place(q, out he) && T < o.heard + Lost; if (!there) { if (o.leads) Afloat.Leave(o.w.which, e.Key); gone.Add(e.Key); continue; }
                q = room.Peers[e.Key]; Vector3? seat = NetPlay.I ? NetPlay.I.Where(e.Key) : null; bool aboard = (q.last.flags & BoatWord.Aboard) != 0 && seat.HasValue; var was = o.p; float told = o.w.turn / 100f;
                if (!o.placed) { o.p = new Vector3(o.w.x / 100f, 0, o.w.z / 100f); o.a = told; o.v = o.w.speed / 100f; o.om = o.w.veer / 100f; o.off = Vector3.zero; was = o.p; }
                if (aboard)
                {
                    // under the sailor: his place is the seat's, so the boat lies that much from it
                    var s = seat.Value; var want = new Vector3(s.x - o.off.x, 0, s.z - o.off.z); bool leap = !o.placed || Flat(want, o.p) > 8; o.p = want; var d = o.p - was; d.y = 0; float v = leap ? o.w.speed / 100f : d.magnitude / Mathf.Max(dt, .001f); o.v = Mathf.Lerp(o.v, Mathf.Min(v, 14), 1 - Mathf.Exp(-5 * dt)); if (o.v < .15f) o.v = 0;
                    float t = o.v > 1 && d.sqrMagnitude > 1e-6f ? Mathf.Atan2(d.x, d.z) : told, turn = leap ? 0 : Mathf.DeltaAngle(o.a * Mathf.Rad2Deg, t * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-6 * dt)); o.a = leap ? t : o.a + turn; o.om = Mathf.Lerp(o.om, Mathf.Clamp(turn / Mathf.Max(dt, .001f), -1.5f, 1.5f), 1 - Mathf.Exp(-3 * dt));
                }
                else { o.v = Mathf.Max(0, o.v - 4.5f * dt); o.om = Mathf.Lerp(o.om, 0, 1 - Mathf.Exp(-2.5f * dt)); } // he climbs in or out: it lies
                o.placed = true; Vector3 seatNow; o.leads = Afloat.Lead(o.w.which, e.Key, o.p, o.a, o.v, o.om, dt, out seatNow); if (o.leads) { var sd = seatNow - o.p; sd.y = 0; if (sd.sqrMagnitude < 9) o.off = sd; }
            }
            foreach (int id in gone) others.Remove(id);
        }
        static void Clear() { foreach (var e in others) if (e.Value.leads) Afloat.Leave(e.Value.w.which, e.Key); others.Clear(); sent = ""; sendAt = 0; last = -1; }

        [DefaultExecutionOrder(216)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { others.Clear(); room = null; sent = ""; sendAt = 0; last = -1; if (Application.isBatchMode) return; var g = new GameObject("Boats of the others"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            void LateUpdate() { var r = NetPlay.Live; if (r != room) { if (room != null) room.Told -= Told; Clear(); room = r; if (room != null) room.Told += Told; } if (room == null || Game.I == null || Game.I.hero == null) return; Mine(Time.unscaledTime); SeenWords.Pump(room); Theirs(Time.unscaledTime, Mathf.Min(Time.deltaTime, .05f)); }
            void OnDestroy() { if (room != null) room.Told -= Told; room = null; Clear(); }
        }
    }
}
