// Fog of war over the map of Floor One: what nobody of this hero's feet has seen lies under mist. Walking lifts it, and so do old maps that lie about on the floor, one for each region. By Jerry Jr, for Owen.
// Kept for each hero on this computer: spire.unity.<class>.fog (one bit for a square of 25 metres) and .maps (which old maps were found).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class MapView
    {
        const int Net_ = 96, Mist = 512; const float Square = 25, FogX = -1200, FogZ = -1850; static byte[] seen; static readonly float[] soft = new float[Net_ * Net_]; static string seenOf; static bool unsaved, mistOld = true; static int maps; static byte[] ground; static float[] curl; static Texture2D mist;
        /// the editor may look under it (menu Spire, Map)
        public static bool NoFog
        {
            get { if (!askedFog) { askedFog = true;
#if UNITY_EDITOR
                noFog = PlayerPrefs.GetInt("spire.dev.fogoff", 1) != 0;
#endif
                } return noFog; }
            set { askedFog = true; noFog = value; PlayerPrefs.SetInt("spire.dev.fogoff", value ? 1 : 0); }
        }
        static bool noFog, askedFog; static bool Foggy { get { return !NoFog && !In.Robot; } }
        static string FogKey { get { return Game.I == null || Game.I.hero == null ? "" : Who.P + "spire.unity." + Wield.One(Game.I.hero.c.id) + "."; } } // WEAPON
        static bool Seen_()
        {
            string k = FogKey; if (k == "") return false; if (seen != null && seenOf == k) return true; Keep_(); seenOf = k; seen = null; maps = Heroes.Free ? 0 : PlayerPrefs.GetInt(k + "maps", 0); var t = Heroes.Free ? "" : PlayerPrefs.GetString(k + "fog", ""); try { if (t != "") seen = Convert.FromBase64String(t); } catch (FormatException) { }
            if (seen == null || seen.Length != Net_ * Net_ / 8) seen = new byte[Net_ * Net_ / 8]; unsaved = false; mistOld = true; Lift_(0, 10, 150); Lift_(0, 160, 150); /* the palace reaches far up on the picture */ Lift_(0, -180, 110); Soften(); return true;
        }
        /// the highest floor this hero has set foot on. Whoever plays sees none above it, neither its island nor its name, also when it is long in the game
        public static int Reached { get { string k = FogKey; return k == "" ? 1 : Mathf.Max(1, PlayerPrefs.GetInt(k + "reach", 1)); } }
        /// to be called when a hero arrives on a floor, 1 is Floor One
        public static void Reach(int floor) { string k = FogKey; if (k == "" || In.Robot || Heroes.Free || floor <= Reached) return; PlayerPrefs.SetInt(k + "reach", floor); PlayerPrefs.Save(); }
        /// writes it down, if there is something new
        public static void Keep_() { if (!unsaved || seen == null || string.IsNullOrEmpty(seenOf) || Heroes.Free || In.Robot) return; unsaved = false; PlayerPrefs.SetString(seenOf + "fog", Convert.ToBase64String(seen)); PlayerPrefs.SetInt(seenOf + "maps", maps); PlayerPrefs.Save(); }
        /// the hero of this class is gone
        public static void ForgetFog() { seen = null; seenOf = null; unsaved = false; mistOld = true; }
        static bool Lift_(float x, float z, float r)
        {
            bool any = false; int i0 = Mathf.Max(0, (int)((x - r - FogX) / Square)), i1 = Mathf.Min(Net_ - 1, (int)((x + r - FogX) / Square)), j0 = Mathf.Max(0, (int)((z - r - FogZ) / Square)), j1 = Mathf.Min(Net_ - 1, (int)((z + r - FogZ) / Square));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float a = FogX + (i + .5f) * Square - x, b = FogZ + (j + .5f) * Square - z; int n = j * Net_ + i; if (a * a + b * b > r * r || (seen[n >> 3] & 1 << (n & 7)) != 0) continue; seen[n >> 3] |= (byte)(1 << (n & 7)); any = true; } if (any) unsaved = mistOld = true; return any;
        }
        /// lifts the mist round a place
        public static void Reveal(float x, float z, float r) { if (Seen_() && Lift_(x, z, r)) Soften(); }
        static bool Bit(int i, int j) { if (i < 0 || j < 0 || i >= Net_ || j >= Net_) return false; int n = j * Net_ + i; return (seen[n >> 3] & 1 << (n & 7)) != 0; }
        static void Soften() { for (int j = 0; j < Net_; j++) for (int i = 0; i < Net_; i++) { float s = Bit(i, j) ? 4 : 0; for (int d = -1; d < 2; d += 2) s += (Bit(i + d, j) ? 2 : 0) + (Bit(i, j + d) ? 2 : 0) + (Bit(i + d, j + d) ? 1 : 0) + (Bit(i + d, j - d) ? 1 : 0); soft[j * Net_ + i] = s / 16; } }
        static float Clear_(float x, float z) { float a = (x - FogX) / Square - .5f, b = (z - FogZ) / Square - .5f; int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b); if (i < 0 || j < 0 || i >= Net_ - 1 || j >= Net_ - 1) return 0; a -= i; b -= j; int n = j * Net_ + i; return (soft[n] * (1 - a) + soft[n + 1] * a) * (1 - b) + (soft[n + Net_] * (1 - a) + soft[n + Net_ + 1] * a) * b; }
        /// whether this place lies free of the mist
        public static bool Known(Vector2 p) { return !Foggy || Seen_() && Clear_(p.x, p.y) > .5f; }
        public static bool HasMap(int i) { return Seen_() && (maps & 1 << i) != 0; } public static void TakeMap(int i) { if (!Seen_()) return; maps |= 1 << i; unsaved = true; }
        static float explored = -1; static int Found { get { int n = 0; for (int i = 0; i < MapFinds.Count; i++) if (HasMap(i)) n++; return n; } }
        static string FogLine { get { return Foggy && explored >= 0 ? "Explored " + Mathf.RoundToInt(explored * 100) + "%, old maps " + Found + " of " + MapFinds.Count : "The first floor of the Spire"; } }
        static Texture2D MistNow()
        {
            if (!Seen_()) return null; if (mist && !mistOld) return mist; if (ground == null) { var g = Picture("fogland", true); if (!g || g.width != Mist) return null; var c = g.GetPixels32(); ground = new byte[c.Length]; for (int i = 0; i < c.Length; i++) ground[i] = c[i].r; UnityEngine.Object.Destroy(g); }
            if (curl == null) { curl = new float[Mist * Mist]; for (int j = 0; j < Mist; j++) for (int i = 0; i < Mist; i++) curl[j * Mist + i] = Mathf.PerlinNoise(i * .017f + 3, j * .026f + 7) * .56f + Mathf.PerlinNoise(i * .045f + 31, j * .066f + 17) * .29f + Mathf.PerlinNoise(i * .12f + 11, j * .16f + 53) * .15f; }
            mistOld = false; var q = new Color32[Mist * Mist]; int land = 0, free = 0; for (int j = 0; j < Mist; j++)
            {
                float z = (AtZ - (1 - (j + .5f) / Mist) * H - 14) / PerZ; for (int i = 0; i < Mist; i++)
                {
                    int n = j * Mist + i; if (ground[n] == 0) { q[n] = new Color32(225, 232, 245, 0); continue; } float x = ((i + .5f) / Mist * W - AtX) / PerX, k = curl[n], s = Clear_(x, z); land++; if (s > .5f) free++; s = Mathf.Clamp01((s + (k - .5f) * .55f - .22f) / .5f); s = s * s * (3 - 2 * s); float light = Mathf.Clamp01((k - .24f) * 1.9f), under = Mathf.Clamp01(1 - (k - curl[n >= Mist * 5 ? n - Mist * 5 : n]) * 5); light = Mathf.Clamp01(light * .75f + (1 - under) * .4f + .12f);
                    q[n] = new Color32((byte)(168 + 84 * light), (byte)(184 + 70 * light), (byte)(214 + 41 * light), (byte)(ground[n] * (1 - s) * .99f));
                }
            }
            explored = land == 0 ? 0 : free / (float)land; if (!mist) mist = new Texture2D(Mist, Mist, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; mist.SetPixels32(q); mist.Apply(false); return mist;
        }
        static void MistDraw(Rect r) { if (!Foggy) return; var t = MistNow(); if (t) GUI.DrawTexture(r, t); }
        // the floors that are planned have nobody who could have been there: with the fog on, all of the island lies under it (editor only, off at first)
        static bool fogPlans, askedPlans; static Texture2D planMist; static int planOf = -1;
        static bool FogPlans { get { if (!askedPlans) { askedPlans = true; fogPlans = PlayerPrefs.GetInt("spire.dev.fogplans2", 0) != 0; } return fogPlans; } set { askedPlans = true; fogPlans = value; PlayerPrefs.SetInt("spire.dev.fogplans2", value ? 1 : 0); } }
        static void PlanMist(Rect r)
        {
            if (planOf != sheetAt || !planMist) { if (planMist) UnityEngine.Object.Destroy(planMist); planOf = sheetAt; planMist = Plan("fog" + (sheetAt + 1) + ".png", false, true); if (!planMist) return; int w = planMist.width, h = planMist.height; var c = planMist.GetPixels32(); for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { float k = Mathf.PerlinNoise(i * .034f + 3 + sheetAt, j * .052f + 7) * .60f + Mathf.PerlinNoise(i * .09f + 31, j * .13f + 17) * .40f, l = Mathf.Clamp01((k - .22f) * 1.7f); int n = j * w + i; c[n] = new Color32((byte)(168 + 84 * l), (byte)(184 + 70 * l), (byte)(214 + 41 * l), (byte)(c[n].r * .985f)); } var t = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; t.SetPixels32(c); t.Apply(false, true); UnityEngine.Object.Destroy(planMist); planMist = t; }
            GUI.DrawTexture(r, planMist);
        }
        // the same mist over the small island in the row of the floors; that one is cut out of the picture
        const float IsleX0 = 105.5f, IsleX1 = 1545, IsleY0 = 190.5f, IsleY1 = 1545; static void MistOnIsle(Rect r) { if (!Foggy) return; var t = MistNow(); if (t) GUI.DrawTextureWithTexCoords(r, t, new Rect(IsleX0 / W, 1 - IsleY1 / H, (IsleX1 - IsleX0) / W, (IsleY1 - IsleY0) / H)); }
    }

    /// looks where the hero walks, and lays the old maps out on the floor
    public class MapFinds : MonoBehaviour
    {
        // the place it lies near | the region it shows | how far from the middle of the place | how far the mist lifts
        static readonly string[] Lie = { "The Three Ways|the crossroads|34|250", "Barleymoor|Barleymoor and its fields|48|270", "Highcroft|Highcroft and the pastures|48|280", "Mossgate|Mossgate and the near Oldwood|46|270", "Fernshade|Fernshade|40|240", "Amberstead|Amberstead|48|270", "Slatewick|Slatewick and the crags|48|270", "Pikeholt|Pikeholt and the lake shore|50|280", "The great tower|the land below the great tower|64|280", "The Golden Birches|the Golden Birches|30|280", "Willow Banks|Willow Banks|30|300", "The Heart Oak|the deep Oldwood|28|280", "The Drowned Bell|the far shore of the Broadmere|28|270", "Emberleaf Hills|the Emberleaf Hills|30|270" };
        public static int Count { get { return Lie.Length; } }
        class Old { public Vector3 p; public float r, yaw; public string what; public GameObject g; public Spot spot; public Vector2 mid; } static readonly List<Old> all = new List<Old>(); static Isle of; static MapFinds I; static float look, write; static Mesh roll;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); of = null; I = null; roll = null; MapView.ForgetFog(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode || In.Robot) return; var g = new GameObject("Map finds"); DontDestroyOnLoad(g); I = g.AddComponent<MapFinds>(); }
        void OnDisable() { MapView.Keep_(); } void OnApplicationQuit() { MapView.Keep_(); } void OnApplicationPause(bool on) { if (on) MapView.Keep_(); }

        static bool Free(Vector3 p) { if (!Isle.Outside(p) || Isle.Ground(p.x, p.z) < .15f) return false; var q = p; if (!Isle.I.Keep(ref q)) return false; if (new Vector2(q.x - p.x, q.z - p.z).magnitude > .01f) return false; float y = Isle.Ground(p.x, p.z); return Mathf.Abs(Isle.Ground(p.x + 1, p.z) - y) < .3f && Mathf.Abs(Isle.Ground(p.x, p.z + 1) - y) < .3f; }
        static void Lay()
        {
            foreach (var o in all) if (o.g) Destroy(o.g); all.Clear(); of = Isle.I; for (int i = 0; i < Lie.Length; i++)
            {
                var q = Lie[i].Split('|'); float x = 0, z = 0; bool there = false; foreach (var p in Isle.I.plan.places) if (p.name == q[0]) { x = p.x; z = p.z; there = true; } int n = i; var o = new Old { what = q[1], r = float.Parse(q[3]), mid = new Vector2(x, z), yaw = i * 77 % 360 }; all.Add(o); if (!there) continue;
                float far = float.Parse(q[2]); bool ok = false; for (int t = 0; t < 90 && !ok; t++) { float a = (i * 2.4f + t * 2.39996f), r = far + t / 6 * 2.5f; o.p = new Vector3(x + Mathf.Cos(a) * r, 0, z + Mathf.Sin(a) * r); ok = Free(o.p); } if (!ok) { o.mid = Vector2.positiveInfinity; continue; }
                o.p.y = Wild.Y(o.p.x, o.p.z); o.spot = new Spot { p = o.p, r = 2.6f, say = "Pick up the old map", go = () => Take(n) };
            }
        }
        static void Take(int i)
        {
            if (MapView.HasMap(i)) return; var o = all[i]; var H = Game.I.hero; H.a = Mathf.Atan2(o.p.x - H.pos.x, o.p.z - H.pos.z); H.Bow = .55f; MapView.TakeMap(i); MapView.Reveal(o.mid.x, o.mid.y, o.r); MapView.Reveal(o.p.x, o.p.z, 90); MapView.Keep_(); if (o.g) Destroy(o.g); Sfx.Play("page", .8f); Sfx.Play("level", .25f, 1.2f); Fx.Ring(o.p + Vector3.up * .1f, .2f, 2.2f, Fx.Gold, .1f, .8f); Menus.Say("Old map found: " + o.what);
        }
        static Mesh Roll()
        {
            if (roll) return roll; var c = new Wild.Clay(); var M = Matrix4x4.TRS(new Vector3(0, .075f, 0), Quaternion.Euler(0, 0, 90), Vector3.one); c.Turn(new[] { .001f, -.34f, .040f, -.335f, .068f, -.34f, .074f, -.30f, .070f, 0, .074f, .30f, .068f, .34f, .040f, .335f, .001f, .34f }, 14, M, "#d9b982", "#f3dfb2", .03f, 5);
            c.Turn(new[] { .001f, -.30f, .030f, -.30f, .032f, 0, .030f, .30f, .001f, .30f }, 10, Matrix4x4.TRS(new Vector3(0, .045f, .085f), Quaternion.Euler(0, 0, 90), Vector3.one), "#cfae76", "#ead3a2", .03f, 8); c.Turn(new[] { .070f, -.045f, .083f, -.04f, .083f, .04f, .070f, .045f }, 14, M, "#a23a34", "#c9544a"); c.Ball(new Vector3(0, .155f, 0), new Vector3(.032f, .018f, .032f), "#a23a34", "#d8685c"); return roll = c.Made("Old map");
        }
        void LateUpdate()
        {
            var G = Game.I; var H = G ? G.hero : null; if (H == null || Game.Now != Mode.City || !Isle.I || In.Robot) return; if (of != Isle.I) Lay();
            if ((look -= Time.unscaledDeltaTime) < 0) { look = .4f; var at = Cave.Out; MapView.Reveal(at.x, at.z, 95); if ((write -= .4f) < 0) { write = 12; MapView.Keep_(); } }
            bool can = !Cave.On && !Inside.On && Isle.Outside(H.pos); for (int i = 0; i < all.Count; i++)
            {
                var o = all[i]; if (o.spot == null) continue; float dx = o.p.x - H.pos.x, dz = o.p.z - H.pos.z, D = dx * dx + dz * dz; bool on = can && D < 80 * 80 && !MapView.HasMap(i); if (!on) { if (o.g) { Destroy(o.g); o.g = null; } continue; }
                if (!o.g) { o.g = new GameObject("Old map " + o.what); o.g.transform.position = o.p; o.g.transform.rotation = Quaternion.Euler(0, o.yaw, 0); o.g.transform.localScale = Vector3.one * 1.25f; o.g.AddComponent<MeshFilter>().sharedMesh = Roll(); o.g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Actor; }
                if (D < 45 * 45) { float t = Time.time + i * 3; Fx.Dot(o.p + Vector3.up * .25f, .55f + .07f * Mathf.Sin(t * 1.8f), new Color(1, .84f, .48f), .26f); float gl = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .95f, Mathf.Sin(t * 1.3f))); if (gl > .01f) Fx.Star(o.p + new Vector3(Mathf.Sin(t * .7f) * .25f, .38f, Mathf.Cos(t * .5f) * .25f), .08f + .09f * gl, t * .5f, Fx.Gold, .9f * gl); }
                if (D < 2.4f * 2.4f && Wild.Here == null && !Steed.Riding && !H.down && !Hud.Open) Wild.Here = o.spot;
            }
        }
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Spire/Map/Fog on or off", priority = 70)] static void Fog() { MapView.NoFog = !MapView.NoFog; Debug.Log("Fog of war: " + (MapView.NoFog ? "off, only here in the editor" : "on")); }
        [UnityEditor.MenuItem("Spire/Map/Take me to the nearest old map", priority = 71)] public static void Go() { if (!Application.isPlaying || of == null) { Debug.Log("Start the game and stand in the world first"); return; } var H = Game.I.hero; Old b = null; float d = 1e18f; for (int i = 0; i < all.Count; i++) { if (all[i].spot == null || MapView.HasMap(i)) continue; float e = (all[i].p - H.pos).sqrMagnitude; if (e < d) { d = e; b = all[i]; } } if (b == null) { Debug.Log("All old maps are found"); return; } H.pos = b.p + new Vector3(3, 0, 0); Game.I.Keep(ref H.pos); if (Isle.I) Isle.I.Jumped = true; }
        [UnityEditor.MenuItem("Spire/Map/Cover this hero's map again", priority = 72)] public static void Cover() { if (!Application.isPlaying || Game.I == null || Game.I.hero == null) return; string k = Who.P + "spire.unity." + Wield.One(Game.I.hero.c.id) + "."; PlayerPrefs.DeleteKey(k + "fog"); PlayerPrefs.DeleteKey(k + "maps"); MapView.ForgetFog(); Debug.Log("The mist is back"); } // WEAPON
#endif
    }
}
