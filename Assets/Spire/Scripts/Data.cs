// The numbers of the game, read from Resources/SpireData. Change the .json files to balance; no code needed.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [Serializable] public class HitD { public float t, dmg, R, arc, kb, lift; public string flag = ""; }
    [Serializable] public class ModD
    {
        public string n, t;
        // R reach, D damage, T cooldown, C cost, L lasting, k push; num more pieces, x something special,
        // g energy per enemy hit, b burn, s slow, H share of damage healed, i untouchable, v faster, h heal, l lift, u stun, w thick skin for so many seconds
        public float R = 1, D = 1, T = 1, C = 1, L = 1, k = 1, num, x, g, b, s, H, i, v, h, l, u, w;
    }
    [Serializable] public class SkillD { public string name, move, desc; public float cost, cd; public int lv, pic = -1; public HitD[] hits; public ModD[] mods; }
    [Serializable] public class ClassD
    {
        public string id, name, blurb, res, launch, zName, color, way, role, wayDesc;
        public float rng, def_, sp, lc, zCd, dash; public int far, block;
        public string[] chain, air; public float[] stance, runA, runB; public SkillD[] skills; public ClassD Copy() { return (ClassD)MemberwiseClone(); }
    }
    [Serializable] public class ClassFile { public ClassD[] classes; }
    [Serializable] public class KeyD { public float t; public float[] p; public float e = 1; }
    [Serializable] public class MoveD { public string id; public float d, c, inv; public float[] mv, spin, col; public int heavy; public HitD[] hits; public KeyD[] k; }
    [Serializable] public class MoveFile { public MoveD[] moves; }
    [Serializable] public class EvD { public float t, a; public string k; }
    [Serializable] public class BlowD
    {
        public string id; public float w, a, rc, R, arc, dmg, rx, line, tk;
        public int big, un, lw, spin, sky, orb, nt, tired; public float[] lp, h, st; public EvD[] ev; public KeyD[] k;
    }
    [Serializable] public class AnimD { public float len; public KeyD[] k; }
    [Serializable] public class PickD { public string m; public float w, lo, hi, cd; public int ph; }
    [Serializable] public class KindD
    {
        public string id; public float hp, sp, r, s; public int twin; public float[] stand;
        public AnimD spawn, die, air, down, rc, stun, rise; public AnimD[] hurt; public PickD[] pick;
    }
    [Serializable] public class FoeFile { public BlowD[] attacks; public KindD[] kinds; public AnimD roar; public float[] hurt0, hurt1, jump0, jump1, jump2, jump3; }
    [Serializable] public class FloorD { public string n, boss, theme, tip; public float[] c; public float every; public Color Col { get { return new Color(c[0], c[1], c[2]); } } }
    [Serializable] public class FloorFile { public FloorD[] floors; }

    public static class DB
    {
        public static ClassD[] Classes; public static FloorD[] Floors; public static FoeFile Foes;
        public static readonly Dictionary<string, MoveD> Moves = new Dictionary<string, MoveD>();
        public static readonly Dictionary<string, BlowD> Blows = new Dictionary<string, BlowD>();
        public static readonly Dictionary<string, KindD> Kinds = new Dictionary<string, KindD>();
        // strength of the enemies and of their blows on the ten levels of the Spire (Dalton, 1 January). Its enemies are of level 2 to 20.
        // Measured so that level ten is as hard for a hero of level 20 in the best gear, refined to +10, as it was before for a hero of level 10; whoever brings less has a harder time of it
        public static readonly float[] FloorHp = { 0, 1.35f, 1.9f, 2.4f, 2.95f, 3.5f, 4.2f, 5, 6, 7.1f, 8.4f };
        public static readonly float[] FloorDmg = { 0, 1.35f, 1.4f, 1.5f, 1.55f, 1.65f, 1.75f, 1.85f, 1.95f, 2.05f, 2.2f };
        public static int FloorLevel(int floor) { return 2 * Mathf.Clamp(floor, 1, 10); }
        /// how hard the blows of the Spire are for a hero of this level: as out on the land (Wild.Gap), each level he lacks counts for an eighth. Anywhere else this counts for nothing
        public static float FloorBlow(int level) { return Game.Now != Mode.Spire ? 1 : FloorDmg[Fight.Floor] * (1 + .12f * Mathf.Max(0, FloorLevel(Fight.Floor) - level)); }
        static readonly string[][] WavesA = { new[] { "grunt", "grunt", "grunt" }, new[] { "skirm", "skirm", "grunt", "grunt" }, new[] { "grunt", "skirm", "caster", "caster", "grunt" } };
        static readonly string[][] WavesB = { new[] { "grunt", "grunt", "skirm" }, new[] { "skirm", "skirm", "grunt", "caster" }, new[] { "grunt", "grunt", "skirm", "caster", "caster" } };
        static readonly string[][] WavesC = { new[] { "grunt", "skirm", "skirm", "grunt" }, new[] { "caster", "grunt", "skirm", "skirm", "caster" }, new[] { "grunt", "grunt", "grunt", "skirm", "skirm", "caster" } };
        static readonly string[][] WavesD = { new[] { "grunt", "grunt", "skirm", "caster" }, new[] { "skirm", "skirm", "skirm", "caster", "caster", "grunt" }, new[] { "grunt", "grunt", "grunt", "skirm", "caster", "caster", "skirm" } };
        public static string[] Wave(int floor, int wave)
        {
            if (wave >= 4) return new[] { "boss" };
            return (floor < 2 ? WavesA : floor < 5 ? WavesB : floor < 8 ? WavesC : WavesD)[wave - 1];
        }
        public static int XpFor(int level) { return Mathf.RoundToInt((120 + 110 * Mathf.Pow(level - 1, 1.1f)) / 10f) * 10; }

        static T Read<T>(string name)
        {
            var t = Resources.Load<TextAsset>("SpireData/" + name);
            if (t == null) throw new Exception("Spire: the data file " + name + " is missing from Resources/SpireData");
            return JsonUtility.FromJson<T>(t.text);
        }
        /// how much of its energy and stamina a class spends. The Blade Dancer half (Dalton, 31 December): on abilities, blows, dashes, jumps and running
        public static float Thrift(string cls) { return cls == "dance" ? .5f : 1; }
        public static void Load()
        {
            if (Classes != null) return;
            foreach (var m in Read<MoveFile>("moves").moves) Moves[m.id] = m; foreach (var m in Read<MoveFile>("waymoves").moves) Moves[m.id] = m; // the second and third ways
            Foes = Read<FoeFile>("foes");
            foreach (var b in Foes.attacks) Blows[b.id] = b;
            foreach (var k in Foes.kinds) Kinds[k.id] = k;
            Floors = Read<FloorFile>("floors").floors;
            Classes = Read<ClassFile>("classes").classes; foreach (var c in Classes) if (Thrift(c.id) != 1) { foreach (var s in c.skills) s.cost *= Thrift(c.id); c.dash *= Thrift(c.id); c.lc *= Thrift(c.id); }
        }
    }
}
