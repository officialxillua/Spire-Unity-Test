// The sounds of Spire: every noise of the browser game, worked out from its own recipes and kept in one file (Resources/SpireSound).
// A blow has layers: the swing, the weapon that meets something, what it meets, and a tail for the last blow.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Sfx
    {
        class Src { public AudioSource s; public string n; public float end; }
        static readonly List<Src> dry = new List<Src>(), hall = new List<Src>(); static readonly Dictionary<string, List<int[]>> places = new Dictionary<string, List<int[]>>(); static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> last = new Dictionary<string, float>(); static readonly Dictionary<string, int> lastK = new Dictionary<string, int>(); static AudioClip all; static AudioReverbFilter room;
        public static float Volume = .8f;

        public static void Init(GameObject host)
        {
            dry.Clear(); hall.Clear(); places.Clear(); clips.Clear(); last.Clear(); lastK.Clear(); stepAt = 0;
            all = Resources.Load<AudioClip>("SpireSound/sounds"); var t = Resources.Load<TextAsset>("SpireSound/places"); if (all == null || t == null) { Debug.LogWarning("Spire: the sounds are missing (Resources/SpireSound)"); return; }
            foreach (var line in t.text.Split('\n')) { var a = line.Trim().Split(' '); if (a.Length < 3) continue; List<int[]> L; if (!places.TryGetValue(a[0], out L)) places[a[0]] = L = new List<int[]>(); L.Add(new[] { int.Parse(a[1]), int.Parse(a[2]) }); }
            foreach (var L in new[] { dry, hall })
            {
                var g = new GameObject(L == dry ? "Sound" : "Sound with a room"); g.transform.SetParent(host.transform, false); for (int i = 0; i < 16; i++) { var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; L.Add(new Src { s = s }); }
                if (L == hall) { room = g.AddComponent<AudioReverbFilter>(); room.reverbPreset = AudioReverbPreset.User; room.dryLevel = 0; room.room = -1500; room.roomHF = -900; room.decayTime = 1.5f; room.decayHFRatio = .5f; room.reflectionsLevel = -1800; room.reverbLevel = -200; room.reverbDelay = .02f; room.diffusion = 100; room.density = 100; }
            }
        }
        static bool Has(string n) { return places.ContainsKey(n); }
        static AudioClip Clip(string n, int k)
        {
            AudioClip c; string key = n + k; if (clips.TryGetValue(key, out c) && c) return c; var p = places[n][k]; float f = all.frequency / 44100f; int at = (int)(p[0] * f), len = (int)(p[1] * f); if (at + len > all.samples) len = all.samples - at; if (len < 8) return null;
            var d = new float[len * all.channels]; if (!all.GetData(d, at)) return null; c = AudioClip.Create(key, len, all.channels, all.frequency, false); c.SetData(d, 0); clips[key] = c; return c;
        }
        // n name, v loud, r pitch; at where in the world (none: at the hero); w with a room; gap the least time between two of a kind
        static bool Say(string n, float v = 1, float r = 1, Vector3? at = null, bool w = false, float gap = .03f, float j = .035f, float reach = 42, float wait = 0)
        {
            if (all == null || !Has(n)) return false; float now = Time.unscaledTime, t; if (last.TryGetValue(n, out t) && now - t < gap) return true; last[n] = now; float pan = 0;
            if (at != null && Fight.P != null) { var d = at.Value - Fight.P.pos; d.y = 0; float D = d.magnitude; if (D > reach) return true; v *= 1 / (1 + Mathf.Pow(D / 7, 1.6f)) * Mathf.Min(1, (reach - D) / 8); float a = Mathf.Atan2(d.x, d.z) - Cam.Yaw; pan = Mathf.Clamp(Mathf.Sin(a) * Mathf.Min(1, D / 5), -.85f, .85f); }
            var L = places[n]; int k = Random.Range(0, L.Count), was; if (L.Count > 1 && lastK.TryGetValue(n, out was) && was == k) k = (k + 1) % L.Count; lastK[n] = k; var c = Clip(n, k); if (c == null) return false;
            var S = w ? hall : dry; Src o = S[0]; foreach (var q in S) { if (q.end < now) { o = q; break; } if (q.end < o.end) o = q; }
            r *= 1 + Random.Range(-j, j); o.s.Stop(); o.s.clip = c; o.s.pitch = r * Mathf.Lerp(1, Mathf.Clamp(Time.timeScale, .5f, 1.5f), .5f); o.s.panStereo = pan; o.s.volume = Mathf.Clamp01(v * Volume); if (wait > 0) o.s.PlayDelayed(wait); else o.s.Play(); o.n = n; o.end = now + wait + c.length / r; return true;
        }

        // ---- who sounds like what ----
        static string Voice { get { var P = Fight.P; if (P == null) return "blade"; switch (P.c.id) { case "ironfist": return "iron"; case "wizard": return "staff"; case "warlock": return "book"; case "archer": return "bow"; case "cleric": return "mace"; default: return P.c.id; } } }
        static string Word { get { var v = Voice; return v == "mace" ? "lamp" : v == "druid" ? "bear" : v; } }
        static string Metal { get { switch (Fight.P != null ? Fight.P.c.id : "") { case "shield": return "ck_shield"; case "wizard": case "warlock": case "healer": case "cleric": return "ck_rune"; default: return "ck_iron"; } } }
        static readonly string[] Stuff = { "steel", "steel", "bone", "wood", "slime", "stone", "glass", "steel", "steel", "cloth", "steel" };
        public static void Hit(bool big, Vector3 at, string type, bool end)
        {
            string s = big ? "_h" : "_l", m = "mt_" + (type == "skirm" || type == "caster" ? "cloth" : Stuff[Mathf.Clamp(Fight.Floor, 0, 10)]) + s; float v = end ? 1.12f : 1; var P = Fight.P; if (P != null) v *= Mathf.Max(.5f, 1 - Mathf.Max(0, (at - P.pos).magnitude - 3) * .035f);
            if (!Say("ct_" + Voice + s, v)) Say("ct_blade" + s, v); Say(m, v); if (end) Say("fin_" + Voice, v, 1, null, true, .12f);
        }
        static float hexT = -9; static bool Skill { get { var P = Fight.P; return P != null && P.InSkill; } }
        public static void Play(string n, float v = 1, float pitch = 1, Vector3? at = null)
        {
            string c = Fight.P != null ? Fight.P.c.id : "";
            switch (n)
            {
                case "whoosh": if (at != null) { Say("sw_blade_h", 2.4f * v, pitch, at); break; } Say("sw_" + Voice + (Skill ? "_h" : "_l"), 1.25f, 1, null, false, .05f); break;
                case "hit": Hit(false, Fight.P != null ? Fight.P.pos : Vector3.zero, "", false); break;
                case "big": Say("bm", v, 1.1f, at, true, .06f); break;
                case "boom": Say("bm", Mathf.Clamp(v * 1.1f, .4f, 1), pitch, at, true, .06f, .05f, 60); if (at == null && Skill) Say("wd_" + Word, .95f, 1, null, true, .10f); break;
                case "parry": Say("parry", v, 1, null, true, .05f, .012f); break; case "block": Say("block", v, 1, null, false, .05f, .012f); break; case "pblock": Say("pblock", v, 1, null, true, .05f, .012f); break;
                case "metal": Say(Metal, v, pitch, at, true, .05f); break;
                case "hurt": Say("hurt_l", v); break; case "hurtbig": Say("hurt_h", v); break;
                case "dodge": Say("dodge", v); Say("rustle", .8f * v, 1, null, false, .2f, .12f); break;
                case "cast": if (c == "warlock" || c == "necro") { bool q = Time.unscaledTime - hexT < .3f; hexT = Time.unscaledTime; Say(q ? "hex_s" : "hex", v * 1.2f, pitch, at, true); } else if (c == "healer") Say("seed", v * 1.3f, pitch, at); else if (c == "cleric" || c == "shield") Say("holy", v, pitch, at, true, .08f); else if (c == "druid") Say("bloom_s", v, pitch, at, true, .1f); else Say(c == "wizard" ? "ck_rune" : "wake", v, pitch, at, true, .1f); break;
                case "ice": Say(v > .7f ? "ice_b" : "ice_s", v, pitch, at, true, .05f); break; case "fire": case "fall": case "toll": case "charge": case "full": case "lift": case "holy": case "mend": case "page": case "bow_draw": Say(n, v, pitch, at, true, .06f); break;
                case "zap": Say("zap", v, pitch, at, true, .05f); break; case "heal": Say("mend", v, pitch, at, true, .1f, .003f); break; case "gulp": Say("gulp", v); break; case "cork": Say("cork_o", v); break;
                case "warn": Say("warn_p", 1.6f * v, 1, at, false, .03f, .008f, 50); break; case "warnun": Say("warn_u", 1.6f * v, 1, at, false, .03f, .008f, 50); break;
                case "roar": Say("roar", v * (at != null ? 1.6f : 1), pitch, at, true, .1f, .06f, 70); break; case "level": Say("level", v, 1, null, true, .3f, 0); break; case "arrow": Say(at != null ? "sh_bow" : c == "archer" ? "sh_bow" : "sw_" + Voice + "_l", v, pitch, at); break;
                case "pick": Say("pick", v); break; case "draw": Say(c == "warlock" ? "page" : c == "blade" || c == "shield" || c == "dance" || c == "necro" ? "unsheathe" : "strap", v); break;
                case "tick": Say("ui_tick", v, 1, null, false, .05f); break; default: Say(n, v, pitch, at); break;
            }
        }

        // ---- feet and cloth: the same beat the legs are drawn with ----
        static int stepAt; static float turn, lastA; static bool wasUp;
        public static void Feet(Hero P)
        {
            if (all == null) return; bool up = P.height > .08f, city = Game.Now != Mode.Spire; int q = Mathf.FloorToInt(P.rig.phase / Mathf.PI + .15f); string g = !city ? (Fight.Floor == 4 ? "ft_water" : Fight.Floor == 6 ? "ft_snow" : Fight.Floor == 3 ? "ft_grass" : "ft_stone") : "ft_stone";
            if (q != stepAt) { stepAt = q; if (P.speed > .6f && !up && !P.Dashing && !P.down) { float k = Mathf.Min(1, P.speed / 7); Say(g, (g == "ft_water" ? 1.35f : 1) * (.55f + .75f * k) * .8f, 1 - .06f * k, null, false, .09f, .07f); } }
            float dy = Mathf.Abs(Mathf.DeltaAngle(P.a * 57.3f, lastA * 57.3f)) / 57.3f; lastA = P.a; turn = turn * .8f + dy; if (turn > 1.1f && P.speed > 1) { turn = 0; Say("rustle", .9f, 1, null, false, .2f, .12f); }
            if (up && !wasUp) Say("rustle", 1, 1, null, false, .2f, .12f); if (!up && wasUp) { Say("land", .9f, 1); Say(g, 1.1f, .95f); } wasUp = up;
        }
    }
}
