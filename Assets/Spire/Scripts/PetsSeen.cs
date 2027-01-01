// The others see your companion, and you see theirs: the Warlock's pets and the animals from the nests. Each game tells those near it, three times a second, what it has at its side and where; the others draw it. It is only to be seen: it bites nobody and nobody can hit it.
// In the city and on the island, and in a duel for the one you fight. A game that does not know this file reads over it. The Enchantress's fox has had this from the beginning, in LittleFox.cs.
//   pet|kind|x|z|y|turn|new|move|count      kind 0 to 4 as in WarlockWays.Pets, 11 Cinder in Nettle's place, -1 it is gone. Places in tenths of a metre, turn in hundredths. new: it has just been called. move: which of its moves it began last, 99 a plain bite; count goes up by one with each
//   beast|body|size|x|z|y|turn              body q0 to q11 of the animals, without the q; -1 it is gone
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        /// the pet at his side, for those who play with him
        public static bool PetNow(out int kind, out Vector3 p, out float a, out bool fresh, out bool winds, out FiendBody body) { var w = me != null && me == Fight.P ? Main : null; bool on = w != null && w.kind >= 0; kind = !on ? -1 : w.body is CinderBody ? 11 : w.kind; p = on ? w.p : Vector3.zero; a = on ? w.a : 0; fresh = on && w.t < 1.2f; winds = on && w.wind >= 0; body = on ? w.body : null; return on; }
        public static FiendBody BodyFor(int kind, bool here) { return kind == 11 ? new CinderBody(here) : kind == 2 ? new DemonBody(here) : kind == 3 ? new GolemBody(here) : kind == 4 ? new PhantomBody(here) : new FiendBody(kind); }
    }

    public static class PetsSeen
    {
        class Other { public int kind = -1, count, beast = -1; public FiendBody body; public Quad q; public Vector3 p, to, bp, bto; public float a, yaw, ba, byaw, sp, bsp, heard, bheard; }
        static readonly Dictionary<int, Other> others = new Dictionary<int, Other>(); static NetRoom room; static float sendAt, bsendAt; static Vector3 sentP, bsentP; static int sentKind = -1, sentBeast = -1, move, count; static string doing; static bool wound, news; const float Near = 60, Lost = 4.5f; /* NET-WORDS: was 3; in a crowd a word may wait two seconds */
        static bool City { get { return Game.Now == Mode.City && !Cave.On; } } // NET-IN: indoors too; who is seen there is InsideSeen's to say
        // whoever stands where I can see him: in the city everybody there, in a duel only my opponent
        static bool Place(NetPeer q, out Vector3 at)
        {
            at = Vector3.zero; if (q == null || q.last == null || (q.last.flags & 1024) != 0) return false; at = new Vector3(q.last.x, q.last.y, q.last.z); if (City) return q.last.place == 0 && InsideSeen.Shows(q, at) /* NET-IN */;
            if (Game.Now != Mode.Duel || q.last.place < 11) return false; foreach (var f in Fight.Foes) { var d = f as Duelist; if (d != null && d.peer == q) return true; } return false;
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; } static int I(float v) { return Mathf.RoundToInt(v); }
        static void Say(string s, Vector3 p, bool news = false) { int n = 0; foreach (var q in room.Peers.Values) { Vector3 w; if (n < 12 && Place(q, out w) && Flat(w, p) < Near) { n++; SeenWords.Tell(room, q.id, s, news); /* NET-WORDS: one budget for all such words (SeenWords.cs) */ } } }

        // ---- mine ----
        static void Mine(float T)
        {
            int k; Vector3 p; float a; bool fresh, winds; FiendBody body; bool here = City || Game.Now == Mode.Duel; bool on = WarlockWays.PetNow(out k, out p, out a, out fresh, out winds, out body) && here; if (!on) k = -1;
            if (on) { string d = body.Doing; if (d != null && d != doing) { int i = Array.FindIndex(body.Moves, m => m.name == d); if (i >= 0) { move = i; count = (count + 1) % 1000; news = true; } } else if (wound && !winds && d == null) { move = 99; count = (count + 1) % 1000; news = true; } doing = d; wound = winds; } else { doing = null; wound = false; }
            if (k != sentKind || on && (news || T > sendAt)) { if (on || sentKind >= 0) Say(on ? "pet|" + k + "|" + I(p.x * 10) + "|" + I(p.z * 10) + "|" + I(p.y * 10) + "|" + I(Mathf.Repeat(a, Mathf.PI * 2) * 100) + "|" + (fresh ? 1 : 0) + "|" + move + "|" + count : "pet|-1", on ? p : sentP, news || k != sentKind /* NET-WORDS */); sendAt = T + (Flat(p, sentP) > .15f ? .3f : 1); sentP = p; sentKind = k; news = false; }
            string kind; float size; on = Steed.PetNow(out kind, out p, out a, out size) && City; int b = -1; if (on && (kind.Length < 2 || !int.TryParse(kind.Substring(1), out b))) { on = false; b = -1; }
            if (b != sentBeast || on && T > bsendAt) { if (on || sentBeast >= 0) Say(on ? "beast|" + b + "|" + I(size * 100) + "|" + I(p.x * 10) + "|" + I(p.z * 10) + "|" + I(p.y * 10) + "|" + I(Mathf.Repeat(a, Mathf.PI * 2) * 100) : "beast|-1", on ? p : bsentP, b != sentBeast /* NET-WORDS */); bsendAt = T + (Flat(p, bsentP) > .15f ? .3f : 1); bsentP = p; sentBeast = b; }
        }

        // ---- theirs ----
        static bool Numbers(string m, int n, out int[] v) { var s = m.Split('|'); v = new int[n]; if (s.Length != n + 1) return false; for (int i = 0; i < n; i++) if (!int.TryParse(s[i + 1], out v[i])) return false; return true; }
        static Vector3 Where(int x, int z, int y) { return new Vector3(Mathf.Clamp(x, -20000, 20000) / 10f, Mathf.Clamp(y, -500, 5000) / 10f, Mathf.Clamp(z, -20000, 20000) / 10f); }
        static void Told(NetPeer q, string m)
        {
            if (m == null) return; bool pet = m.StartsWith("pet|"), beast = m.StartsWith("beast|"); if (!pet && !beast) return; Other o; others.TryGetValue(q.id, out o); if (m == "pet|-1") { if (o != null) Go(o, true); return; } if (m == "beast|-1") { if (o != null) GoBeast(o); return; }
            int[] v; Vector3 his; if (!Numbers(m, pet ? 8 : 6, out v) || !Place(q, out his)) return; var at = pet ? Where(v[1], v[2], v[3]) : Where(v[2], v[3], v[4]); if (Flat(his, at) > Near) return; if (o == null) { if (others.Count > 15) return; others[q.id] = o = new Other(); }
            if (pet)
            {
                if (q.cls != WarlockWays.Cls || !(v[0] >= 0 && v[0] < WarlockWays.Pets.Length || v[0] == 11)) return; bool first = o.kind != v[0] || o.body == null; if (first) { Go(o, true); o.kind = v[0]; o.body = WarlockWays.BodyFor(v[0], v[5] == 0); o.p = at; o.a = v[4] / 100f; o.count = v[7]; Fx.Burst(at + Vector3.up * .4f, 10, Fx.Hex, 3, 4); }
                o.to = at; o.yaw = v[4] / 100f; o.heard = Time.unscaledTime; if (v[7] != o.count) { o.count = v[7]; var M = o.body.Moves; if (v[6] == 99) o.body.Snap(); else if (v[6] >= 0 && v[6] < M.Length && M[v[6]].name != "leave" && M[v[6]].name != "fall") o.body.Do(M[v[6]].name); }
            }
            else
            {
                string n = "q" + v[0]; if (v[0] < 0 || v[0] > 40 || !Quad.There(n)) return; if (o.beast != v[0] || o.q == null) { GoBeast(o); o.beast = v[0]; o.q = new Quad(n); o.bp = at; o.ba = v[5] / 100f; } o.q.size = Mathf.Clamp(v[1], 5, 400) / 100f; o.bto = at; o.byaw = v[5] / 100f; o.bheard = Time.unscaledTime;
            }
        }
        static void Go(Other o, bool kindly) { if (o.body != null) { if (kindly) o.body.Leave(); else o.body.Destroy(); } o.body = null; o.kind = -1; } static void GoBeast(Other o) { if (o.q != null) o.q.Destroy(); o.q = null; o.beast = -1; }
        // on towards where it was last heard of, at the pace it needs; faster when it falls behind. Gives back how fast it goes
        static float Follow(ref Vector3 p, Vector3 to, ref float a, float yaw, ref float sp, float dt)
        {
            float D = Flat(p, to); if (D > 12) { p = to; D = 0; } float want = D < .06f ? 0 : Mathf.Clamp(D / .34f, .6f, 16); sp = Mathf.Lerp(sp, want, 1 - Mathf.Exp(-12 * dt)); var d = to - p; d.y = 0; float s = Mathf.Min(D, sp * dt); if (D > .001f) p += d / D * s; if (D < .06f) sp = 0; float ground = Wild.On ? Wild.Y(p.x, p.z) : to.y; p.y = Mathf.Abs(p.y - ground) > 3 ? ground : Mathf.Lerp(p.y, ground, 1 - Mathf.Exp(-12 * dt));
            float t = D > .3f ? Mathf.Atan2(d.x, d.z) : yaw; a += Mathf.DeltaAngle(a * Mathf.Rad2Deg, t * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-9 * dt)); return sp;
        }
        static readonly List<int> gone = new List<int>();
        static void Theirs(float T, float dt)
        {
            gone.Clear(); foreach (var e in others)
            {
                var o = e.Value; NetPeer q; Vector3 at; bool there = room.Peers.TryGetValue(e.Key, out q) && Place(q, out at); if (o.body != null && (!there || T > o.heard + Lost)) Go(o, there); if (o.q != null && (!there || T > o.bheard + Lost)) GoBeast(o); if (o.body == null && o.q == null) { gone.Add(e.Key); continue; }
                if (o.body != null) { float v = Follow(ref o.p, o.to, ref o.a, o.yaw, ref o.sp, dt); o.body.Set(o.p, o.a, v, 0, 0, 1, dt); }
                if (o.q != null) { float v = Follow(ref o.bp, o.bto, ref o.ba, o.byaw, ref o.bsp, dt); o.q.Tick(o.bp, o.ba, v > .2f ? v : 0, dt); }
            }
            foreach (int id in gone) others.Remove(id);
        }
        static void Clear() { foreach (var o in others.Values) { Go(o, false); GoBeast(o); } others.Clear(); sentKind = sentBeast = -1; doing = null; wound = news = false; }

        [DefaultExecutionOrder(210)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { others.Clear(); room = null; sentKind = sentBeast = -1; sendAt = bsendAt = 0; doing = null; if (Application.isBatchMode) return; var g = new GameObject("Pets of the others"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            void LateUpdate() { var r = NetPlay.Live; if (r != room) { if (room != null) room.Told -= Told; Clear(); room = r; if (room != null) room.Told += Told; } if (room == null || Game.I == null || Game.I.hero == null) return; Mine(Time.unscaledTime); SeenWords.Pump(room); /* NET-WORDS */ Theirs(Time.unscaledTime, Mathf.Min(Time.deltaTime, .05f)); }
            void OnDestroy() { if (room != null) room.Told -= Told; room = null; Clear(); }
        }
    }
}
