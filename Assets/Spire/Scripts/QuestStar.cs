// Where the star of a step points. A hunt points to the nearest creature that is there now, a gathering to the nearest plant or stone that has grown back; everything else to the place that stands in the file. By Billy.
// Asked by the compass (MenusHud.cs), the round map (MenusMap.cs) and the map (MapMore.cs).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class QuestStar
    {
        /// so many seconds until somebody of a camp comes back while a quest asks for him (QuestCamps.cs)
        public const float Quick = 12; class One { public Vector2 at; public float t = -9; } static readonly Dictionary<GoalD, One> all = new Dictionary<GoalD, One>(); static readonly string[] Grows = { "moonwort", "iron", "wood" };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); }
        public static Vector2 At(GoalD g)
        {
            var home = new Vector2(g.x, g.z); if (g.e != "kill" && g.e != "gather" || g.w == null || g.w.Length == 0 || Cave.On || Game.I == null || Game.I.hero == null) return home; One o; if (!all.TryGetValue(g, out o)) all[g] = o = new One { at = home }; if (Time.unscaledTime - o.t < .5f) return o.at; o.t = Time.unscaledTime;
            // whoever it pointed to a moment ago keeps the star unless another one is a good deal nearer
            var P = Game.I.hero.pos; var me = new Vector2(P.x, P.z); var was = o.at; float bd = 1e9f; var best = home; Action<Vector2> look = p => { float d = (p - me).magnitude - ((p - was).magnitude < 9 ? 15 : 0); if (d < bd) { bd = d; best = p; } };
            if (g.e == "kill") { if (Wild.Kind(g.w[0]) == null) return o.at = home; foreach (var d in Wild.Dens) { if (d.extra || d.hidden || d.k == null || Array.IndexOf(g.w, d.k.n) < 0) continue; if (!(d.f != null && d.f.Alive) && Time.time + Quick + 1 < d.back) continue; var p = d.f != null ? d.f.pos : d.c; look(new Vector2(p.x, p.z)); } }
            else foreach (var n in Wild.Nodes) if (Time.time > n.back && Array.IndexOf(g.w, Grows[n.k]) >= 0) look(new Vector2(n.p.x, n.p.z));
            return o.at = best;
        }
    }
}
