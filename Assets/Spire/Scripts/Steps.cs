// The hero's own steps: soft leather on whatever lies under him, on the same beat the legs are drawn with. They take the place of those in Sfx.Feet, which asks Steps.On first and then keeps still.
// Files: Resources/SpireSound/steps, ten for each ground (even numbers the left foot, odd ones the right), land0..3, cloth0..3. For players too: ForPlayers. The menu Spire > Sound turns all of it on and off together. By Gordo.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Steps : MonoBehaviour
    {
        // ---- all numbers: less or more ----
        /// the switch: true lets players hear it too
        public const bool ForPlayers = true;
        /// how loud, against the old steps of a run (1 is as loud as those were): at a run, at a walk, sneaking, landing, cloth
        public static float Run = .085f, Walk = .0375f, Sneak = .01f, Land = .08f, Cloth = .02f; // Owen, 29 December: one should not notice them; 1 January: half as loud again
        /// metres a second: below the first it counts as sneaking, the second is a walk, from the third on a run
        public static float SneakAt = 1.3f, WalkAt = 2.6f, RunAt = 6;
        /// chance: how much every step differs in height and in loudness (.05 is 5 parts in a hundred up or down); the right foot against the left
        public static float Height = .05f, Loud = .14f, Right = .93f;
        /// cloth is heard at one sharp turn or jump in so many, and never sooner than so many seconds after the last time
        public static float ClothOnce = 4, ClothGap = 7;
        /// some grounds carry further than others
        static float Ground(string g) { switch (g) { case "leaves": return .85f; case "gravel": return .85f; case "water": return .9f; case "wood": return 1.1f; case "earth": return .95f; default: return 1; } }

        /// only in the editor: off to hear the old steps
        public static bool Try = true;
        /// true: these are heard, and the old ones in Sfx.Feet keep still
        public static bool On { get { return (ForPlayers || Application.isEditor && Try) && !In.Robot && I && I.ready; } }
        static Steps I; bool ready; readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>(); readonly AudioSource[] src = new AudioSource[4]; readonly int[] last = { -1, -1 }; int next, beat; bool wasUp; float turn, lastA, clothAt = -99, old = 1; const float Mine = .1f; // the files are all this loud
        static readonly string[] Grounds = { "stone", "wood", "grass", "leaves", "earth", "gravel", "sand", "water", "snow" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { I = null; Try = true; asked = -9; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin()
        {
            if (I || Application.isBatchMode || !ForPlayers && !Application.isEditor) return; var g = new GameObject("Steps"); DontDestroyOnLoad(g); I = g.AddComponent<Steps>(); I.Load();
        }
        void Load()
        {
            for (int i = 0; i < src.Length; i++) { var s = src[i] = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.priority = 90; }
            foreach (var g in Grounds) Take(g, 10); Take("land", 4); Take("cloth", 4); ready = clips["stone"] != null; if (!ready) { Debug.LogWarning("Spire: the steps are missing (Resources/SpireSound/steps)"); return; }
            old = 1.6f;
        }
        // once the game's own sounds are in: how loud its old steps are
        int tries; void Level() { if (tries > 30) return; float v = Old("ft_stone", -1); tries++; if (v > 0) { old = Mathf.Clamp(v / Mine, .4f, 1.9f); tries = 99; } }
        void Take(string g, int n) { var c = new AudioClip[n]; for (int i = 0; i < n; i++) if (!(c[i] = Resources.Load<AudioClip>("SpireSound/steps/" + g + i))) { c = null; break; } clips[g] = c; }

        /// how loud a sound of the game itself is (the loudest twentieth of a second, middle of its versions), read from its own file, so that new ones can be set against it. If that cannot be read: what is given
        public static float Old(string name, float otherwise)
        {
            var all = Resources.Load<AudioClip>("SpireSound/sounds"); var t = Resources.Load<TextAsset>("SpireSound/places"); if (!all || !t || all.loadType != AudioClipLoadType.DecompressOnLoad || all.loadState != AudioDataLoadState.Loaded) return otherwise; float f = all.frequency / 44100f, sum = 0; int n = 0, ch = all.channels;
            foreach (var line in t.text.Split('\n'))
            {
                var a = line.Trim().Split(' '); int at, len; if (a.Length < 3 || a[0] != name || !int.TryParse(a[1], out at) || !int.TryParse(a[2], out len)) continue; at = (int)(at * f); len = Mathf.Min((int)(len * f), all.samples - at); if (len < 64) continue; var d = new float[len * ch]; if (!all.GetData(d, at)) continue;
                int w = Mathf.Min(d.Length, (int)(all.frequency * .05f) * ch); float e = 0, best = 0; for (int i = 0; i < d.Length; i++) { e += d[i] * d[i]; if (i >= w) e -= d[i - w] * d[i - w]; if (e > best) best = e; } sum += Mathf.Sqrt(best / w); n++;
            }
            return n > 0 && sum > 0 ? sum / n : otherwise;
        }

        // ---- what lies under the foot ----
        static float asked = -9; static Vector3 askedAt; static string under = "stone";
        public static string Under(Hero P) { if (Time.unscaledTime - asked < .2f && (P.pos - askedAt).sqrMagnitude < .5f) return under; asked = Time.unscaledTime; askedAt = P.pos; return under = Find(P.pos); }
        static string Find(Vector3 p)
        {
            if (Game.Now == Mode.Spire) return Fight.Floor == 3 ? "leaves" : Fight.Floor == 4 ? "water" : Fight.Floor == 6 ? "snow" : "stone"; if (Game.Now != Mode.City) return "stone";
            if (Cave.On) switch (Cave.Key) { case "well": case "fall": case "crack": return "gravel"; case "sett": case "ice": case "caps": case "oak": return "earth"; default: return "stone"; }
            if (Inside.On || Inn.In) return "wood"; var L = Isle.I; if (!L || !Isle.Outside(p)) return Weather.White > .5f ? "snow" : "stone";
            // the causeway before the gate and the steps of the great tower
            if (p.z > -101 && p.z < 0 && Mathf.Abs(p.x) < 8 || p.z < -692 && p.z > -712.5f && Mathf.Abs(p.x) < 19.7f || GreatTower.Court(p.x, p.z)) return "stone"; if (Afloat.OnPlanks(p.x, p.z)) return "wood"; var B = L.plan.bridges; for (int i = 0; i + 4 < B.Length; i += 5) { float X = p.x - B[i], Z = p.z - B[i + 1]; if (Mathf.Abs(X) + Mathf.Abs(Z) > 24) continue; float s = Mathf.Sin(B[i + 2]), c = Mathf.Cos(B[i + 2]); if (Mathf.Abs(X * c - Z * s) < 1.9f && Mathf.Abs(X * s + Z * c) < B[i + 3]) return "wood"; }
            bool byLake = p.x > 172 && p.x < 656 && p.z < -1149 && p.z > -1368; if (byLake && Afloat.Over(p.x, p.z) && Isle.Ground(p.x, p.z) < Afloat.Level(p.x, p.z) - .04f) return "water"; if (Weather.White > .5f) return "snow";
            // the sheets the land is painted with: col.a how much grows there, aux.r metres to a road (16 parts each), aux.g to the coast, reg.g autumn, reg.b crags, reg.a deep wood
            int nx = L.NX, i0 = Mathf.RoundToInt((p.x - L.From.x) / L.Step_), j0 = Mathf.RoundToInt((p.z - L.From.y) / L.Step_); if (i0 < 1 || j0 < 1 || i0 > nx - 2 || j0 > L.NZ - 2) return "grass"; int k = j0 * nx + i0; var q = L.Now(k);
            if ((q.a.g - 128) / 4f < 3 || byLake && p.y < -1.1f) return "sand"; float steep = Mathf.Max(Mathf.Abs(L.Now(k + 1).h - L.Now(k - 1).h), Mathf.Abs(L.Now(k + nx).h - L.Now(k - nx).h)) / 400f / (2 * L.Step_); bool road = q.a.r < 42, grows = q.c.a > 40 && !road; if (steep > .75f) return "gravel";
            if (!grows) foreach (var v in L.plan.places) if (v.big > 0 && Paved(v.name) && new Vector2(p.x - v.x, p.z - v.z).sqrMagnitude < 46 * 46) return "stone";
            if (q.b.b > 90 && !grows) return "gravel"; if (road) return "earth"; if (q.b.a > 90 || q.b.g > 128 || q.b.r > 128) return "leaves"; return grows ? "grass" : "earth";
        }
        static bool Paved(string n) { switch (n) { case "Pikeholt": case "Barleymoor": case "Highcroft": case "Mossgate": case "Amberstead": case "Slatewick": case "The Three Ways": return true; } return false; }

        // ---- the beat ----
        void LateUpdate()
        {
            var P = Fight.P; if (!On || P == null || P.rig == null || Game.Now == Mode.Pick) return; bool up = P.height > .08f, still = Steed.Riding || Afloat.On; int q = Mathf.FloorToInt(P.rig.phase / Mathf.PI + .15f); float sp = P.speed;
            if (q != beat) { beat = q; if (sp > .6f && !up && !P.Dashing && !P.down && !still) { float v = sp < WalkAt ? Mathf.Lerp(Sneak, Walk, Mathf.InverseLerp(SneakAt, WalkAt, sp)) : Mathf.Lerp(Walk, Run, Mathf.InverseLerp(WalkAt, RunAt, sp)); Foot(Under(P), q & 1, v); } }
            float dy = Mathf.Abs(Mathf.DeltaAngle(P.a * 57.3f, lastA * 57.3f)) / 57.3f; lastA = P.a; turn = turn * Mathf.Pow(.8f, Time.deltaTime * 60) + dy; bool sharp = turn > 1.1f && sp > 1; if (sharp) turn = 0;
            if (!still && (sharp || up && !wasUp) && Time.unscaledTime - clothAt > ClothGap && Random.value * ClothOnce < 1) { clothAt = Time.unscaledTime; Say(Any("cloth"), Cloth, 1); }
            if (!up && wasUp && !still) { Say(Any("land"), Land, 1); Foot(Under(P), q & 1, Land * .6f); } wasUp = up;
        }
        void Foot(string g, int side, float v)
        {
            Level(); AudioClip[] c; if (!clips.TryGetValue(g, out c) || c == null) { g = "stone"; c = clips[g]; } side &= 1; int k = Random.Range(0, 5); if (k == last[side]) k = (k + 1 + Random.Range(0, 4)) % 5; last[side] = k; // never the same one twice in a row
            Say(c[k * 2 + side], v * Ground(g) * (side == 1 ? Right : 1), 1, side == 1 ? .05f : -.05f);
        }
        AudioClip Any(string g) { var c = clips[g]; return c != null ? c[Random.Range(0, c.Length)] : null; }
        void Say(AudioClip c, float v, float pitch, float pan = 0) { if (!c || Sfx.Volume <= 0) return; var s = src[next = (next + 1) % src.Length]; s.Stop(); s.clip = c; s.pitch = pitch * (1 + Random.Range(-Height, Height)); s.panStereo = pan; s.volume = Mathf.Clamp01(v * old * (1 + Random.Range(-Loud, Loud)) * Sfx.Volume); s.Play(); }

    }
}
