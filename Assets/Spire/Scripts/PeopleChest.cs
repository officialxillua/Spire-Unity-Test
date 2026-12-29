// The lower half of the Chest slider. The faces' own measure ("chest" in body_f) hardly makes a woman's chest smaller, so what stands out is drawn back towards the ribs here, and every outfit follows by the same way. By Jerry Jr, for Owen.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class PeopleChest
    {
        public const string Id = "chest, less";
        /// how much is drawn back: the standard, with the slider at its lowest, and at its highest the body as it was made
        const float Standard = .48f, Least = .70f;
        public static float Of(PersonLook l) { if (!l.female) return 0; float v = Mathf.Clamp(l["chest"], -100, 100) / 100f; return v < 0 ? Mathf.Lerp(Standard, Least, -v) : Mathf.Lerp(Standard, 0, v); }

        static float Ez(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }
        static float Ease(float a, float b, float x) { return Ez((x - a) / (b - a)); }
        // Round the trunk, for every height and every direction, it is known how far out the bare body reaches, and how far out ribs alone would reach: a plain oval that runs straight from the waist to the armpits.
        // All that stands out over the ribs goes back by the same share, in front, at the sides and behind them, so the chest gets smaller as a whole and stays one round shape with the body (Owen, 29 December).
        // Cloth goes exactly as far as the skin beneath it, so nothing comes through
        const int Nt = 72, Ny = 72; const float Step = .005f, Y0 = 1.24f, Mid = -.02f, Wide0 = .103f, Wide1 = .122f, Oval = 2.5f; static float[] pull;
        static readonly float[] FrontY = { 1.28f, 1.36f, 1.44f, 1.50f, 1.575f }, FrontZ = { .084f, .082f, .066f, .042f, .003f };
        static float Front(float y) { if (y <= FrontY[0]) return FrontZ[0]; for (int i = 1; i < FrontY.Length; i++) if (y <= FrontY[i]) return Mathf.Lerp(FrontZ[i - 1], FrontZ[i], (y - FrontY[i - 1]) / (FrontY[i] - FrontY[i - 1])); return FrontZ[FrontZ.Length - 1]; }
        /// how far a point of the skin or of the cloth over it goes at full measure. Says no if it stays where it is. The arms are left alone
        public static bool Shift(Vector3 p, out Vector3 v)
        {
            v = Vector3.zero; float a = Mathf.Abs(p.x); if (pull == null || a >= .20f || p.y <= 1.255f || p.y >= 1.59f) return false; float z = p.z - Mid, r = Mathf.Sqrt(p.x * p.x + z * z); if (r < 1e-4f) return false;
            float t = (Mathf.Atan2(z, p.x) + Mathf.PI) / (2 * Mathf.PI) * Nt, b = Mathf.Clamp((p.y - Y0) / Step, 0, Ny - 1.001f); int i = Mathf.FloorToInt(t), j = (int)b; t -= i; b -= j; i %= Nt; int n = (i + 1) % Nt;
            float d = Mathf.Lerp(Mathf.Lerp(pull[j * Nt + i], pull[j * Nt + n], t), Mathf.Lerp(pull[(j + 1) * Nt + i], pull[(j + 1) * Nt + n], t), b) * (1 - Ease(.15f, .20f, a)) * Ease(0, .05f, r); if (d < 1e-5f) return false; v = new Vector3(-p.x / r * d, 0, -z / r * d); return true;
        }
        public static void Learn(Vector3[] P, int[] tris)
        {
            const int Fine = 10; var far = new float[Ny * Nt]; for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = P[tris[t]], b = P[tris[t + 1]], c = P[tris[t + 2]]; if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) <= 1.23f || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) >= 1.61f || Mathf.Max(Mathf.Abs(a.x), Mathf.Max(Mathf.Abs(b.x), Mathf.Abs(c.x))) >= .17f) continue;
                for (int m = 0; m <= Fine; m++) for (int k = 0; k <= Fine - m; k++) { var p = (a * m + b * k + c * (Fine - m - k)) / Fine; int j = Mathf.RoundToInt((p.y - Y0) / Step); if (j < 0 || j >= Ny) continue; float z = p.z - Mid; int i = Mathf.RoundToInt((Mathf.Atan2(z, p.x) + Mathf.PI) / (2 * Mathf.PI) * Nt) % Nt; far[j * Nt + i] = Mathf.Max(far[j * Nt + i], Mathf.Sqrt(p.x * p.x + z * z)); }
            }
            for (int q = 0; q < 20; q++) { var was = (float[])far.Clone(); bool holes = false; for (int j = 0; j < Ny; j++) for (int i = 0; i < Nt; i++) if (was[j * Nt + i] == 0) { holes = true; far[j * Nt + i] = Mathf.Max(was[j * Nt + (i + 1) % Nt], was[j * Nt + (i + Nt - 1) % Nt]); } if (!holes) break; }
            var d = new float[Ny * Nt]; for (int j = 0; j < Ny; j++)
            {
                float y = Y0 + j * Step, wide = Wide0 + (Wide1 - Wide0) * Mathf.Clamp((y - 1.28f) / .22f, 0, 1.3f), front = Front(y) - Mid, back = 0, much = Ease(1.26f, 1.32f, y) * (1 - Ease(1.48f, 1.57f, y)); for (int i = 0; i < Nt; i++) back = Mathf.Max(back, -Mathf.Sin(i * 2 * Mathf.PI / Nt - Mathf.PI) * far[j * Nt + i]); back += .002f;
                for (int i = 0; i < Nt; i++) { float g = i * 2 * Mathf.PI / Nt - Mathf.PI, co = Mathf.Abs(Mathf.Cos(g)), si = Mathf.Sin(g); d[j * Nt + i] = Mathf.Max(0, far[j * Nt + i] - Mathf.Pow(Mathf.Pow(co / wide, Oval) + Mathf.Pow(Mathf.Abs(si) / (si > 0 ? front : back), Oval), -1 / Oval)) * much; }
            }
            // so that no edge stays: the middle of the neighbours, twice
            for (int q = 0; q < 2; q++) { var o = new float[d.Length]; for (int j = 0; j < Ny; j++) for (int i = 0; i < Nt; i++) { float sum = 0; for (int k = -2; k <= 2; k++) sum += d[j * Nt + (i + k + Nt) % Nt]; o[j * Nt + i] = sum / 5; } for (int j = 0; j < Ny; j++) for (int i = 0; i < Nt; i++) { float sum = 0; for (int k = -3; k <= 3; k++) sum += o[Mathf.Clamp(j + k, 0, Ny - 1) * Nt + i]; d[j * Nt + i] = sum / 7; } }
            pull = d;
        }
        /// the same for an outfit: one more measure behind those it has
        public static WearData.Morph[] With(WearData.Morph[] has, Vector3[] P) { if (pull == null) return has; var at = new List<int>(); var v = new List<Vector3>(); for (int i = 0; i < P.Length; i++) { Vector3 d; if (Shift(P[i], out d)) { at.Add(i); v.Add(d); } } var o = new WearData.Morph[has.Length + 1]; has.CopyTo(o, 0); o[has.Length] = new WearData.Morph { id = Id, s = 1, at = at.ToArray(), v = v.ToArray() }; return o; }
    }
}
