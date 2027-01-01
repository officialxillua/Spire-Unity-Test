// Somebody who strikes while he sits (Kit, 31 December: two on one horse). A recorded blow leads the whole body; here it keeps only what is above the hips: hips and legs stay in the
// saddle as the pose has them, the rest turns to where he looks (that is how far the pose turns the chest, cur[5]), and what lies in the hands goes with the hands.
// The blow itself, its times and its reach are not touched. Asked for anew before every Set, like Free and Steps; without it nothing here does anything.
using UnityEngine;

namespace SpireTest
{
    public partial class Rig
    {
        /// he sits on something: a blow moves him only from the hips up
        public bool Saddle; Quaternion[] sat; Vector3 satHip; bool[] below; Quaternion[] belowOf; const float Upright = 50;
        // before the blow is laid on: how he sits
        void SaddleIn()
        {
            if (!Saddle) return; var f = man; int n = f.rot.Length; if (sat == null || sat.Length != n) sat = new Quaternion[n]; System.Array.Copy(f.rot, sat, n); satHip = f.at[hips]; if (belowOf == f.rot && below != null) return;
            belowOf = f.rot; below = new bool[n]; for (int i = 0; i < n; i++) { string s = f.body.names[i]; below[i] = i == hips || s.Contains("Leg") || s.Contains("Foot") || s.Contains("Toe"); }
        }
        // after it: back into the saddle
        void SaddleOut()
        {
            if (!Saddle) return; Saddle = false; var f = man; float k = struck <= 0 ? 0 : struck * struck * (3 - 2 * struck); if (waltz != null) k = Mathf.Max(k, waltz.Weight); if (k <= 0) return; int n = f.rot.Length;
            Vector3 h0 = f.at[hand[0]], h1 = f.at[hand[1]], e0 = f.at[fore[0]], e1 = f.at[fore[1]]; Quaternion H0 = f.rot[hand[0]], H1 = f.rot[hand[1]], E0 = f.rot[fore[0]], E1 = f.rot[fore[1]];
            var T = Quaternion.Euler(0, -cur[5] * Deg * k, 0); var u = T * f.rot[upper] * Vector3.up; float a = Vector3.Angle(u, Vector3.up); if (a > Upright) T = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(u, Vector3.up), (a - Upright) / a) * T; // nobody turns head over heels on a horse
            for (int i = 0; i < n; i++) f.rot[i] = below[i] ? sat[i] : T * f.rot[i]; f.at[hips] = satHip; for (int i = 1; i < n; i++) f.Chain(i);
            // forearms first: the weapons hang on them
            Transform w0 = b[11], w1 = b[15]; Vector3 p0 = w0.position, p1 = w1.position; Quaternion q0 = w0.rotation, q1 = w1.rotation; With(b[4], b[4].position, b[4].rotation, fore[0], e0, E0); With(b[6], b[6].position, b[6].rotation, fore[1], e1, E1); With(w0, p0, q0, hand[0], h0, H0); With(w1, p1, q1, hand[1], h1, H1);
        }
        // something that lay in or on a bone goes with it to where the bone is now
        void With(Transform t, Vector3 p, Quaternion q, int bone, Vector3 was, Quaternion turned)
        {
            var f = man; float S = f.size; var d = f.rot[bone] * Quaternion.Inverse(turned); var l = root.InverseTransformPoint(p) / S - was; t.SetPositionAndRotation(root.TransformPoint((f.at[bone] + d * l) * S), root.rotation * d * Quaternion.Inverse(root.rotation) * q);
        }
    }
}
