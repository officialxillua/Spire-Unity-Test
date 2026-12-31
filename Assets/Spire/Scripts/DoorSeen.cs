// Doors for everybody (Felix, 30 December). When another player goes through a door, the same leaf swings on this PC, he is seen to walk through,
// and it falls shut behind him; whoever walks up while it is open or falling shut (behind another, or behind himself) has it turned back from
// just the angle it has, and goes through without pressing anything. Works alone too: nothing here needs a server but the word about the others.
// How: every door of the game has one number "how far open" that only moves on from where it is (Inside.cs, InnDoor.cs: unchanged sums). Three
// marked hooks (NET-DOOR) ask in here: Went (the hero begins to pass: tell the others), Sway (others on their way through hold it open, and where
// they stand it does not fall shut), Wanted (which door to hang leaves on when the hero stands at none: the one somebody is using nearby).
// The game hangs leaves on ONE door at a time (the wall has one opening cut into it); so of two doors used at the same moment one is seen to move.
// The sound is the door's own, once. A door that is shut to this player is never offered to him, so he is not walked through it either.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class DoorSeen
    {
        public const int Tavern = DoorWord.Tavern; const float Near = 45, Look = 28;
        class Rec { public Vector3 at, o; public float open, half; public int frame; public bool held; }
        static readonly Dictionary<int, Rec> recs = new Dictionary<int, Rec>(); static readonly DoorPasses passes = new DoorPasses(); static readonly List<int> busy = new List<int>(); static NetRoom room;
        static int nr, lastDoor = -1; static bool lastIn; static float lastAt = -99, followAt; static bool again;
        static bool City { get { return Game.Now == Mode.City && !Cave.On; } }
        static bool Place(NetPeer q, out Vector3 at) { at = Vector3.zero; if (q == null || q.last == null || (q.last.flags & 1024) != 0 || !City || q.last.place != 0) return false; at = new Vector3(q.last.x, q.last.y, q.last.z); return true; }
        static bool Where(int door, out Vector3 at, out Vector3 o) { Rec r; if (recs.TryGetValue(door, out r)) { at = r.at; o = r.o; return true; } at = o = Vector3.zero; return door != Tavern && Inside.I && Inside.I.DoorAt(door, out at, out o); }

        // ---- what the doors ask (NET-DOOR) ----
        /// the hero begins to go through a door: the others near are told
        public static void Went(int door, bool inTo) { nr = (nr + 1) % 1000; lastDoor = door; lastIn = inTo; lastAt = Time.unscaledTime; again = true; Say(true); }
        static void Say(bool news) { if (room == null || lastDoor < 0 || Game.I == null || Game.I.hero == null) return; var p = Game.I.hero.pos; string m = new DoorWord { which = lastDoor, way = lastIn ? 1 : 0, nr = nr }.Write(); int n = 0; foreach (var q in room.Peers.Values) { Vector3 he; if (n < 12 && Place(q, out he) && (he - p).sqrMagnitude < Near * Near) { n++; SeenWords.Tell(room, q.id, m, news); } } }
        /// does a door whose leaf stands open lie within reach of this spot? (InsideSeen.cs: who is in an open doorway is seen from both sides)
        public static bool OpenAt(Vector3 p, float reach) { foreach (var r in recs.Values) if (r.open > .02f && Time.frameCount - r.frame <= 2) { var v = p - r.at; v.y = 0; if (v.sqrMagnitude < reach * reach) return true; } return false; }
        // ---- a door without leaves on this PC that somebody else goes through: its sounds, and nobody walks through painted wood ----
        static readonly DoorGhosts ghosts = new DoorGhosts(); static readonly List<int> going = new List<int>();
        static bool Leaves(int door) { Rec r; return door == Tavern || recs.TryGetValue(door, out r) && Time.frameCount - r.frame <= 2; }
        static void Sound(int door, bool open) { Vector3 at, o; var H = Game.I ? Game.I.hero : null; if (H == null || door == Tavern || !Inside.I || !Inside.I.DoorAt(door, out at, out o) || (at - H.pos).sqrMagnitude > 35 * 35) return; Sfx.Play(open ? "door_o" : "door_c", open ? .45f : .40f, 1, at + Vector3.up); }
        /// this player is in the painted wood of a door that has no leaves here: he is not drawn (InsideSeen)
        public static bool InWood(int who, Vector3 p)
        {
            int door; bool inTo; Vector3 at, o; if (passes.Count == 0 || !passes.Passing(who, out door, out inTo) || Leaves(door) || !Inside.I || !Inside.I.DoorAt(door, out at, out o)) return false; var v = p - at; v.y = 0; return DoorGhosts.InWood(Vector3.Dot(v, o), Vector3.Dot(v, new Vector3(o.z, 0, -o.x)), .7f);
        }
        /// leaves stay on this door: somebody is on his way through it
        public static bool Keeps(int door) { return door >= 0 && passes.Busy(door); }
        /// the door to hang leaves on because somebody near is using it; -1: none, the hero's own nearest as ever
        public static int Wanted(Vector3 me, int now)
        {
            if (passes.Count == 0 || !Inside.I) return -1; if (now >= 0 && passes.Busy(now)) return now; passes.Doors(busy); int best = -1; float bd = Look * Look; foreach (int d in busy) { Vector3 at, o; if (d == Tavern || !Inside.I.DoorAt(d, out at, out o)) continue; float q = (at - me).sqrMagnitude; if (q < bd) { bd = q; best = d; } } return best;
        }
        /// once a picture for a door that has leaves, after its own reckoning and before it moves: others hold it open, and it does not fall on them
        public static void Sway(int door, Vector3 at, Vector3 o, float half, bool mine, DoorLeaf hang, float open, ref float want, ref bool inward, ref bool clear)
        {
            Rec r; if (!recs.TryGetValue(door, out r)) { if (recs.Count > 40) recs.Clear(); recs[door] = r = new Rec(); } r.at = at; r.o = o; r.open = open; r.half = half; r.frame = Time.frameCount;
            DoorSwing.Sway(passes.Busy(door), passes.Inward(door), mine, ref r.held, open, ref want, ref inward);
            if (hang != null && open > 0 && room != null && NetPlay.I) foreach (var q in room.Peers.Values) { var p = NetPlay.I.Where(q.id); if (p.HasValue && (p.Value - at).sqrMagnitude < 9 && !hang.Free(p.Value, inward, open)) { clear = false; break; } }
        }
        /// the tavern's door says "wanted" as yes or no
        public static void Sway(int door, Vector3 at, Vector3 o, float half, bool mine, DoorLeaf hang, float open, ref bool want, ref bool inward, ref bool clear) { float w = want ? 1 : 0; Sway(door, at, o, half, mine, hang, open, ref w, ref inward, ref clear); want = w > 0; }

        // ---- the others ----
        static void Told(NetPeer q, string m)
        {
            if (!DoorWord.Is(m)) return; DoorWord w; Vector3 he, at, o; if (!DoorWord.Read(m, out w) || !Place(q, out he)) return; if (Where(w.which, out at, out o) && (he - at).sqrMagnitude > 64) return; /* he is not at that door */ passes.Went(q.id, w.which, w.way == 1, w.nr, Time.unscaledTimeAsDouble);
        }
        static float? Along(int who, int door) { Vector3 at, o; var p = NetPlay.I ? NetPlay.I.Where(who) : null; if (!p.HasValue || !Where(door, out at, out o)) return null; return Vector3.Dot(p.Value - at, o); }

        // whoever walks up to a door that stands open or is falling shut goes through as if he had pressed: by the very offer the game makes him there
        static void Follow()
        {
            var G = Game.I; var H = G.hero; if (Time.time < followAt || Inside.Auto || H.down || Steed.Riding || H.speed < 1.2f || Hud.Open) return; var s = G.here; if (s == null || s.go == null || s.say == null) return; bool inTo = s.say.StartsWith("Enter "), outOf = s.say == "Go out"; if (!inTo && !outOf) return;
            foreach (var e in recs) { var r = e.Value; if (Time.frameCount - r.frame > 2 || (s.p - r.at).sqrMagnitude > 12) continue; var v = H.pos - r.at; v.y = 0; float along = Vector3.Dot(v, r.o) * (inTo ? 1 : -1), aside = Vector3.Dot(v, new Vector3(r.o.z, 0, -r.o.x)), head = Vector3.Dot(H.Fwd, r.o) * (inTo ? -1 : 1); if (!DoorSwing.Follow(r.open, along, aside, r.half, head)) continue; followAt = Time.time + 1.5f; s.go(); return; }
        }

        [DefaultExecutionOrder(218)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { recs.Clear(); passes.Clear(); room = null; lastDoor = -1; lastAt = -99; followAt = 0; if (Application.isBatchMode) return; var g = new GameObject("Doors for everybody"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            void LateUpdate()
            {
                var r = NetPlay.Live; if (r != room) { if (room != null) room.Told -= Told; passes.Clear(); room = r; if (room != null) room.Told += Told; } if (Game.I == null || Game.I.hero == null) return; if (!City) { passes.Clear(); ghosts.Clear(); return; }
                passes.Tick(Time.unscaledTimeAsDouble, Along); passes.Doors(going); ghosts.Tick(Time.unscaledTimeAsDouble, going, Leaves, d => Sound(d, true), d => Sound(d, false)); if (room != null) { if (again && Time.unscaledTime > lastAt + .9f) { again = false; if (Inside.Auto) Say(false); /* once more, for who came near just now */ } SeenWords.Pump(room); } Follow();
            }
            void OnDestroy() { if (room != null) room.Told -= Told; room = null; passes.Clear(); recs.Clear(); }
        }
    }
}
