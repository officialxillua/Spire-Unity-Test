// Dev mode, page Pets: the helpers that classes call, without their quests and abilities (Owen, 30 December). Only in the Unity editor.
#if UNITY_EDITOR
using System;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        /// one pet for the side of the Warlock: 1 Cinder or Nettle, 2 Grudge, 3 Cairn, 4 Hush. -1: whoever is out goes. Rested and whole
        public static void DevCall(int k, bool cinder = true)
        {
            ClassQuests.EveryPet = true; if (k < 0) { for (int q = fiends.Count - 1; q >= 0; q--) if (fiends[q].uncle || fiends[q].guest) Gone(fiends[q]); }
            if (k == 1 && CinderOn != cinder) CinderTurn(); if (k > 0) { health[k] = 1; restTill[k] = 0; } changeAt = 0; Call(k);
        }
        /// all of them for a minute
        public static void DevAll() { var p = Fight.P; if (!Room(p) || !Awake()) { Hud.Note("Not here", 1.4f); return; } for (int k = 1; k < Pets.Length; k++) Come(k, p.pos + Quaternion.Euler(0, k * 72, 0) * p.Fwd * 2.4f, 60, 1); }
        public static void DevGullet() { var p = Fight.P; if (!Room(p) || !Awake()) { Hud.Note("Not here", 1.4f); return; } var o = Uncle; if (o != null) Gone(o); var at = On(me.Inside(p.Front(2.6f))); fiends.Add(new Fiend { uncle = true, body = new FiendBody(3), p = at, a = p.a, life = 60, hp = 200, max = 200, cool = 1, D = 1 }); Fx.Shock(at, 5, Fx.Hex, .6f); Fx.Dust(at, 24, 8); Sfx.Play("roar", 1, .62f, at); Hud.Note("Gullet", 1.4f); }
    }

    public static class DevSummon
    {
        /// the little fox stands beside the Enchantress without its ability
        public static bool Fox;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { Fox = false; }
        /// helpers of the Necromancer: with their bare hands, or with a spade
        public static void Bones(int n, bool spade)
        {
            var p = Fight.P; if (!WarlockWays.CanBe(p)) { Hud.Note("Not here", 1.4f); return; } int had = Fight.Minions.Count; if (had + n > 12) { Hud.Note("Twelve are the most", 1.4f); return; }
            for (int i = 0; i < n; i++) { float g = p.a + (had + i) * 1.05f; var at = p.Inside(p.pos + new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)) * 1.8f); if (Wild.On) at.y = Wild.Y(at.x, at.z); var r = new Rig("skeleton", .94f, 1, DB.Kinds["grunt"].stand); r.Wear(Geo.Body("body_bone_g")); Fight.Minions.Add(new Minion { rig = r, p = at, a = p.a, life = 60, cool = .9f, spade = spade }); Fx.Dust(at, 8); } Sfx.Play("boom", .4f, 1.3f);
        }
        public static void Rest() { foreach (var m in Fight.Minions) m.life = m.t; }
    }
}
#endif
