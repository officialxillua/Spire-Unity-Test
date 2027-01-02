// Skills of the body (Owen, 1 January: "strength, endurance, sprinting, dexterity skills, just like SAO"). They grow by doing and belong to the hero, not to a weapon.
// All of them are always at work and come by playing: a skill shows as learned once it has its first few points (Owen: no choosing). More can be added to All. The page is in BodyPage.cs, the numbers all stand here. By Jerry Jr.
// Nothing counts in duels. What he does is read off the hero once a picture, so the fight itself knows nothing of this but three factors: Worth (Crafts.Of), Run and Leap (Hero.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class Body
    {
        public class Skill { public string k, n, how, gives, sign; public float most; }
        /// most: what level 100 is worth
        public static readonly Skill[] All = {
            new Skill { k = "str", n = "Strength", sign = "sword", most = .10f, gives = "damage", how = "Grows with every blow that lands, and with mining and chopping" },
            new Skill { k = "end", n = "Endurance", sign = "bolt", most = .30f, gives = "stamina", how = "Grows as you use up stamina in a fight, and a little with long runs" },
            new Skill { k = "run", n = "Sprinting", sign = "boot", most = .10f, gives = "sprint speed", how = "Grows with every metre you sprint on your own feet" },
            new Skill { k = "dex", n = "Dexterity", sign = "swords", most = .08f, gives = "attack speed", how = "Grows as you dodge in a fight, and with long rows of blows" },
            new Skill { k = "vit", n = "Toughness", sign = "heart", most = .20f, gives = "health", how = "Grows with every blow you take and live through" },
            new Skill { k = "acr", n = "Acrobatics", sign = "up", most = .12f, gives = "jump height", how = "Grows as you jump, above all in a fight" },
            new Skill { k = "iron", n = "Ironblood", sign = "drop", most = .01f, gives = "health every second", how = "Your wounds close by themselves. Grows only when one blow takes three fifths of your health or more, and you live" },
            new Skill { k = "ride", n = "Horse riding", sign = "horse", most = .10f, gives = "speed on horseback", how = "Grows with every metre you ride with the reins in your own hands" } };
        public const int Top = 100; const float First = 5;
        /// how fast all of it grows (Owen: very slowly). At .2 level 10 takes the better part of an hour of doing just that, level 100 some 70 hours. Ironblood counts blows and has its own
        const float Pace = .2f, PaceIron = .5f;
        /// points from which one has this level
        public static int From(int l) { l--; return l <= 0 ? 0 : 10 * l + 5 * l * (l + 1); }
        public static int LevelAt(float p) { int l = 1; while (l < Top && p >= From(l + 1)) l++; return l; }

        // ---- kept with the hero ----
        static float[] points; static string of = "", wrote = ""; static float saveAt;
        static string Key { get { return Who.P + "spire.unity." + (Wield.On ? Wield.Man : Bag.Class) + ".body"; } }
        static void Load()
        {
            string k = Key; if (points != null && of == k) return; of = k; points = new float[All.Length]; Array.Clear(pend, 0, pend.Length); var s = In.Robot ? "" : PlayerPrefs.GetString(k, ""); wrote = s; if (s == "") return;
            foreach (var q in s.Split('|')) { var v = q.Split(':'); int i = Array.FindIndex(All, a => a.k == v[0]), p; if (i < 0 || v.Length < 2 || !int.TryParse(v[1], NumberStyles.None, CultureInfo.InvariantCulture, out p)) continue; points[i] = Mathf.Min(p, From(Top)); }
        }
        static void Save() { if (points == null || In.Robot || Heroes.Free || Who.Between || of != Key || !Heroes.Has(DB.Classes[Game.I.classI].id)) return; var b = new System.Text.StringBuilder(); for (int i = 0; i < All.Length; i++) { if (i > 0) b.Append('|'); b.Append(All[i].k).Append(':').Append(Mathf.FloorToInt(points[i])); } string s = b.ToString(); if (s == wrote) return; wrote = s; PlayerPrefs.SetString(of, s); }
        public static float Points(int i) { Load(); return points[i]; } public static int Level(int i) { Load(); return LevelAt(points[i]); }
        /// has he learned it yet
        public static bool Has(int i) { Load(); return points[i] >= First; }
        public static float Part(int i) { return PartAt(i, Level(i)); } public static float PartAt(int i, int l) { return All[i].most * (l - 1) / (Top - 1); }

        // ---- what it is worth ----
        static bool Live { get { return Menus.On && !In.Robot && !Duel.On && Game.I != null && Game.I.hero != null; } } static readonly float[] worth = { 1, 1, 1, 1, 1, 1, 1, 1 }; static int seen = -1;
        static float Of(int i) { if (!Live) return 1; if (Time.frameCount >= seen + 20 || Time.frameCount < seen) { seen = Time.frameCount; for (int j = 0; j < All.Length; j++) worth[j] = 1 + Part(j); } return worth[i]; }
        public static float Worth(string stat) { switch (stat) { case "damage": return Of(0); case "stamina": return Of(1); case "speed": return Of(3); case "health": return Of(4); } return 1; }
        public static float Run { get { return Of(2); } } /// how fast he leaves the ground: height goes with its square
        public static float Leap { get { return Mathf.Sqrt(Of(5)); } }
        /// Ironblood (Owen: regeneration that one gets by tanking, much at one time and many times): share of the whole health a second, and the blow from which it grows
        public static float Ride { get { return Race.State == Race.Is.Idle || Race.State == Race.Is.Shown ? Of(7) : 1; } } // in a race all horses are equally fast
        public static float Mend { get { return Of(6) - 1; } } const float Blow = 60;
       

        // ---- how it grows ----
        static readonly float[] pend = new float[All.Length];
        static void Gain(int i, float p) { if (p <= 0) return; pend[i] += p * (i == 6 ? PaceIron : Pace); if (pend[i] < .25f) return; p = pend[i]; pend[i] = 0; /* small parts would be lost beside many points */ bool had = Has(i); int was = LevelAt(points[i]); points[i] = Mathf.Min(From(Top), points[i] + p); int l = LevelAt(points[i]); if (!had && Has(i)) Bag.Tell("New skill: " + All[i].n); else if (l > was && (l % 5 == 0 || was == 1)) Bag.Tell(All[i].n + " " + l); }
        [DefaultExecutionOrder(215)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { points = null; of = wrote = ""; seen = -1; if (Application.isBatchMode) return; var g = new GameObject("Body skills"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            Hero h; Vector3 at; float breath, hp, high, jumped; int row, dug; bool dashed;
            void LateUpdate()
            {
                if (!Live || Game.Now == Mode.Pick || Loading.On || Heroes.Free) { h = null; return; } var P = Game.I.hero; Load(); int dig = Bag.Life("mine") + Bag.Life("gath");
                if (P == h && !P.down)
                {
                    var d = P.pos - at; d.y = 0; float m = d.magnitude, dt = Time.deltaTime; bool feet = !Steed.Riding && !Steed.Behind && !Afloat.On && Dev.Fly == 0 && Dev.Run < 1.01f;
                    if (feet && m < 1 && m > 4 * dt && In.Held(Act.Sprint) && !P.Dashing) { Gain(2, m * .13f); Gain(1, m * .03f); }
                    if (Steed.Reins && m < 1.5f && m > 4 * dt) Gain(7, m * .1f);
                    if (!P.peace) { float used = breath - P.stamina; if (used > 0 && used < 40) Gain(1, used * .25f); float hurt = hp - P.hp; if (hurt > .4f && hurt < 99) { Gain(4, 1 + hurt * .5f); if (hurt >= Blow) Gain(6, Mathf.Min(25, hurt * .5f)); } if (P.Dashing && !dashed) Gain(3, 5); }
                    if (P.comboN > row) { Gain(0, (P.comboN - row) * 1.2f); Gain(3, (P.comboN - row) * (P.comboN > 10 ? .6f : .25f)); }
                    if (P.hp > 0 && P.hp < 100) P.hp = Mathf.Min(100, P.hp + Mend * 100 * dt);
                    if (P.height > 0 && high <= 0 && Time.time > jumped) { jumped = Time.time + 1.5f; Gain(5, P.peace ? 1 : 4); } if (dig > dug) Gain(0, Mathf.Min(12, (dig - dug) * 2));
                }
                h = P; at = P.pos; breath = P.stamina; hp = P.hp; high = P.height; row = P.comboN; dug = dig; dashed = P.Dashing; if (Time.unscaledTime > saveAt) { saveAt = Time.unscaledTime + 5; Save(); }
            }
            void OnApplicationQuit() { Save(); }
        }
    }
}
