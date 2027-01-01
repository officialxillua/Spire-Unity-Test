// The others see you fish, and you see them (Felix, 30 December): the rod in the hands, the line, the float on the water, and the catch held up.
// By the recipe of the horse: a small word through SeenWords whenever a phase begins (cast, wait, bite, reel, got, lost) and once a second
// (FishSeenCore.cs); the body's motion comes with the pose as ever. Rod, line, float and fish are drawn by the game's own Angler.Draw, which
// can now draw for another figure too (Acts.cs, marked NET-FISH). Only to be seen; splashes of others are not made. Old games read over the word.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class FishSeen
    {
        class Other { public FishWord w; public Angler.Seen s = new Angler.Seen(); public float heard; }
        static readonly Dictionary<int, Other> others = new Dictionary<int, Other>(); static NetRoom room; static float sendAt; static int nr, sentPhase = -1, sentNr = -1; static float lastT, bitsAt; static int lastS = -1, sentBits; const float Near = 60, Lost = 4.5f;
        static bool City { get { return Game.Now == Mode.City && !Cave.On && !Inside.On && !Inn.In; } }
        static bool Place(NetPeer q, out Vector3 at) { at = Vector3.zero; if (q == null || q.last == null || (q.last.flags & 1024) != 0 || !City || q.last.place != 0) return false; at = new Vector3(q.last.x, q.last.y, q.last.z); return true; }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; } static int I(float v) { return Mathf.RoundToInt(v); }

        // ---- mine ----
        static void Mine(float T)
        {
            int phase, pole, kind, cm; float t; Vector3 spot; bool pull, hold; bool on = Angler.Told(out phase, out t, out spot, out pole, out kind, out cm, out pull, out hold) && City; if (!on) { lastS = -1; if (sentPhase >= 0) { sentPhase = -1; Say("fish|-1", Game.I.hero.pos, true); } return; }
            if (phase != lastS || t < lastT - .05f) nr = (nr + 1) % 1000; lastS = phase; lastT = t; bool news = phase != sentPhase || nr != sentNr; int bits = (pull ? 1 : 0) | (hold ? 2 : 0); bool tug = bits != sentBits && T > bitsAt; /* the tug of war of reeling: at most twice a second */ if (!news && !tug && T < sendAt) return;
            var w = new FishWord { phase = phase, nr = nr, pole = pole, x = I(spot.x * 100), z = I(spot.z * 100), y = I(spot.y * 100), kind = phase == 5 ? kind : -1, cm = phase == 5 ? cm : 0, bits = bits }; Say(w.Write(), Game.I.hero.pos, news); sendAt = T + 1; bitsAt = T + .5f; sentBits = bits; sentPhase = phase; sentNr = nr;
        }
        static void Say(string m, Vector3 p, bool news) { int n = 0; foreach (var q in room.Peers.Values) { Vector3 he; if (n < 12 && Place(q, out he) && Flat(he, p) < Near) { n++; SeenWords.Tell(room, q.id, m, news); } } }

        // ---- theirs ----
        static void Told(NetPeer q, string m)
        {
            if (!FishWord.Is(m)) return; FishWord w; if (!FishWord.Read(m, out w)) return; Other o; others.TryGetValue(q.id, out o); if (w.phase < 0) { if (o != null) { Angler.Drop(o.s); others.Remove(q.id); } return; }
            Vector3 his; if (!Place(q, out his)) return; var spot = new Vector3(w.x / 100f, w.y / 100f, w.z / 100f); if (Flat(his, spot) > 22) return; if (o == null) { if (others.Count > 15) return; others[q.id] = o = new Other(); o.w.nr = -1; }
            var s = o.s; if (w.nr != o.w.nr || (int)s.S != w.phase) { s.S = (Angler.Ph)w.phase; s.t = 0; if (w.phase == 4) { s.ten = .42f; s.dst = 1; } } s.spot = spot; s.pole = w.pole; s.kind = w.kind; s.cm = w.cm; s.pull = (w.bits & 1) != 0; s.hold = (w.bits & 2) != 0; o.w = w; o.heard = Time.unscaledTime;
        }
        static readonly List<int> gone = new List<int>();
        static void Theirs(float T, float dt)
        {
            gone.Clear(); foreach (var e in others)
            {
                var o = e.Value; NetPeer q; Vector3 he = Vector3.zero; bool there = room.Peers.TryGetValue(e.Key, out q) && Place(q, out he) && T < o.heard + Lost; Rig rig = there && NetPlay.I ? NetPlay.I.RigOf(e.Key) : null; if (!there) { Angler.Drop(o.s); gone.Add(e.Key); continue; }
                var s = o.s; s.t += dt; if (s.S == Angler.Ph.Reel) { s.ten = Mathf.MoveTowards(s.ten, s.hold ? (s.pull ? .85f : .6f) : .15f, dt * .5f); s.dst = Mathf.Max(.05f, s.dst - (s.hold && !s.pull ? .22f : 0) * dt); } // roughly how his line stands: only he knows it exactly
                if (rig == null) { Angler.Show(s, false); continue; } var at = NetPlay.I.Where(e.Key) ?? he; Angler.DrawFor(s, rig, at, q.last.yaw, dt);
            }
            foreach (int id in gone) others.Remove(id);
        }
        static void Clear() { foreach (var o in others.Values) Angler.Drop(o.s); others.Clear(); sentPhase = -1; sentNr = -1; lastS = -1; sendAt = 0; }

        [DefaultExecutionOrder(217)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { others.Clear(); room = null; sentPhase = -1; sentNr = -1; lastS = -1; sendAt = 0; if (Application.isBatchMode) return; var g = new GameObject("Anglers among the others"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            void LateUpdate() { var r = NetPlay.Live; if (r != room) { if (room != null) room.Told -= Told; Clear(); room = r; if (room != null) room.Told += Told; } if (room == null || Game.I == null || Game.I.hero == null) return; Mine(Time.unscaledTime); SeenWords.Pump(room); Theirs(Time.unscaledTime, Mathf.Min(Time.deltaTime, .05f)); }
            void OnDestroy() { if (room != null) room.Told -= Told; room = null; Clear(); }
        }
    }
}
