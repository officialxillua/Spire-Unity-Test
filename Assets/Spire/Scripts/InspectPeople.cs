// People one can look at (Owen, 1 January: "add inspecting to npcs also, and players"): who somebody is, by the name his figure carries. Found only while the mouse is free, twice a second, by going through what stands in the scene; nothing is asked of those who make the people.
// The citizens of the street have no name of their own in the game: here each gets one, and a few words, always the same ones. Companion files: Inspect.cs, MenusInspect.cs. By Jerry Jr.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpireTest
{
    /// whoever can be looked at: a creature (f) or somebody of the people (t)
    public class Seen
    {
        public Foe f; public Transform t; public string name = "", what = "", says = "", does = ""; public NetPeer peer; public string wears = "";
        public Vector3 At { get { return f != null ? f.pos + Vector3.up * f.height : t ? t.position : Vector3.zero; } }
        public bool Is(Seen o) { return o != null && f == o.f && t == o.t; }
    }

    public static class InspectPeople
    {
        static readonly List<GameObject> roots = new List<GameObject>(); static readonly List<Seen> now = new List<Seen>(); static readonly Dictionary<Transform, Seen> known = new Dictionary<Transform, Seen>(); static float next;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { roots.Clear(); now.Clear(); known.Clear(); next = 0; }
        public static void Rest() { if (now.Count == 0 && known.Count == 0) return; now.Clear(); known.Clear(); next = 0; }
        public static List<Seen> Near(Vector3 me, float far)
        {
            if (Time.unscaledTime < next) return now; next = Time.unscaledTime + .5f; now.Clear(); SceneManager.GetActiveScene().GetRootGameObjects(roots);
            foreach (var g in roots)
            {
                if (!g.activeInHierarchy || (g.transform.position - me).sqrMagnitude > far * far) continue; Seen s; if (!known.TryGetValue(g.transform, out s)) known[g.transform] = s = Who(g); if (s != null && s.name != "") now.Add(s);
            }
            roots.Clear(); return now;
        }

        static readonly string[] Names = { "Wren", "Rowan", "Ash", "Robin", "Sage", "Perrin", "Linden", "Marlow", "Ellis", "Tamsin", "Corin", "Hollis", "Merrit", "Sorrel", "Briar", "Lowen", "Aubrey", "Emery", "Quinn", "Bellamy", "Hazel", "Arden", "Tobin", "Fenn", "Jessamy", "Kerrin", "Oriel", "Vesper", "Wynn", "Lorne" },
            Trades = { "Candlemaker", "Bricklayer", "Washer", "Porter", "Roof tiler", "Basket weaver", "Cooper", "Glazier", "Letter writer", "Button maker", "Rope maker", "Gardener", "Clock winder", "Cobbler", "Lamplighter", "Chimney sweep", "Bookbinder", "Cheese seller" },
            Says = { "I lived here before the tower had so many floors. Or I did not count them.", "My cousin went up to level four. He talks about the stairs.", "The bread is best before the bells.", "I do not fight. I carry things for people who do.", "Somebody should sweep the square. Not me.", "If you climb, take a lamp. And a sandwich.", "I know every cat in this street.", "The horses are polite. Their riders, less so.", "It rains on the just and on the laundry.", "I once found a mark under that fountain. I still look.", "They say there are a hundred floors. Who carried the stones?", "You look strong. Could you open a jar?" };
        static int Hash(string s) { int h = 23; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; }
        static string Shop(string k)
        {
            switch (k) { case "bow": return "Bowyer"; case "weapon": return "Weapon seller"; case "armour": return "Armorer"; case "auction": return "Auctioneer"; case "guild": return "Keeper of the guild hall"; case "books": return "Bookseller"; case "outfit": case "tailor": return "Tailor"; case "pets": return "Pet keeper"; case "mounts": return "Horse trader"; case "potions": case "alchemist": return "Alchemist"; case "food": return "Food seller"; case "jewels": return "Jeweler"; case "bank": return "Banker"; case "bakery": return "Baker"; case "enchant": return "Enchanter"; case "maps": return "Map maker"; case "gliders": return "Sail maker"; case "saddler": return "Saddler"; case "tanner": return "Tanner"; case "weaver": return "Weaver"; case "trainer": return "Animal trainer"; case "smith": return "Smith"; case "farrier": return "Farrier"; case "fisher": return "Fisher"; case "fishmonger": return "Fish seller"; case "furniture": return "Carpenter"; } return k.StartsWith("tavern") ? "Innkeeper" : "Trader";
        }
        static Seen Who(GameObject g)
        {
            MD.Load(); string n = g.name; var s = new Seen { t = g.transform }; if (n == "hero" || n == "duelist" || n == "") return null;
            if (n == "other")
            {
                if (NetPlay.I) s.peer = NetPlay.I.PeerOf(g.transform, out s.wears); if (s.peer != null) { s.name = s.peer.name == "" ? "Somebody" : s.peer.name; int lv = Pvp.LevelOf(s.peer.id); s.what = "Player, " + (lv > 0 ? "level " + lv + ", " : "") + Wield.Title(s.peer.cls); return s; }
                foreach (var j in JerryBody.All) if (j.rig != null && j.rig.root == g.transform) { s.name = "Jerry Jr"; s.what = "Companion with mace and shield"; s.says = "I go where you go. Mostly behind you."; s.does = "Fights beside you and answers to V"; return s; } return null;
            }
            foreach (var k in Faces.Keepers) if (k.Value != null && k.Value.root == g.transform) { var q = System.Array.Find(MD.F.shops, e => e.n == k.Key); s.name = q != null && !string.IsNullOrEmpty(q.keeper) ? q.keeper : "Shopkeeper"; s.what = (q != null ? Shop(q.k) : "Trader") + ", " + k.Key; s.says = Towns.LineOf(s.name); s.does = "Buys and sells"; return s; }
            if (n == "somebody") { Citizen(s, "guest " + Mathf.RoundToInt(g.transform.position.x * 10) + " " + Mathf.RoundToInt(g.transform.position.z * 10)); s.what += ", a guest here"; return s; }
            if (n.StartsWith("Citizen ") || n.StartsWith("walker ")) { Citizen(s, n); return s; }
            var v = System.Array.Find(MD.F.givers, e => e.n == n); if (v != null) { s.name = n; s.what = "Gives quests"; s.says = v.say ?? ""; s.does = "Talk with E"; return s; }
            var p = System.Array.Find(MD.F.shops, e => e.keeper == n); if (p != null) { s.name = n; s.what = p.n == n ? Shop(p.k) : Shop(p.k) + ", " + p.n; s.says = Towns.LineOf(n); s.does = "Buys and sells"; return s; }
            if (n.StartsWith("Carter ")) { s.name = n; s.what = "Drives a wagon between the towns"; s.says = "Mind the wheels. They do not mind you."; return s; }
            if (n.StartsWith("Settler ")) { s.name = n; s.what = "Settler"; return s; } if (Towns.LineOf(n) != "") { s.name = n; s.what = "Townsperson"; s.says = Towns.LineOf(n); return s; } return null;
        }
        static void Citizen(Seen s, string key) { int h = Hash(key); s.name = Names[h % Names.Length]; s.what = Trades[h / 31 % Trades.Length]; s.says = Says[h / 997 % Says.Length]; }
    }
}
