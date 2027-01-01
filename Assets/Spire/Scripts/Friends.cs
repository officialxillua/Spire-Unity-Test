// Friends (Felix, 30 December; Owen wants houses "public, friends only, or solo", and the game had no friends). Ask somebody from "Who is here",
// he says yes, and both have each other from then on; either can take it back at any time. A friend is recognised by a key, not by his name
// (FriendsCore.cs says how, and what can and cannot be faked). The list and one's own keys are kept with the account's other things on this PC
// (PlayerPrefs under the account's name); for them to follow the account to another PC, Cloud.cs has to carry one more name (see note.txt: not done here).
// Asked by MenusPages (two marked lines NET-FRIENDS) and, later, by the house's door.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    public static class Friends
    {
        public const string Saved = "spire.unity.friends"; static FriendBook book; static FriendTalk talk; static NetRoom room; static Task<FriendBook> making; static string of; static bool hello; static readonly List<int> asks = new List<int>();
        static double Now { get { return Time.unscaledTimeAsDouble; } } static long Clock { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }
        static bool Account { get { return !string.IsNullOrEmpty(Who.P); } }
        // the book of the account that is logged in; without an account there are no friends
        static FriendBook Book { get { if (!Account) return null; if (book == null || of != Who.P) { of = Who.P; book = FriendBook.Read(PlayerPrefs.GetString(Who.P + Saved, "")); talk = null; room = null; making = null; } return book; } }
        static void Save() { if (book != null && Account && of == Who.P) { PlayerPrefs.SetString(Who.P + Saved, book.Write()); PlayerPrefs.Save(); } }
        /// this player in the room is a friend and has proved it (for the house's door: asked on the OWNER's PC)
        public static bool Is(int id) { return talk != null && talk.Is(id); }
        public static bool Any { get { var b = Book; return b != null && (b.List.Count > 0 || asks.Count > 0); } }
        public static int Count { get { var b = Book; return b == null ? 0 : b.List.Count; } }

        // ---- on the pages (MenusPages.cs, NET-FRIENDS) ----
        /// in "Who is here", beside a player: ask, or what stands between the two
        public static void Row(NetPeer p, float x, float y, float w, float h)
        {
            if (talk == null || Book == null || !book.Ready) return; if (talk.Is(p.id)) { Mx.Text(x, y, w, h, "Friend", 19, Mx.Mint, TextAnchor.MiddleCenter, Mx.Bold); return; }
            if (talk.Wants(p.id)) { if (Mx.Btn(x, y, w / 2 - 4, h, "Yes", true, true, 18)) { talk.Answer(p.id, true, Now); asks.Remove(p.id); } if (Mx.Btn(x + w / 2 + 4, y, w / 2 - 4, h, "No", false, true, 18)) { talk.Answer(p.id, false, Now); asks.Remove(p.id); } return; }
            if (talk.Waits(p.id)) { Mx.Text(x, y, w, h, "Asked", 19, Mx.Soft, TextAnchor.MiddleCenter); return; } if (book.List.Count < FriendBook.Most && Mx.Btn(x, y, w, h, "Add friend", false, true, 18)) talk.Ask(p.id, Now);
        }
        /// the page "Friends". false: there is nothing to show (the page says so itself)
        public static bool Page(float x, float y, float w, float h)
        {
            var b = Book; if (b == null || b.List.Count == 0) return false; float ry = y; foreach (var f in new List<Friend>(b.List))
            {
                if (ry + 64 > y + h) break; int id = talk != null ? talk.Here(f) : 0; Mx.Card(x, ry, w, 58, new Color(.11f, .23f, .34f, .6f)); Mx.Text(x + 26, ry, w * .45f, 58, f.name == "" ? "A friend" : f.name, 23, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 26 + w * .45f, ry, w * .25f, 58, id != 0 ? "Here now" : "Not here", 19, id != 0 ? Mx.Mint : Mx.Soft, TextAnchor.MiddleLeft);
                if (Mx.Btn(x + w - 200, ry + 8, 180, 42, "Take back", false, true, 18)) { if (talk != null) talk.Drop(f); else { b.Remove(f.key); Save(); } } ry += 66;
            }
            if (ry + 30 <= y + h) Mx.Text(x + 6, ry + 4, w, 28, "Your friends are kept on this PC only for now.", 16, Mx.Soft, TextAnchor.MiddleLeft);
            return true;
        }

        [DefaultExecutionOrder(219)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { book = null; talk = null; room = null; making = null; of = null; asks.Clear(); if (Application.isBatchMode) return; var g = new GameObject("Friends"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            void LateUpdate()
            {
                var b = Book; if (b == null) { Unbind(); return; }
                // one's own keys: made once, beside the game's own thread
                if (!b.Ready) { if (making == null) making = Task.Run(() => { var n = new FriendBook(); n.MakeKeys(); return n; }); else if (making.IsCompleted) { if (!making.IsFaulted && of == Who.P) { var n = making.Result; foreach (var f in b.List) n.Add(f.key, f.name, f.since); book = b = n; talk = null; room = null; Save(); } making = null; } if (!b.Ready) return; }
                var r = NetPlay.Live; if (r != room || talk == null) { Unbind(); room = r; if (room == null) return; var q = room; talk = new FriendTalk(b, (id, s) => { if (q.State == NetState.On) { q.Tell(id, s); SeenWords.Spent(); } }); talk.Changed += Save; talk.Asked += Asked; room.Told += Told; room.Came += Came; room.Left += Left; hello = false; }
                talk.Me = room.Me; talk.Clock = Clock; if (!hello && room.State == NetState.On) { hello = true; foreach (var p in room.Peers.Values) talk.Came(p.id, p.name); }
            }
            static void Told(NetPeer p, string m) { if (talk != null && m != null && m.StartsWith("fr|")) talk.Heard(p.id, p.name, m, Now); }
            static void Came(NetPeer p) { if (talk != null) talk.Came(p.id, p.name); } static void Left(NetPeer p) { if (talk != null) talk.Left(p.id); asks.Remove(p.id); }
            static void Asked(int id, string name) { if (!asks.Contains(id)) asks.Add(id); Hud.Note((name == "" ? "Somebody" : name) + " asks to be your friend. Answer under Players, Who is here", 4); }
            static void Unbind() { if (room != null) { room.Told -= Told; room.Came -= Came; room.Left -= Left; } room = null; talk = null; asks.Clear(); }
            void OnDestroy() { Unbind(); }
        }
    }
}
