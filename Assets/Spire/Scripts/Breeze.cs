// The wind. There is one for the whole game: grass, trees, crops, flowers, falling leaves, motes, capes, skirts and hair all ask the same gusts, so a gust can be seen running over the meadow, into a tree and into a cape.
// Swing.Blow is how hard it blows (dev menu), Swing.From where to. The shaders hold the same sum as Breeze.At: change both together (SpireGust in Grass, Plant, Crop, Tree and Wood).
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [DefaultExecutionOrder(-90)]
    public class Breeze : MonoBehaviour
    {
        static readonly int Id = Shader.PropertyToID("_SpireWind"); static float T, sx, sz; static readonly List<ParticleSystem> motes = new List<ParticleSystem>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { motes.RemoveAll(p => !p); var g = new GameObject("Breeze"); DontDestroyOnLoad(g); g.AddComponent<Breeze>(); }
        public static void Take(ParticleSystem p) { motes.Add(p); }
        public static Vector3 Way { get { return new Vector3(Mathf.Sin(Swing.From), 0, Mathf.Cos(Swing.From)); } }
        // a strong wind bends things further, but never twice as far for twice the wind
        public static float Force { get { return Swing.Blow < 1 ? Swing.Blow : Mathf.Min(3.4f, 1 + (Swing.Blow - 1) * .48f); } }
        // the gust at a place, about 0 to 1.3
        public static float At(Vector3 p)
        {
            float s = p.x * sx + p.z * sz, c = p.x * sz - p.z * sx, slow = .5f + .5f * Mathf.Sin(T * .11f + .7f * Mathf.Sin(T * .047f));
            return Mathf.Max(0, (.38f + .62f * slow) * (.55f + .42f * Mathf.Sin(s * .055f - T * 1.05f + 1.3f * Mathf.Sin(c * .021f + T * .07f)) + .24f * Mathf.Sin(s * .13f - T * 2.1f + c * .045f)));
        }
        void Update()
        {
            T += Time.deltaTime; if (T > 57119.9f) T = 0; sx = Mathf.Sin(Swing.From); sz = Mathf.Cos(Swing.From); Shader.SetGlobalVector(Id, new Vector4(sx, sz, Force, T)); var cam = Camera.main; if (!cam) return; var w = Way * (At(cam.transform.position) * Force * 1.5f);
            for (int i = motes.Count - 1; i >= 0; i--) { if (!motes[i]) { motes.RemoveAt(i); continue; } var v = motes[i].velocityOverLifetime; v.x = new ParticleSystem.MinMaxCurve(w.x - .35f, w.x + .5f); v.z = new ParticleSystem.MinMaxCurve(w.z - .4f, w.z + .4f); }
        }
    }
}
