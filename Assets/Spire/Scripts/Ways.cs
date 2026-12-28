// Standing, walking, running, sprinting, jumping and dodging: sampled from the game itself, for every class, as a man and as a woman.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Way
    {
        static Dictionary<string, short[]> all; static readonly float[] At = { 1.6f, 3.4f, 5.5f, 7, 9.5f };
        static void Load()
        {
            all = new Dictionary<string, short[]>(); var t = Resources.Load<TextAsset>("SpireData/ways"); if (!t) return; var d = t.bytes; int o = 4, n = BitConverter.ToInt32(d, 0);
            for (int i = 0; i < n; i++) { int l = d[o++]; string k = System.Text.Encoding.ASCII.GetString(d, o, l); o += l; int c = BitConverter.ToInt32(d, o); o += 4; var a = new short[c]; Buffer.BlockCopy(d, o, a, 0, c * 2); o += c * 2; all[k] = a; }
        }
        readonly Dictionary<string, short[]> my = new Dictionary<string, short[]>(); public bool ok; public float[] ready;
        public Way(string cls, bool fem) { if (all == null) Load(); foreach (var k in new[] { "ready", "run0", "run1", "jump0", "jump1", "dash", "stand", "ease", "cad" }) { short[] a; if (all.TryGetValue(cls + (fem ? "_f." : "_m.") + k, out a)) my[k] = a; } ok = my.Count == 9; if (ok) ready = Get("ready", 0); }
        float[] Get(string k, int i) { var a = my[k]; var p = new float[29]; for (int j = 0; j < 29; j++) p[j] = a[i * 29 + j] / 4000f; return p; }
        float[] Two(string k, int a, int b, float t) { return Rig.Mix(Get(k, a), Get(k, b), t); }
        static void Speed(float v, out int i, out float t) { i = 0; while (i < 3 && v > At[i + 1]) i++; t = Mathf.Clamp01((v - At[i]) / (At[i + 1] - At[i])); }
        public float Cadence(float v) { int i; float t; Speed(v, out i, out t); var c = my["cad"]; return Mathf.Lerp(c[i], c[i + 1], t) / 4000f; }
        public float[] Run(float phase, float v, bool bare)
        {
            int i; float t; Speed(v, out i, out t); float u = Mathf.Repeat(phase / (Mathf.PI * 2), 1) * 16; int a = (int)u % 16, b = (a + 1) % 16; string k = bare ? "run1" : "run0"; var p = Rig.Mix(Two(k, i * 16 + a, i * 16 + b, u - (int)u), Two(k, (i + 1) * 16 + a, (i + 1) * 16 + b, u - (int)u), t);
            // longer steps: the new legs are longer, and feet that stand must not slide
            float m = (p[18] + p[22]) / 2; p[18] = m + (p[18] - m) * 1.22f; p[22] = m + (p[22] - m) * 1.22f; return p;
        }
        public float[] Jump(float u, bool run, bool bare) { u = Mathf.Clamp01(u) * 7.999f; int a = (int)u; int o = run ? 9 : 0; return Two(bare ? "jump1" : "jump0", o + a, o + a + 1, u - a); }
        public float[] Dash(float u, bool forward) { u = Mathf.Clamp01(u) * 7.999f; int a = (int)u; int o = forward ? 9 : 0; return Two("dash", o + a, o + a + 1, u - a); }
        float[] Loop(string k, float t, float rate, int n, int over) { int L = n - over; float u = Mathf.Repeat(t * rate, L); int a = (int)u; var p = Two(k, a, a + 1, u - a); if (a < over) { var q = Two(k, Mathf.Min(n - 1, L + a), Mathf.Min(n - 1, L + a + 1), u - a); p = Rig.Mix(q, p, Mathf.SmoothStep(0, 1, u / over)); } return p; }
        public float[] Stand(float t) { return Loop("stand", t, 8, 88, 14); }
        public float[] Ease(float t) { return Loop("ease", t, 6, 104, 14); }
        public static void Forget() { all = null; }
    }
}
