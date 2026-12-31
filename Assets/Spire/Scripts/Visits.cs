// Visits to houses (Felix, 30 December; Owen: "a button to make your house public, friends only, or solo"). Every house starts Solo, old saves too.
// The owner's game decides who may come in (VisitsCore.cs): it tells those who may, and gives what stands in the house only to somebody it lets in.
// A visitor sees the owner's furniture, colours and lamps, bumps into them and may sit (all of that is the game's own Nest, set up with a copy of
// the owner's house that is never saved); he cannot decorate, move, take, buy, sell, or open store or till: for him the house is not "his", so none
// of that is offered (Inside.House answers 0, and the door's offers to buy or sell are left out). It works while the owner is in the game.
// Asked by Inside.cs, Nest.cs, MenusHouse.cs (marked NET-VISIT) and by InsideSeen (who is in the same house, as furnished by the same owner).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Visits
    {
        static NetRoom room; static readonly HouseDoors doors = new HouseDoors(); static readonly HouseTaker taker = new HouseTaker(); static readonly List<int> list = new List<int>();
        // as a visitor
        static int vRoom = -1, vOwner, askRoom = -1, askOwner, nr; static HouseS copy; static Action proceed; static bool deciding, wasIn; static string host = "";
        // as an owner
        static readonly Dictionary<long, bool> told = new Dictionary<long, bool>(); static readonly Dictionary<int, double> asked = new Dictionary<int, double>(); static float look; static string sentIn = ""; static float inAt;
        static double Now { get { return Time.unscaledTimeAsDouble; } }
        static int Here { get { return Inside.I && Inside.On && Inside.HouseLot != null ? Inside.HouseLot.room : -1; } }
        /// the hero is a visitor in the house whose door he stands at or behind
        public static bool On { get { return copy != null && vRoom >= 0 && Inside.I && Inside.HouseLot != null && Inside.HouseLot.room == vRoom; } }
        /// in the place of one's own house (or none): the owner's, while one visits (Nest.Begin)
        public static HouseS Swap(HouseS h) { return On ? copy : h; }
        /// is this player in the same house as the hero, furnished by the same owner? (InsideSeen)
        public static bool With(int id) { int r = Here; if (r < 0 || room == null) return false; int owner = On ? vOwner : Home.Mine(r) != null ? room.Me : 0; return doors.With(id, r, owner, Now); }

        // ---- at the door (Inside.Enter): somebody lets me into this house ----
        public static bool Ask(int roomNo, Action go)
        {
            if (deciding || room == null || Inside.On || Home.LotOf(roomNo) == null) return false; doors.Owners(roomNo, list); list.RemoveAll(id => !room.Peers.ContainsKey(id)); if (list.Count == 0) { End(); return false; }
            Offer(roomNo, new List<int>(list), 0, go); return true;
        }
        // one owner after the other: "Visit Dalton?" No: "Visit Ada?" No: one's own house (or the house as it is for sale)
        static void Offer(int roomNo, List<int> owners, int i, Action go)
        {
            while (i < owners.Count && (room == null || !room.Peers.ContainsKey(owners[i]) || !doors.May(owners[i], roomNo))) i++; /* he left, or closed the house, while the question stood */ if (i >= owners.Count || room == null) { End(); Go(go); return; }
            int owner = owners[i], next = i + 1; string name = room.Peers[owner].name; bool mine = Home.Mine(roomNo) != null, more = false; for (int k = next; k < owners.Count; k++) if (room.Peers.ContainsKey(owners[k])) more = true;
            Menus.Question("Visit " + name + "?", name + " lets you into this house. Yes: visit " + name + ". No: " + (more ? "somebody else lives here too." : mine ? "enter your own house." : "see the house as it is for sale."), () => { if (room == null || !room.Peers.ContainsKey(owner)) { Offer(roomNo, owners, next, go); return; } nr = (nr + 1) % 100000; askRoom = roomNo; askOwner = owner; proceed = go; taker.Expect(owner, roomNo, nr, Now); room.Tell(owner, "hv|e|" + roomNo + "|" + nr); SeenWords.Spent(); }, () => Offer(roomNo, owners, next, go));
        }
        static void Go(Action go) { if (go == null) return; deciding = true; try { go(); } finally { deciding = false; } }
        static void End() { taker.Stop(); askRoom = -1; proceed = null; if (copy == null) return; int r = vRoom; copy = null; vRoom = -1; wasIn = false; host = ""; if (Inside.I && !Inside.On && Inside.I.Ready(r)) Inside.I.Fresh(); }
        static void PutOut(string why) { if (copy != null && Inside.On && On) { Inside.I.OutNow(); Menus.Say(why); } else End(); }

        // ---- words ----
        static void Told(NetPeer p, string m)
        {
            if (m == null || m.Length < 4) return;
            if (m.StartsWith("hin|")) { doors.HeardIn(p.id, m, Now); return; }
            if (HouseWords.IsList(m)) { var l = taker.Take(p.id, m, Now); if (l != null) Came(p, l); return; }
            if (!m.StartsWith("hv|") || m.Length > 40) return; var q = m.Split('|'); int r; if (q.Length < 3 || !int.TryParse(q[2], out r) || r < 0) return;
            switch (q[1])
            {
                case "o": if (doors.Heard(p.id, m) && q[3] == "0" && copy != null && p.id == vOwner && r == vRoom) PutOut(p.name + " has closed the house to visitors"); break;
                case "k": if (copy != null && p.id == vOwner && r == vRoom) PutOut(p.name + " asks you to leave"); break;
                case "n": if (p.id == askOwner && r == askRoom) { taker.Stop(); askRoom = -1; proceed = null; Menus.Say(p.name + "'s house is closed to you"); } break;
                case "e":
                    {
                        // somebody asks to be let in: decided here, on the owner's PC, whatever his game believes
                        int n; double last; if (q.Length != 4 || !int.TryParse(q[3], out n) || n < 0 || asked.TryGetValue(p.id, out last) && Now - last < 3) return; asked[p.id] = Now; var h = Home.Mine(r);
                        if (h == null || !HouseWords.Allowed(h.vis, Friends.Is(p.id))) { room.Tell(p.id, "hv|n|" + r); SeenWords.Spent(); return; } foreach (var w in HouseWords.Split(r, n, h.w, h.f, h.st, h.L)) SeenWords.Tell(room, p.id, w, true); break;
                    }
            }
        }
        // the house came, whole: every piece is looked up in the game's own list; what it does not know is left out
        static void Came(NetPeer p, HouseList l)
        {
            if (p.id != askOwner || l.room != askRoom || Home.LotOf(l.room) == null) return; var L = new List<string>(); foreach (var s in l.pieces) if (Home.Read(s) != null) L.Add(s); var lot = Home.LotOf(l.room);
            copy = new HouseS { d = l.room, w = Mathf.Clamp(l.wall, 0, Home.Walls.Length - 1), f = Mathf.Clamp(l.floor, 0, Home.Floors.Length - 1), st = l.stairs, v = lot.ed, L = L.ToArray() }; vRoom = l.room; vOwner = p.id; host = p.name; wasIn = false; askRoom = -1; var go = proceed; proceed = null; if (Inside.I && Inside.I.Ready(l.room)) Inside.I.Fresh(); Go(go);
        }

        // ---- on the screen (MenusHouse.cs) ----
        static bool Plaque(float x, float y, string s, Color c) { float w = Mx.Wide(s, 19, Mx.Bold) + 76; bool o = In.Loose && Mx.Over(x, y, w, 50); Mx.Nine("plaque", x, y, w, 50, 60, 31, o ? new Color(1, .95f, .82f) : Color.white, 50, 27); Mx.Text(x + 38, y - 1, w - 70, 50, s, 19, c, TextAnchor.MiddleLeft, Mx.Bold); if (o && Mx.Click) { Mx.TakeClick(); return true; } return false; }
        /// in a house of one's own: who may visit (a click goes on to the next), and who is here now
        public static void Button(float x, float y)
        {
            int r = Here; var h = r < 0 ? null : Home.Mine(r); if (h == null || On) return; h.vis = Mathf.Clamp(h.vis, 0, 2); if (Plaque(x, y, "Visitors: " + HouseWords.Names[h.vis], h.vis == 0 ? Mx.Cream : Mx.Mint)) { h.vis = (h.vis + 1) % 3; Bag.Save(); look = 0; }
            if (room == null) return; float gy = y + 60; int n = 0; foreach (var p in room.Peers.Values) if (n < 4 && doors.With(p.id, r, room.Me, Now)) { n++; if (Plaque(x, gy, "Put out " + p.name, Mx.Rose)) { room.Tell(p.id, "hv|k|" + r); SeenWords.Spent(); } gy += 58; }
        }
        /// while one visits: whose house it is
        public static void Label(float x, float y) { if (On && Inside.On && !Inside.Auto) Plaque(x, y, "Visiting " + (host == "" ? "a friend" : host), Mx.Cream); }

        [DefaultExecutionOrder(220)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { room = null; doors.Clear(); told.Clear(); asked.Clear(); copy = null; vRoom = askRoom = -1; proceed = null; deciding = wasIn = false; sentIn = ""; if (Application.isBatchMode) return; var g = new GameObject("Visits to houses"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            static void Left(NetPeer p) { doors.Gone(p.id); asked.Remove(p.id); var dead = new List<long>(); foreach (var k in told.Keys) if ((int)(k >> 20) == p.id) dead.Add(k); foreach (var k in dead) told.Remove(k); if (copy != null && p.id == vOwner) PutOut(p.name + " has left the game: the house is closed"); if (p.id == askOwner) { taker.Stop(); askRoom = -1; proceed = null; } }
            static void Unbind() { if (room != null) { room.Told -= Told; room.Left -= Left; } room = null; doors.Clear(); told.Clear(); asked.Clear(); sentIn = ""; if (copy != null) PutOut("The line to the others broke: the house is closed"); }
            void LateUpdate()
            {
                var r = NetPlay.Live; if (r != room) { Unbind(); room = r; if (room != null) { room.Told += Told; room.Left += Left; } } if (Game.I == null || Game.I.hero == null) return;
                // a visit is over when the visitor stands outside again
                if (copy != null) { if (Inside.On && On) wasIn = true; else if (wasIn && !Inside.On && !Inside.Auto) End(); } if (askRoom >= 0 && !taker.Waiting(Now)) { askRoom = -1; proceed = null; Menus.Say("No answer from the house"); }
                if (room == null || room.State != NetState.On) return;
                // as an owner: tell each player whether he may visit, whenever that changes (the setting, a friendship, somebody new)
                look -= Time.unscaledDeltaTime; if (look <= 0 && Menus.On && Game.Now == Mode.City) { look = .5f; var hs = Bag.Me.hs; if (hs != null) foreach (var h in hs) { if (h == null) continue; foreach (var p in room.Peers.Values) { long k = (long)p.id << 20 | (uint)h.d; bool may = HouseWords.Allowed(h.vis, Friends.Is(p.id)), was; told.TryGetValue(k, out was); if (may != was) { told[k] = may; room.Tell(p.id, "hv|o|" + h.d + "|" + (may ? 1 : 0)); SeenWords.Spent(); } } } }
                // inside a house: say which one, and as whose (so that those in the same house see each other)
                int here = Here; string s = here < 0 ? "" : "hin|" + here + "|" + (On ? vOwner : Home.Mine(here) != null ? room.Me : 0); if (s != sentIn || s != "" && Time.unscaledTime > inAt) { bool news = s != sentIn; string m = s == "" ? "hin|-1" : s; var me = Game.I.hero.pos; int n = 0; foreach (var p in room.Peers.Values) if (n < 12 && p.last != null && p.last.place == 0 && (new Vector3(p.last.x, me.y, p.last.z) - me).sqrMagnitude < 1600) { n++; SeenWords.Tell(room, p.id, m, news); } sentIn = s; inAt = Time.unscaledTime + 1; }
                SeenWords.Pump(room);
            }
            void OnDestroy() { Unbind(); }
        }
    }
}
