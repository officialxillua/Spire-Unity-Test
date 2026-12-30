// What one sees of the Warlock's pet quests: purple fires, the stones of Cairn, and the pets themselves before they belong to him. The bodies are the ones they have beside him later. By Billy.
// Everything here is only there as long as it is asked for: what was not named in the last pictures goes by itself.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class PetShow : MonoBehaviour
    {
        class Seen { public FiendBody body; public Vector3 p; public float a, until; public string wants; } class Thing { public GameObject g; public float until; }
        static PetShow I; static readonly Seen[] seen = new Seen[5]; static readonly Dictionary<string, Thing> things = new Dictionary<string, Thing>(); static readonly Mesh[] stone = new Mesh[4]; static Mesh bowl;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { I = null; Array.Clear(seen, 0, seen.Length); things.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Pet quests"); DontDestroyOnLoad(g); I = g.AddComponent<PetShow>(); }

        /// this pet stands here and looks that way. Call it in every picture
        public static void Stand(int k, Vector3 p, float yaw, float dt)
        {
            var s = seen[k]; if (s == null) { seen[k] = s = new Seen { p = p, a = yaw, body = WarlockWays.BodyFor(k == 1 ? 11 : k, false) }; Fx.Burst(p + Vector3.up * .6f, 16, Fx.Hex, 3, 4); }
            float v = (p - s.p).magnitude / Mathf.Max(.001f, dt); s.p = p; s.a += Mathf.DeltaAngle(s.a * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-5 * dt)); s.until = Time.time + .3f; if (s.wants != null && s.body.Ready) { s.body.Do(s.wants); s.wants = null; } s.body.Set(s.p, s.a, Mathf.Min(v, 6), 0, 0, 1, dt);
        }
        public static void Do(int k, string move) { if (seen[k] != null) seen[k].wants = move; } public static void Hurt(int k) { if (seen[k] != null) seen[k].body.Hurt(); }
        /// it was seen, and is not there any more
        public static void Gone(int k, Vector3 p) { if (seen[k] != null) { seen[k].body.Leave(); seen[k] = null; } Fx.Burst(p + Vector3.up, 14, new Color(.70f, .48f, 1), 2, 3); Sfx.Play("whoosh", .4f, 1.5f); }
        /// from now on it goes with the hero, and it comes from where it stood
        public static void Learned(int k) { Vector3? from = null; if (seen[k] != null) { from = seen[k].p; seen[k].body.Destroy(); seen[k] = null; } WarlockWays.Learned(k, from); }

        public static void Stone(string key, Vector3 p, int which)
        {
            var t = Get(key, () => { int n = which % stone.Length; if (!stone[n]) { var c = new Wild.Clay(); float[] w = { .46f, .40f, .36f, .44f }, h = { .26f, .30f, .20f, .15f }; c.Ball(Vector3.zero, new Vector3(w[n], h[n], .30f), "#444a78", "#9aa5d2", .10f, 40 + n); c.Ball(new Vector3(.12f, h[n] * .55f, .05f), new Vector3(w[n] * .5f, h[n] * .5f, .20f), "#5d4f7a", "#b3a3c6", .10f, 50 + n); stone[n] = c.Made("Stone of Cairn"); } return stone[n]; }); t.g.transform.position = p;
        }
        /// an old fire bowl on three feet, and its flame
        public static void Bowl(string key, Vector3 p, bool burns)
        {
            var t = Get("bowl" + key, () => { if (!bowl) { var c = new Wild.Clay(); c.Turn(new[] { .10f, .30f, .34f, .42f, .46f, .60f, .40f, .60f, .30f, .48f, .001f, .46f }, 12, Matrix4x4.identity, "#34323f", "#6a6878"); for (int i = 0; i < 3; i++) { float a = i * 2.094f; c.Ball(new Vector3(Mathf.Sin(a) * .26f, .20f, Mathf.Cos(a) * .26f), new Vector3(.05f, .22f, .05f), "#34323f", "#6a6878", 0, 7); } bowl = c.Made("Fire bowl"); } return bowl; }); t.g.transform.position = p; if (burns) WarlockWays.QuestFlame(p + Vector3.up * .5f, 1);
        }
        static Thing Get(string key, Func<Mesh> made) { Thing t; if (!things.TryGetValue(key, out t) || !t.g) things[key] = t = new Thing { g = Geo.Put(made(), null, Vector3.zero) }; t.until = Time.time + .3f; return t; }
        /// her light falls past the hero onto the grass, and grows the nearer she is
        public static void Ahead(Vector3 p, float yaw, float k) { var f = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); for (int i = 0; i < 5; i++) Fx.Dot(p + f * (1.6f + i * 1.1f) + Vector3.up * .08f, .9f + .5f * i, new Color(.70f, .48f, 1), .10f + .30f * k * (1 - i * .15f)); }
        /// the light in his iron runs along the edge. u: how far
        public static void Edge(Vector3 at, Vector3 f, float u) { var s = new Vector3(f.z, 0, -f.x); var a = at + f * .7f + Vector3.up * .5f - s * .7f; var b = at + f * .7f + Vector3.up * 2.1f + s * .7f; Fx.Strip(a, Vector3.Lerp(a, b, u), .02f, .06f, Fx.Hex, .5f, 1); Fx.Dot(Vector3.Lerp(a, b, u), u >= 1 ? .7f : .3f, Fx.Hex, u >= 1 ? .9f : .5f); }

        readonly List<string> old = new List<string>();
        void LateUpdate() { float T = Time.time; for (int k = 0; k < seen.Length; k++) if (seen[k] != null && T > seen[k].until) { seen[k].body.Leave(); seen[k] = null; } old.Clear(); foreach (var t in things) if (T > t.Value.until) old.Add(t.Key); foreach (var k in old) { if (things[k].g) Destroy(things[k].g); things.Remove(k); } }
    }

    public static partial class WarlockWays
    {
        public static void QuestFlame(Vector3 p, float size) { for (int i = 0; i < 4; i++) Tongue(p + Dir(i * 1.571f, .13f * size), .75f * size, .11f * size, i * 2.3f, 1); Fx.Dot(p + Vector3.up * .3f, 1.5f * size, Lick, .16f); }
        /// this pet belongs to him from now on, and comes at once if it can
        public static void Learned(int k, Vector3? from)
        {
            if (!PetOk(k)) return; health[k] = 1; restTill[k] = 0; changeAt = 0; heel = false; if (Fight.P == null || Fight.P.c.id != Cls) return; wishOf = Who.P; wishRead = true; if (Main != null && Main.kind == k) return; Call(k); var w = Main; if (w != null && w.kind == k && from != null && Far(from.Value, w.p) < 25) w.p = On(from.Value); Hud.Note(Pets[k].name + " goes with you from now on. Key R", 4);
        }
    }
}
