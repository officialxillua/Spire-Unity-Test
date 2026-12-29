// What one hears of the weather: rain, wind and thunder. Weather.cs says how much of each (Go, once a picture) and when lightning strikes (Thunder); nothing else is needed.
// Nothing here has a beginning that could come round: rain is two steady beds of unlike length (73.1 s and 59.3 s), wind two of 83.7 s and 61.9 s, each entered at a random place. Thunder is never in the beds: 18 recordings, 4 near, 6 middling, 8 far, and the same one does not come back soon.
// All of it follows "loud" (master volume, Weather slider and Owen's .7). Files: Resources/SpireSound/storm.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class StormSound : MonoBehaviour
    {
        // name, and a letter for the recording it was cut from: two of one recording do not follow each other if there is another
        static readonly string[] Claps = { "near1 a", "near2 b", "near3 a", "near4 c", "mid1 d", "mid2 b", "mid3 e", "mid4 f", "mid5 a", "mid6 g", "far1 d", "far2 e", "far3 b", "far4 e", "far5 h", "far6 i", "far7 a", "far8 d" };
        static readonly string[] Beds = { "rain_light", "rain_heavy", "wind1", "wind2" };
        class Roll { public AudioSource s; public AudioLowPassFilter dull; public float v, open, end; }
        static StormSound I; static int told = -9; static float rainV, windV, heavy, loud; static bool roof;
        readonly AudioSource[] bed = new AudioSource[Beds.Length]; readonly ResourceRequest[] bedAsk = new ResourceRequest[Beds.Length], clapAsk = new ResourceRequest[Claps.Length]; readonly int[] played = new int[Claps.Length]; readonly List<Roll> rolls = new List<Roll>(); readonly List<int> pick = new List<int>(); int count; char last; float here;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { I = null; told = -9; }

        /// once a picture while there is weather. rain 0 to 1; how loud rain and wind are to be; all: what all weather is multiplied by; under a roof thunder is duller
        public static void Go(float rain, float rainLoud, float windLoud, float all, bool inside)
        {
            if (In.Robot || !Application.isPlaying) return; told = Time.frameCount; rainV = rainLoud; windV = windLoud; loud = all; roof = inside; heavy = Mathf.InverseLerp(.35f, .95f, rain);
            if (I || rain < .02f && windLoud <= 0) return; var g = new GameObject("Storm sound"); DontDestroyOnLoad(g); I = g.AddComponent<StormSound>();
        }
        /// lightning struck d metres away (130 to 420); side -1 left to 1 right
        public static void Thunder(float d, float side) { if (I && !In.Robot && Application.isPlaying) I.Clap(d, side); }

        AudioSource Source(string n, bool loop) { var g = new GameObject(n); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0; s.volume = 0; s.priority = 40; return s; }
        void Awake()
        {
            for (int i = 0; i < Beds.Length; i++) { bed[i] = Source(Beds[i], true); bedAsk[i] = Resources.LoadAsync<AudioClip>("SpireSound/storm/" + Beds[i]); }
            for (int i = 0; i < Claps.Length; i++) clapAsk[i] = Resources.LoadAsync<AudioClip>("SpireSound/storm/" + Claps[i].Split(' ')[0]);
            for (int i = 0; i < 3; i++) { var s = Source("Thunder", false); s.priority = 30; rolls.Add(new Roll { s = s, dull = s.gameObject.AddComponent<AudioLowPassFilter>() }); }
        }
        static AudioClip Ready(ResourceRequest q) { if (!q.isDone) return null; var c = q.asset as AudioClip; return c && c.loadState == AudioDataLoadState.Loaded ? c : null; }
        static char Tape(int i) { return Claps[i][Claps[i].Length - 1]; }

        void Clap(float d, float side)
        {
            // near ones are the rarest, about one in six. Of the right kind: one of the half that has been silent longest
            string kind = d < 175 ? "near" : d < 265 ? "mid" : "far"; pick.Clear(); for (int i = 0; i < Claps.Length; i++) if (Claps[i].StartsWith(kind, System.StringComparison.Ordinal) && Ready(clapAsk[i])) pick.Add(i); if (pick.Count == 0) return;
            int n = pick.Count; for (int i = 0; i < n; i++) { int j = Random.Range(i, n), x = pick[i]; pick[i] = pick[j]; pick[j] = x; } pick.Sort((a, b) => played[a].CompareTo(played[b])); if (n > 1) pick.RemoveRange((n + 1) / 2, n - (n + 1) / 2);
            if (pick.Exists(i => Tape(i) != last)) pick.RemoveAll(i => Tape(i) == last); int k = pick[Random.Range(0, pick.Count)]; played[k] = ++count; last = Tape(k);
            // a free voice, or the one that ends first
            var r = rolls[0]; foreach (var q in rolls) if (q.end < r.end) r = q; var c = Ready(clapAsk[k]); float far = Mathf.InverseLerp(130, 420, d), wait = Mathf.Lerp(.4f, 3.2f, far) * Random.Range(.85f, 1.15f), pitch = Random.Range(.92f, 1.05f);
            r.s.Stop(); r.s.clip = c; r.s.pitch = pitch; r.s.panStereo = Mathf.Clamp(side, -1, 1) * .35f; r.v = Mathf.Lerp(1, .55f, d / 420) * Random.Range(.8f, 1); r.open = Mathf.Lerp(9000, 1800, far) * Random.Range(.8f, 1.2f); r.dull.cutoffFrequency = roof ? 700 : r.open; r.s.volume = 0; r.end = Time.unscaledTime + wait + c.length / pitch; r.s.PlayDelayed(wait);
        }

        void Update()
        {
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime); bool on = Time.frameCount - told < 3; here = Mathf.MoveTowards(here, on ? 1 : 0, dt / 1.2f); float now = Time.unscaledTime;
            // the two of a kind together are never louder than one alone; both breathe a little, each in its own time
            float h = heavy * .85f, a = Mathf.Sqrt(1 - h * h) * (.88f + .12f * Mathf.Clamp01(Mathf.PerlinNoise(now * .043f, 1.7f))), b = h * (.82f + .18f * Mathf.Clamp01(Mathf.PerlinNoise(now * .031f, 8.2f)));
            Bed(0, on ? rainV * a : 0, dt); Bed(1, on ? rainV * b : 0, dt); float w = on ? windV * .707f : 0; Bed(2, w * (.8f + .2f * Mathf.Clamp01(Mathf.PerlinNoise(now * .053f, 4.6f))), dt); Bed(3, w * (.8f + .2f * Mathf.Clamp01(Mathf.PerlinNoise(now * .037f, 6.1f))), dt);
            foreach (var r in rolls) { if (now > r.end) continue; r.s.volume = Mathf.Clamp01(r.v * loud * here * (roof ? .5f : 1)); r.dull.cutoffFrequency = Mathf.Lerp(r.dull.cutoffFrequency, roof ? 700 : r.open, 1 - Mathf.Exp(-5 * dt)); if (here <= 0) { r.s.Stop(); r.end = 0; } }
        }
        void Bed(int i, float v, float dt)
        {
            var s = bed[i]; if (!s.clip) { s.clip = Ready(bedAsk[i]); if (!s.clip) return; } if (v > 0 && !s.isPlaying) { s.Play(); s.timeSamples = Random.Range(0, s.clip.samples); }
            if (!s.isPlaying) return; s.volume = Mathf.MoveTowards(s.volume, v, dt); if (v <= 0 && s.volume <= 0) s.Stop();
        }
    }
}
