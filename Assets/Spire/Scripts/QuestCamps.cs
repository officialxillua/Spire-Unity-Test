// A camp near the step of a quest holds as many as the step asks for: while the quest runs and the hero is there, those who are missing come back after a few seconds instead of some minutes. For every quest, also those that players have now. By Billy.
// Steps that lead from camp to camp on purpose (roam in the data) are left alone. Nobody can live on it: each step brings back only so many, and after that the camp is as slow as always.
// Whoever comes back near the hero walks in from the edge of the camp and is never put down close to him. A creature that needs more than ten minutes by nature gets no such help.
// Also here: what a step may ask for besides (near in the data): somebody close by, or a piece that one wears.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class QuestCamps : MonoBehaviour
    {
        const float Quick = QuestStar.Quick, Round = 52, Here = 75; static QuestCamps I; static readonly Dictionary<string, int> spent = new Dictionary<string, int>(); float wait;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { I = null; spent.Clear(); Quests.Beside = Beside; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Quest camps"); DontDestroyOnLoad(g); I = g.AddComponent<QuestCamps>(); }
        void LateUpdate() { if ((wait -= Time.deltaTime) > 0) return; wait = 1; if (Game.I != null && Game.I.hero != null && Game.Now == Mode.City && !Cave.On && !Menus.Showing) Beat(Time.time, Game.I.hero.pos); }

        static float Far(Vector3 a, float x, float z) { x -= a.x; z -= a.z; return Mathf.Sqrt(x * x + z * z); }
        static readonly List<Den> gone = new List<Den>();
        public static void Beat(float T, Vector3 me)
        {
            foreach (var id in Quests.Running)
            {
                var q = Quests.Get(id); if (q.on != 1) continue; for (int i = 0; i < q.goals.Length; i++)
                {
                    var o = q.goals[i]; if (o.e != "kill" || o.roam > 0 || o.x == 0 && o.z == 0 || q.have[i] >= o.n || o.w == null || !Quests.Due(q, i) || Far(me, o.x, o.z) > Here) continue; int need = o.n - q.have[i]; gone.Clear();
                    foreach (var d in Wild.Dens) { if (d.extra || d.hidden || d.k == null || d.k.res > 600 || Array.IndexOf(o.w, d.k.n) < 0 || Far(d.c, o.x, o.z) > Round) continue; if (d.f != null ? d.f.Alive : T + Quick >= d.back) need--; else gone.Add(d); }
                    if (need <= 0 || gone.Count == 0) continue; gone.Sort((a, b) => a.back.CompareTo(b.back)); string key = id + q.name + q.part + "/" + i; int s; spent.TryGetValue(key, out s);
                    foreach (var d in gone) { if (need <= 0 || s >= 4 * o.n + 4) break; if (d.back <= T + Quick) { need--; continue; } d.back = T + Quick; need--; spent[key] = ++s; }
                }
            }
        }

        // ---- where somebody comes back (Wild.cs) ----
        public const float Apart = 12, Close = 32; static readonly float[] Rims = { 17, 21, 14, 26 };
        /// where somebody of a camp round c may appear while the hero stands at me and looks along yaw. usual: the place in the middle, as always. False: nowhere just now
        public static bool Place(Vector3 c, Vector3 usual, Vector3 me, float yaw, out Vector3 p)
        {
            p = usual; if (Far(me, c.x, c.z) > Close && Far(me, usual.x, usual.z) > Close) return true; float best = -1e9f; bool found = false; float a0 = UnityEngine.Random.value * 6.283f;
            foreach (float r in Rims)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = a0 + i * .3927f; var q = new Vector3(c.x + Mathf.Sin(a) * r, 0, c.z + Mathf.Cos(a) * r); if (Far(me, q.x, q.z) < Apart || !Way(c, a, r)) continue; q.y = Wild.Y(q.x, q.z);
                    // behind his back is best, then as far as it goes
                    float x = q.x - me.x, z = q.z - me.z, m = Mathf.Sqrt(x * x + z * z), ahead = (x * Mathf.Sin(yaw) + z * Mathf.Cos(yaw)) / m, s = Mathf.Min(m, 30) - (ahead > .3f ? 14 : 0); if (s > best) { best = s; p = q; found = true; }
                }
                if (found) return true;
            }
            return false;
        }
        // is the ground free between the rim and the middle, so that he can walk in? The middle itself may be a fire
        static bool Way(Vector3 c, float a, float r)
        {
            float h = Wild.Y(c.x, c.z); for (float s = r; s > 4; s -= 1) { var q = new Vector3(c.x + Mathf.Sin(a) * s, 0, c.z + Mathf.Cos(a) * s); if (!Isle.Outside(q)) return false; float y = Wild.Y(q.x, q.z); if (y < -2.2f || Mathf.Abs(y - h) > 5) return false; var k = q; Game.I.Keep(ref k); if (Far(k, q.x, q.z) > .15f) return false; } return true;
        }

        static bool Beside(string what)
        {
            if (what != "worn 5") { foreach (var f in Fight.Foes) if (f.Alive && f.name == what && Far(Game.I.hero.pos, f.pos.x, f.pos.z) < 16) return true; return false; }
            // scale or better on the body. Whoever has made a piece that he cannot wear yet is let through
            var b = Bag.Me; string c = Bag.Class; foreach (int w in b.w) if (w != 0 && Gear.Rank(c, w) > 4) return true; foreach (int e in b.e) if (Gear.Fits(c, e) && Gear.Rank(c, e) > 4 && Gear.Level(c, e) <= Bag.HeroLevel) return false; return true;
        }
    }
}
