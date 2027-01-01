// The whole test: choose a class, walk about the city, climb the ten levels of the Spire. Put this on one empty object; it builds the rest.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public enum Mode { Pick, City, Spire, Practice, Duel }
    [Serializable] public class Ob { public float x, z, r; }
    [Serializable] public class ObFile { public Ob[] obstacles; }
    public class Spot { public Vector3 p; public float r; public bool quiet; public string say; public Action go; }

    public class Game : MonoBehaviour
    {
        public static Game I; public static bool God, OpenAll; public static Mode Now; public static Action Next;
        public int classI; public bool female; public Hero hero; public Spot here; GameObject city, arena, portal, stage, land; int landOf = -1; ParticleSystem motes; float petals; Light sun; Ob[] blocks; readonly List<Spot> spots = new List<Spot>(); Vector3 back = new Vector3(0, 0, -14); float backYaw;
        public int Best { get { return OpenAll ? 10 : Mathf.Clamp(PlayerPrefs.GetInt(Key("floor"), 1), 1, 10); } }
        string Key(string k) { return Who.P + "spire.unity." + Wield.Of(DB.Classes[classI].id, k) + "." + k; } // WEAPON

        public static string Woke = ""; // how long the parts of the start took
        // ---- Juno: the start in parts (Owen, 30 December: no standing still without a picture). What Awake did in one go is now a row of parts in the same order
        // (only the maps moved behind the settings). Awake does the first of them, Update the rest, about 20 ms of them for each picture, while Loading shows how far it is.
        // Until the last part there is no hero, nothing of the game steps and the eye sees nothing. A self-test (its file lies in Temp) and batch mode get everything at once, as before.
        IEnumerator<float> parts; bool whole, blind; int mask; readonly System.Diagnostics.Stopwatch woke = new System.Diagnostics.Stopwatch();
        /// the world is still being made; how far, 0 to 1 (the shares are guessed, not measured)
        public static bool Building { get { return I && I.parts != null; } } public static float Built = 1;
        static bool Tested() { try { return System.IO.Directory.Exists("Temp") && System.IO.Directory.GetFiles("Temp", "spire-*").Length > 0; } catch (Exception) { return false; } }
        void Awake() { I = this; Now = Mode.Pick; Built = 0; whole = Application.isBatchMode || Tested(); parts = Parts(); if (whole) while (Part()) { } else Part(); }
        bool Part()
        {
            bool more = false; woke.Start(); try { more = parts.MoveNext(); } catch (Exception e) { Debug.LogException(e); Debug.LogError("Spire: the start stopped at " + Mathf.RoundToInt(Built * 100) + " % because of the error above. What was to come after it is missing, as when Awake broke off before"); } woke.Stop(); if (more) { Built = parts.Current; return true; }
            parts = null; Built = 1; if (blind && Cam.C) Cam.C.cullingMask = mask; blind = false; return false;
        }
        // a fault in one row of parts ends that row alone, and the start goes on with what comes after it (before, a fault in the maps ended the whole start)
        static IEnumerable<float> Safe(IEnumerable<float> row) { var e = row.GetEnumerator(); while (true) { bool more; try { more = e.MoveNext(); } catch (Exception x) { Debug.LogException(x); yield break; } if (!more) yield break; yield return e.Current; } }
        void Slice() { float t = Time.realtimeSinceStartup; while (Part() && Time.realtimeSinceStartup - t < .02f) { } }
        IEnumerator<float> Parts()
        {
            useGUILayout = false; /* nothing here is laid out by Unity: one pass less for every picture */ System.Action<string> lap = n => Woke += n + " " + woke.ElapsedMilliseconds + " ms, "; Woke = "start: "; I = this; In.Robot = In.Chat = false; Cam.Watch = null; Time.captureDeltaTime = 0; Steed.Reset(); Afloat.Reset(); Towns.Reset(); Cave.Reset(); Wild.Reset(); Acts.Reset(); Duel.Reset(); Loot.Reset(); Suit.Reset(); Mark.Reset(); Weather.Reset(); Geo.Reset(); Fight.Reset(); Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; DB.Load(); Looks.Init(); lap("data"); Dev.Reset(); Fx.Init(); Sfx.Init(gameObject); lap("sounds"); Cam.Init(); if (!whole) { mask = Cam.C.cullingMask; Cam.C.cullingMask = 0; blind = true; } Cam.Yaw = 0; Cam.Pitch = .16f; Post.Init(gameObject, Cam.C); Hud.Reset(); Pops.Clear(); God = OpenAll = false; Next = null;
            QualitySettings.shadowDistance = 60; if (QualitySettings.pixelLightCount < 1) QualitySettings.pixelLightCount = 1;
            sun = Gfx.Sun = FindSun(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1; sun.shadowStrength = 1; sun.transform.rotation = Quaternion.LookRotation(new Vector3(-.55f, -.72f, .42f));
            RenderSettings.skybox = Mats.Get("SpireSky"); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.gray; RenderSettings.fog = false;
            var t = Resources.Load<TextAsset>("SpireData/hub"); blocks = t ? JsonUtility.FromJson<ObFile>(t.text).obstacles : new Ob[0]; blocks = BigHouses.Blocks(blocks);
            lap("settings"); yield return .03f; foreach (var f in Safe(Geo.MapParts())) yield return .03f + .09f * f; lap("maps"); yield return .12f; foreach (var f in Safe(BuildCity())) yield return .12f + .66f * f; lap("city"); yield return .78f; BuildArena(); lap("arena"); yield return .80f; if (!In.Robot) { Who.Adopt(); var code = Who.Waiting(); if (code != null) { string said; Moving.Take(code, out said); Menus.Say(said); } WieldSave.Ready(); } classI = Mathf.Clamp(PlayerPrefs.GetInt(Who.P + "spire.unity.class", 0), 0, DB.Classes.Length - 1); female = PlayerPrefs.GetInt(Who.P + "spire.unity.female", 0) == 1; ToPick(); lap("hero"); yield return .90f; if (Menus.On) { SpireTest.Set.Read(); if (!In.Robot) Menus.Open(Win.Main); } People.Early(); Quad.Early(); Mx.Letters(); lap("people"); lap("all"); // WEAPON
        }
        Light FindSun() { if (RenderSettings.sun) return RenderSettings.sun; var g = new GameObject("Sun"); g.transform.SetParent(transform, false); return g.AddComponent<Light>(); }

        // ---- places ----
        // before the door of the great tower
        const float TowerDoor = -703.6f;
        IEnumerable<float> BuildCity() // Juno: in parts, each says how far it is
        {
            city = Prefab("City", transform); int n = 0; if (city) n = 1; else { city = new GameObject("City"); city.transform.SetParent(transform, false); if (Geo.World("town", city.transform)) n++;
            foreach (var name in Geo.Names("city_")) if (Geo.World(name, city.transform)) n++;
            if (n == 0) Geo.Put(Geo.Lathe(new[] { new Vector2(70, -.1f), new Vector2(0, 0) }, 48, new Color(.7f, .65f, .55f)), city.transform, Vector3.zero, false);
            BuildTower(city.transform, new Vector3(0, -40, -520), 8); }
            yield return .06f;
            try { Grow.City(city.transform); } catch (Exception e) { Debug.LogException(e); } try { Bare.City(city.transform); } catch (Exception e) { Debug.LogException(e); } Lift.City(city.transform); yield return .09f; Trees.City(city.transform); Plants.City(city.transform); yield return .12f; Grass.City(city.transform); Fountain.City(city.transform); Water.City(city.transform); try { Gates.City(city.transform); } catch (Exception e) { Debug.LogException(e); } try { BigHouses.City(city.transform); } catch (Exception e) { Debug.LogException(e); } Lift.Tidy(); yield return .16f;
            portal = new GameObject("Portal"); portal.transform.SetParent(city.transform, false);
            spots.Add(new Spot { p = new Vector3(10.04f, 0, -22.79f), r = 3.4f, say = "Climb the Spire", go = () => Hud.Show(Panel.Levels) });
            spots.Add(new Spot { p = new Vector3(20.77f, 0, -7.18f), r = 3.2f, say = "Change character", go = ToPick });
            spots.Add(new Spot { p = new Vector3(-20.26f, 0, -8.18f), r = 3.4f, say = "Duels", go = () => { Menus.DuelOver = false; Menus.Open(Win.Duel); } }); spots.Add(new Spot { p = new Vector3(-10.04f, 0, -22.79f), r = 3.4f, say = "Free for all", go = Duel.Brawl });
            spots.Add(new Spot { p = new Vector3(18.6f, 0, -12.9f), r = 2.4f, say = "Practice on a dummy", go = () => Enter(0) });
            // Floor One round the city. If something is wrong with it, the city stands alone as before
            IEnumerator<float> isle = null; // Juno: part by part; a fault in any of them leaves the city alone, as before
            try { foreach (Transform c in city.transform) if (c.name == "Great tower") c.gameObject.SetActive(false); isle = Isle.Parts(city.transform); } catch (Exception e) { NoIsle(e); isle = null; }
            while (isle != null) { bool more; try { more = isle.MoveNext(); if (!more) spots.Add(new Spot { p = new Vector3(0, Isle.I.Floor(0, TowerDoor), TowerDoor), r = 4, say = "Climb the Spire", go = () => Hud.Show(Panel.Levels) }); } catch (Exception e) { NoIsle(e); break; } if (!more) break; yield return .16f + .72f * isle.Current; }
            yield return .88f;
            try { Inside.Build(city.transform); } catch (Exception e) { Debug.LogException(e); }
            yield return .93f;
            try { Inn.Build(city.transform); } catch (Exception e) { Debug.LogException(e); }
            yield return .97f;
            if (Menus.On) try { Menus.Places(spots); } catch (Exception e) { Debug.LogException(e); }
        }
        void NoIsle(Exception e) { Debug.LogException(e); if (Isle.I) { Destroy(Isle.I.gameObject); Isle.I = null; } foreach (Transform c in city.transform) if (c.name == "Great tower") c.gameObject.SetActive(true); }
        // the great tower far behind the gate: turned stone with rings and rows of lit windows
        public static void BuildTower(Transform up, Vector3 at, float s)
        {
            float[,] row = { { 14.5f, -1 }, { 13, 1 }, { 12.4f, 17 }, { 13.6f, 18 }, { 13.6f, 19.4f }, { 10.4f, 20 }, { 9.6f, 37 }, { 10.8f, 38 }, { 10.8f, 39.4f }, { 7.8f, 40 }, { 7, 60 }, { 8.2f, 61 }, { 8.2f, 62.4f }, { 5.2f, 63 }, { 4, 84 }, { 5, 85 }, { 0, 112 } };
            var P = new Vector2[17]; for (int i = 0; i < 17; i++) P[i] = new Vector2(row[i, 0] * s, row[i, 1] * s); Geo.Put(Geo.Lathe(P, 28, new Color(.8f, .75f, .66f)), up, at, false).name = "Great tower";
            float[,] w = { { 12.75f, 8, 18, 3.4f }, { 10.05f, 25, 14, 4.5f }, { 7.45f, 46, 12, 4.5f }, { 4.75f, 69, 8, 4.5f } };
            for (int k = 0; k < 4; k++) for (int i = 0; i < (int)w[k, 2]; i++) { float a = (i + .5f) / w[k, 2] * Mathf.PI * 2; var g = Geo.Put(Geo.Lathe(new[] { new Vector2(0, 0), new Vector2(.5f * s, .1f * s), new Vector2(.5f * s, w[k, 3] * .7f * s), new Vector2(0, w[k, 3] * s) }, 6, new Color(1, .82f, .54f), .7f), up, at + new Vector3(Mathf.Sin(a) * w[k, 0], w[k, 1], Mathf.Cos(a) * w[k, 0]) * s, false); g.transform.localScale = new Vector3(1, 1, .5f); g.transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0); }
        }
        void BuildArena()
        {
            arena = Prefab("Arena", transform); if (arena) { arena.SetActive(false); return; } arena = new GameObject("Spire level"); arena.transform.SetParent(transform, false); if (!Geo.World("arena", arena.transform)) Geo.Put(Geo.Lathe(new[] { new Vector2(15.5f, -1), new Vector2(15.5f, 0), new Vector2(0, 0) }, 48, new Color(.6f, .56f, .5f)), arena.transform, Vector3.zero, false); arena.SetActive(false); Geo.Forget("city_");
        }
        // the sky of each level: at the horizon, in the middle, overhead
        static readonly Color[] Skies = { new Color(1, .82f, .60f), new Color(.95f, .58f, .56f), new Color(.42f, .34f, .70f), new Color(.62f, .95f, .84f), new Color(.20f, .62f, .68f), new Color(.08f, .22f, .44f), new Color(.98f, .96f, .72f), new Color(.52f, .84f, .68f), new Color(.16f, .50f, .68f), new Color(.82f, .96f, .96f), new Color(.34f, .75f, .94f), new Color(.10f, .38f, .82f), new Color(1, .66f, .34f), new Color(.86f, .30f, .32f), new Color(.32f, .10f, .28f), new Color(.90f, .97f, 1), new Color(.52f, .77f, .99f), new Color(.24f, .40f, .88f), new Color(.86f, .96f, .62f), new Color(.48f, .70f, .56f), new Color(.30f, .22f, .52f), new Color(1, .92f, .68f), new Color(.95f, .72f, .52f), new Color(.40f, .48f, .80f), new Color(1, .54f, .82f), new Color(.55f, .30f, .84f), new Color(.15f, .09f, .40f), new Color(1, .95f, .80f), new Color(.66f, .82f, 1), new Color(.24f, .44f, .92f) };
        public void Air(int floor)
        {
            Lights(floor);
            // the stone of a level takes a little of its colour
            Mats.World.SetColor("_Tint", floor < 2 ? Color.white : Color.Lerp(Color.white, DB.Floors[floor - 1].Col, .3f));
            if (floor < 0) { Shader.SetGlobalColor("_SpireLow", new Color(.36f, .22f, .58f)); Shader.SetGlobalColor("_SpireMid", new Color(.17f, .11f, .38f)); Shader.SetGlobalColor("_SpireHigh", new Color(.055f, .04f, .17f)); Shader.SetGlobalVector("_SpireShade", new Vector4(.62f, .56f, .92f, 1)); Shader.SetGlobalVector("_SpireAir", new Vector4(.24f, .16f, .46f, .02f)); return; }
            if (floor == 0) { Shader.SetGlobalColor("_SpireLow", new Color(1, .90f, .82f)); Shader.SetGlobalColor("_SpireMid", new Color(.60f, .80f, .97f)); Shader.SetGlobalColor("_SpireHigh", new Color(.24f, .46f, .90f)); Shader.SetGlobalVector("_SpireShade", new Vector4(.60f, .61f, .88f, 1)); Shader.SetGlobalVector("_SpireAir", new Vector4(.80f, .84f, .97f, .0045f)); return; }
            // every level of the Spire has its own air, from its own colour
            var c = DB.Floors[floor - 1].Col; Color low = Skies[floor * 3 - 3], mid = Skies[floor * 3 - 2], high = Skies[floor * 3 - 1]; var sh = Color.Lerp(new Color(.58f, .6f, .82f), c, .22f);
            Shader.SetGlobalColor("_SpireLow", low); Shader.SetGlobalColor("_SpireMid", mid); Shader.SetGlobalColor("_SpireHigh", high); Shader.SetGlobalVector("_SpireShade", new Vector4(sh.r, sh.g, sh.b, 1)); Shader.SetGlobalVector("_SpireAir", (Vector4)new Color(Mathf.Lerp(low.r, mid.r, .45f), Mathf.Lerp(low.g, mid.g, .45f), Mathf.Lerp(low.b, mid.b, .45f), .010f));
        }

        // the sun, the warm rim, clouds, stars and glow of a place. -1 is the creator
        public void Sun(Vector3 to, Color c) { sun.transform.rotation = Quaternion.LookRotation(-to); sun.color = c; }
        void Lights(int f)
        {
            Color rim = f == 0 ? new Color(1, .84f, .62f) : f < 0 ? new Color(.74f, .62f, 1) : Color.Lerp(DB.Floors[f - 1].Col, new Color(1, .82f, .62f), f == 1 || f == 5 || f == 8 || f == 10 ? .55f : .25f); rim.a = f < 0 ? 1.15f : 1; Vector3 to = f == 0 ? new Vector3(.55f, .70f, -.46f) : f < 0 ? new Vector3(.45f, .62f, -.75f) : new Vector3(.60f, .52f, -.50f); sun.transform.rotation = Quaternion.LookRotation(-to); sun.color = Color.Lerp(Color.white, rim, .3f); to.Normalize();
            Shader.SetGlobalColor("_SpireRim", rim); Shader.SetGlobalVector("_SpireSun", new Vector4(to.x, to.y, to.z, f == 9 || f < 0 ? 0 : 1)); Shader.SetGlobalVector("_SpireCloud", new Vector4(0, 0, 0, f == 0 ? .8f : 0)); Shader.SetGlobalVector("_SpireSky", f == 0 ? new Vector4(1, 0, 0, 0) : f < 0 ? new Vector4(0, 1, .8f, 0) : new Vector4(f == 1 || f == 4 || f == 7 || f == 8 || f == 10 ? .75f : f == 3 || f == 6 ? .4f : 0, f == 9 ? 1 : f == 2 || f == 6 ? .5f : 0, f == 9 || f == 6 || f == 2 ? .8f : 0, 0)); Post.Mood(rim, f == 5 || f == 9 ? .85f : f < 0 ? .75f : .60f);
        }
        // where one can walk. Lengths are those of the game's own city
        static bool RingIn(Vector3 p, float cz, float r0, float r1, ref Vector3 best, ref float bd, float most = 9) { var d = new Vector3(p.x, 0, p.z - cz); float r = Mathf.Max(.001f, d.magnitude), a = Mathf.Atan2(d.x, d.z), A = Mathf.Clamp(a, -most, most), q = Mathf.Clamp(r, r0, r1); return Try(p, new Vector3(Mathf.Sin(A) * q, 0, cz + Mathf.Cos(A) * q), ref best, ref bd); }
        static bool WayIn(Vector3 p, float cz, float A, float l0, float l1, float w, ref Vector3 best, ref float bd) { float s = Mathf.Sin(A), c = Mathf.Cos(A), X = p.x, Z = p.z - cz, l = Mathf.Clamp(X * s + Z * c, l0, l1), o = Mathf.Clamp(X * c - Z * s, -w, w); return Try(p, new Vector3(s * l + c * o, 0, cz + c * l - s * o), ref best, ref bd); }
        static bool Try(Vector3 p, Vector3 q, ref Vector3 best, ref float bd) { float d = new Vector2(q.x - p.x, q.z - p.z).magnitude; if (d < bd) { bd = d; best = q; } return d < 1e-4f; }
        /// the same with the houses that grew into the lawn (Grow.cs)
        public static Vector3 Walls(Vector3 p, float g = 0) { return Grow.Fit(CityFit(p, g), Mathf.Max(.02f, .45f - g)); }
        public static Vector3 CityFit(Vector3 p, float g = 0)
        {
            Vector3 b = p; float d = 1e9f; if (RingIn(p, 0, 0, 30.3f + g, ref b, ref d) || RingIn(p, 0, 42.9f - g, 52.1f + g, ref b, ref d)) return p; for (int k = 0; k < 8; k++) if (WayIn(p, 0, k * Mathf.PI / 4, 29, k == 4 ? 62.3f : 43.5f, (k == 4 ? 6.7f : 3.3f) + g, ref b, ref d)) return p;
            if (WayIn(p, 0, 0, 51, 67, 6.5f + g, ref b, ref d) || RingIn(p, 92, 15.4f - g, 26.4f + g, ref b, ref d) || RingIn(p, 92, 47.6f - g, 55.4f + g, ref b, ref d, 2.1f) || WayIn(p, 92, 0, 25, 61.4f, 14 + g, ref b, ref d) || WayIn(p, 92, 0, 60, 71, 5.7f + g, ref b, ref d)) return p; foreach (int j in new[] { -2, -1, 1, 2 }) if (WayIn(p, 92, j * Mathf.PI / 4, 26, 48.5f, 3.6f + g, ref b, ref d)) return p; return b;
        }
        public void Keep(ref Vector3 p)
        {
            if (Now == Mode.City && Cave.Keep(ref p)) return;
            if (Now == Mode.City && Inside.Keep(ref p)) return;
            if (Now == Mode.City && !Cave.On && Inn.Keep(ref p)) return;
            if (Now == Mode.Duel) { Duel.Fit(ref p); return; }
            if (Now == Mode.Spire || Now == Mode.Practice) { float r = new Vector2(p.x, p.z).magnitude; if (r > 14.2f) { p.x *= 14.2f / r; p.z *= 14.2f / r; } p.y = 0; return; }
            if (Isle.I && Isle.I.Keep(ref p)) return; p.y = 0; for (int k = 0; k < 2; k++) { foreach (var o in blocks) { float dx = p.x - o.x, dz = p.z - o.z, w = o.r + .32f, m = dx * dx + dz * dz; if (m < w * w && m > 1e-5f) { m = Mathf.Sqrt(m); p.x = o.x + dx / m * w; p.z = o.z + dz / m * w; } } p = Walls(p); }
            p.y = Mathf.Abs(p.x) < 7 && p.z > 153.9f ? Mathf.Clamp(Mathf.Floor((p.z - 153.9f) / .4f) + 1, 0, 18) * .2f : 0;
        }

        // ---- going from place to place ----
        // 0 the city, 1 to 10 a level, -1 the stage of the creator
        void Place(int f)
        {
            if (f != DuelPlace) Duel.Leave(); Inside.Leave(); Steed.Drop(); Afloat.Out(); Acts.Stop(); Wild.Tick(0);
            city.SetActive(f == 0); QualitySettings.shadowDistance = f == 0 && Isle.I ? 110 : 60; if (f == 0 && Isle.I) Isle.I.Jumped = true; MapView.Open = false; arena.SetActive(f > 0); if (stage == null && f == -1) { stage = Prefab("Creator stage", transform) ?? Decor.Stage(transform); stage.transform.localPosition = new Vector3(0, 0, -17); } if (stage) stage.SetActive(f == -1);
            if (f != landOf) { if (land) Destroy(land); land = null; if (f > 0) land = Prefab("Level " + f, transform) ?? Decor.Level(f, transform); if (f == 3 && land) { Trees.Wood(land.transform); Plants.Wood(land.transform); } if (f == 4 && land) Water.Drown(land.transform); if (motes) Destroy(motes.gameObject); motes = Decor.Motes(transform, f); motes.transform.localPosition = f < 0 ? new Vector3(0, 1, -17) : Vector3.zero; landOf = f; } Post.Blur(false); Fx.Clear(); Pops.Clear();
        }
        // things that lie in the project as prefabs are taken from there, so that they can be changed by hand
        public static GameObject Prefab(string name, Transform up) { var p = Resources.Load<GameObject>("SpirePrefabs/" + name); if (!p) return null; var g = Instantiate(p, up, false); g.name = name; return g; }
        public void MakeHero(Vector3 at, float yaw)
        {
            WaySkills.Clear(); WayMoves.Add(); if (hero != null) hero.rig.Destroy(); var c = DB.Classes[classI]; hero = new Hero(c, female, at, yaw); Fight.P = hero; hero.level = Mathf.Clamp(PlayerPrefs.GetInt(Key("level"), 1), 1, ZoneRules.Top); hero.xp = PlayerPrefs.GetInt(Key("xp"), 0);
            var o = PlayerPrefs.GetString(Key("own"), "").Split(','); if (o.Length == 11) for (int i = 0; i < 11; i++) int.TryParse(o[i], out hero.own[i]); var s = PlayerPrefs.GetString(Key("slots"), "").Split(','); if (s.Length == 10) for (int i = 0; i < 10; i++) { int v; if (int.TryParse(s[i], out v)) hero.slots[i] = v < c.skills.Length && (v < 0 || hero.own[v] >= 0) ? v : -1; } hero.Road(PlayerPrefs.GetString(Key("ways"), "")); DevTree.Take(hero); // TREE
        }
        // for Dev mode: everything about this hero in one line, and back
        public string Pack() { return hero.level + "|" + hero.xp + "|" + hero.OwnText + "|" + string.Join(",", Array.ConvertAll(hero.First(false), v => v.ToString())); }
        public void Unpack(string s) { var q = s.Split('|'); if (q.Length != 4) return; if (hero.Treed) { int.TryParse(q[0], out hero.level); int.TryParse(q[1], out hero.xp); Save(); return; } /* TREE */ int went = hero.path; if (went > 0) hero.Walk(0); int.TryParse(q[0], out hero.level); int.TryParse(q[1], out hero.xp); var o = q[2].Split(','); var l = q[3].Split(','); for (int i = 0; i < 11 && i < o.Length; i++) int.TryParse(o[i], out hero.own[i]); for (int i = 0; i < 10 && i < l.Length; i++) int.TryParse(l[i], out hero.slots[i]); if (went > 0) hero.Walk(went); Save(); }
        // another class or body on the spot
        public void Become(int c, bool fem) { Save(); if (!Heroes.Has(DB.Classes[c].id)) Heroes.Free = true; /* dev mode only: played, never kept */ bool peace = hero.peace; float hp = hero.hp; var at = hero.pos; float yaw = hero.a; classI = c; female = fem; MakeHero(at, yaw); hero.peace = peace; hero.hp = hp; hero.rig.Armed(!peace); Save(); Hud.Note("You are a " + hero.c.name + " now", 1.6f); }
        public void Save() { if (hero == null || In.Robot || Who.Between) return; if (!Heroes.Has(DB.Classes[classI].id)) return; /* only looked at: nothing is kept */ PlayerPrefs.SetInt(Who.P + "spire.unity.class", classI); PlayerPrefs.SetInt(Who.P + "spire.unity.female", female ? 1 : 0); PlayerPrefs.SetInt(Key("made"), 1); PlayerPrefs.SetInt(Key("fem"), female ? 1 : 0); PlayerPrefs.SetInt(Key("level"), hero.level); PlayerPrefs.SetInt(Key("xp"), hero.xp); PlayerPrefs.SetString(Key("own"), hero.OwnText); PlayerPrefs.SetString(Key("slots"), string.Join(",", Array.ConvertAll(hero.First(false), v => v.ToString()))); PlayerPrefs.SetString(Key("ways"), hero.Road()); Grades.Save(hero, Key("mastery")); DevTree.Save(hero); PlayerPrefs.Save(); } // MASTERY, TREE
        // the saved heroes have changed under us: nothing of the one who stands here may be written over them
        public void Reload() { Who.Between = false; WieldSave.Ready(); if (hero != null) hero.rig.Destroy(); hero = null; Fight.P = null; Bag.Forget(); Quests.Forget(); classI = Mathf.Clamp(PlayerPrefs.GetInt(Who.P + "spire.unity.class", 0), 0, DB.Classes.Length - 1); female = PlayerPrefs.GetInt(Who.P + "spire.unity.female", 0) == 1; ToPick(); Menus.Open(Win.Main); /* MAIN: always the main menu first (Owen, 1 January) */ } // WEAPON
        public Transform City_ { get { return city ? city.transform : null; } } /* EYE */ public List<Spot> AllSpots { get { return spots; } }
        public void ToPick()
        { Hud.Note("", 0);
            Save(); Heroes.Touch(); Heroes.Free = false; Menus.Roster_(); if (!Heroes.Has(DB.Classes[classI].id)) { var l = Heroes.Last; if (l != null) { classI = l.i; female = l.fem; } } Fight.Clear(); Now = Mode.Pick; Place(-1); Air(-1); MakeHero(new Vector3(0, 0, -17), Mathf.PI); hero.peace = true; Hud.Turn = 0; Hud.Show(Panel.Pick);
        }
        /// a hero was deleted: whoever is left stands there, and nothing of the one who is gone is written again
        public void Gone() { if (hero != null) hero.rig.Destroy(); hero = null; Fight.P = null; ToPick(); }
        /// the hero of this class was made this moment
        public void Fresh_() { if (hero != null) hero.rig.Destroy(); hero = null; Choose(classI, female); }
        // nobody walks out without a hero: back to the choice of one
        bool Kept_() { if (!Heroes.Barred) return true; ToPick(); Menus.EnterWorld(); Menus.Say("Create a character first"); return false; }
        // the figure stands anew after a change in the creator
        public void Redress() { var l = Looks.Of(DB.Classes[classI].id, female); hero.rig.Outfit = Suit.Mine(DB.Classes[classI].id); hero.rig.Gown = Masks.Gown(DB.Classes[classI].id, hero.rig.Outfit); hero.rig.WearHero(DB.Classes[classI].id, female, l); Looks.Put(DB.Classes[classI].id, female, l, true); }
        public float[] Posing(Way w, float t) { return Hud.Tab == 0 ? w.Stand(t) : w.Ease(t); }
        public void Choose(int i, bool fem) { if (hero != null) Save(); classI = i; female = fem; MakeHero(new Vector3(0, 0, -17), Mathf.PI); hero.peace = true; }
        public void ToCity(bool fresh = false)
        {
            if (!Kept_()) return; Save(); Fight.Clear(); Now = Mode.City; Place(0); Air(0); bool left = fresh && WhereLeft.Take(ref back, ref backYaw); /* LEFT: who comes back stands where he left */ if (fresh && !left) { back = new Vector3(0, 0, -17); backYaw = 0; } MakeHero(back, backYaw); hero.peace = true; Cam.Yaw = backYaw; Cam.Pitch = .16f; Hud.Show(Panel.None); Loading.Begin(); if (fresh && !left) Loading.After(() => Hud.Note(Isle.I ? "Walk out through the great gate behind you to see Floor One. M opens the map" : "The gate to the Spire stands behind you, on the right", Isle.I ? 7 : 4));
        }
        // level 1 to 10, or 0 for the training dummy
        public void Enter(int floor)
        {
            if (!Kept_()) return; if (Cave.On) Cave.Out_(); Save(); if (Now == Mode.City && Isle.I && Isle.Outside(hero.pos)) { back = hero.pos; backYaw = Mathf.PI; } else if (Now != Mode.Spire || !Isle.I || !Isle.Outside(back)) { back = new Vector3(8.6f, 0, -19.6f); backYaw = Mathf.PI; } if (floor == 0) { back = new Vector3(16.6f, 0, -11.4f); backYaw = 0; } Now = floor == 0 ? Mode.Practice : Mode.Spire; Fight.Clear(); Place(Mathf.Max(1, floor)); MakeHero(new Vector3(0, 0, -9), 0); hero.peace = false; Cam.Yaw = 0; Cam.Pitch = .18f; Air(Mathf.Max(1, floor)); Hud.Show(Panel.None);
            if (floor == 0) { Fight.Floor = 1; Fight.Practice(); Hud.Note("Practice. Esc takes you back", 3); } else { Fight.Start(floor); Loading.Begin(); }
        }
        public static Vector3 lordAt; public void FloorWon() { int f = Fight.Floor; if (Menus.On && !In.Robot) { Loot.Spill(f, lordAt); Quests.Do("win"); } if (!In.Robot && !Heroes.Free && f < 10 && PlayerPrefs.GetInt(Key("floor"), 1) <= f) PlayerPrefs.SetInt(Key("floor"), f + 1); Save(); Fight.Later(Loot.Any ? 3.2f : 1.2f, () => Hud.Show(Panel.Won)); }
        public void HeroFell() { Save(); if (Wild.Fell() || Duel.Fell()) return; Fight.Later(1.4f, () => { if (Now == Mode.Practice) Next = () => Enter(0); else Hud.Show(Panel.Fell); }); }
        // the round arena: neither the city nor a level of the Spire
        public void ToDuel()
        {
            if (Cave.On) Cave.Out_(); Save(); if (Now == Mode.City) { back = hero.pos; backYaw = hero.a + Mathf.PI; if (Isle.I && Isle.Outside(back)) { back = new Vector3(-17.6f, 0, -7.1f); backYaw = 2; } } Fight.Clear(); Place(DuelPlace); Now = Mode.Duel; Air(0); MakeHero(new Vector3(0, 0, -15.5f), 0); hero.peace = false; hero.rig.Armed(true); Hud.Show(Panel.None);
        }
        public const int DuelPlace = -9;
        public void Retry() { var w = Fight.Wave; var f = Fight.Floor; Enter(f); if (w > 1) Fight.StartWave(w); }

        void Update() { if (parts != null) { Slice(); return; } /* Juno: the world is still being made */ Lean.Tick(); Step(Mathf.Min(Time.deltaTime, .05f)); }
        void Map(bool on) { MapView.Show(on, hero.pos); if (!In.Robot) { Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = on; } }
        static readonly Unity.Profiling.ProfilerMarker markInn = new Unity.Profiling.ProfilerMarker("Spire towns: the tavern");
        public void Step(float dt)
        {
            if (Next != null) { var n = Next; Next = null; n(); }
#if UNITY_EDITOR
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f4Key.wasPressedThisFrame && (!Hud.Open || Hud.Now == Panel.Test)) Builder.Toggle();
#endif
            if (MapView.Open) { MapView.Tick(); if (In.Down(Act.Pause) || In.Down(Act.Map)) Map(false); } else { if (Now == Mode.City && Isle.I && !Hud.Open && In.Down(Act.Map)) Map(true); else Hud.Tick(dt); } float real = dt; dt *= Dev.Speed;
            if (Now == Mode.City && !Hud.Open)
            {
                here = null; float nearest = 1; /* where circles overlap, the one he stands deepest in */ foreach (var s in Inside.Here(spots)) { if (SeatSeen.Taken(s)) continue; /* NET-SEAT: a seat another player sits on is not offered */ var d = hero.pos - s.p; d.y = 0; float q = d.magnitude / Mathf.Max(.01f, s.r); if (q < nearest) { nearest = q; here = s; } } if (Cave.On) here = null; if (here == null && !Inside.On && !Inside.Auto) here = Wild.Here; if (here != null && In.Down(Act.Use)) here.go();
            }
            else here = null;
            // other clothes on: the figure is dressed anew
            if (hero != null && Dyes.Changed(hero.rig, hero.c.id) && (In.Robot || Gowns.Ready(hero.c.id, Suit.Mine(hero.c.id), hero.female))) { /* what is new is read and put together beside the game: until then he keeps on what he has */ hero.rig.Outfit = Suit.Mine(hero.c.id); hero.rig.Gown = Masks.Gown(hero.c.id, hero.rig.Outfit); hero.rig.WearHero(hero.c.id, hero.female, Looks.Of(hero.c.id, hero.female)); }
            if (!Hud.Paused && dt > 0) { int n = Mathf.CeilToInt(Dev.Speed); for (int i = 0; i < n; i++) { Dev.Before(hero); Mark_.Wild.Begin(); Wild.Tick(dt / n); Mark_.Wild.End(); Mark_.Fight.Begin(); Fight.Tick(dt / n); Mark_.Fight.End(); Mark_.Rest.Begin(); Duel.Tick(dt / n); Loot.Tick(dt / n); Afloat.Tick(dt / n); Cave.Tick(dt / n); Mark_.Rest.End(); Mark_.Towns.Begin(); Towns.Tick(dt / n); markInn.Begin(); Inn.Tick(dt / n); markInn.End(); /* Juno: the tavern was counted as "towns" */ Mark_.Towns.End(); Mark.Tick(hero, dt / n); Loot.Glow(hero, dt / n); Dev.Tick(hero, dt / n); } } if (motes && landOf == 0) { var me = motes.emission; me.enabled = !Inside.On && !Cave.On && !Inn.In; motes.transform.position = hero.pos; } if (city.activeSelf) { DrawPortals(); petals = Inside.On || Cave.On ? 0 : petals + dt * 9; while (petals > 1) { petals--; var o = hero.pos + new Vector3(UnityEngine.Random.Range(-13f, 13f), UnityEngine.Random.Range(2.5f, 7f), UnityEngine.Random.Range(-13f, 13f)); Fx.Petal(o, UnityEngine.Random.value < .7f ? new Color(1, .74f, .82f) : new Color(1, .93f, .90f), new Vector3(.9f, -.55f, .5f), UnityEngine.Random.Range(5f, 9f)); } } if (Now == Mode.Pick) hero.a = Mathf.PI + Hud.Turn; PeopleStage.Tick(dt); Steed.Tick(dt); Rescue.Away(dt); Post.Tick(real, hero.peace ? 100 : hero.hp); if (Now == Mode.Spire && Fight.Floor > 1) Motes(dt); Cam.Tick(real); if (Isle.I) Isle.I.ForestAhead(); /* Juno: the eye has its place; the wood may be chosen beside the game (IsleFast.cs, Isle.Fast 3) */ Mark_.Fx.Begin(); Fx.Draw(Cam.C); Mark_.Fx.End();
        }
        void DrawPortals()
        {
            float T = Time.time; if (Gates.Ready) Gates.Draw(T, Cam.C.transform.position); else { Pane(new Vector3(10.66f, 2.97f, -24.2f), 2.8f, 2.88f, new Color(.3f, .9f, .8f), T, 1); Pane(new Vector3(-10.6f, 2.58f, -24.05f), 2.6f, 2.44f, new Color(1, .5f, .3f), T, -1); } Fx.Dot(new Vector3(0, 5.8f, 0), 1.6f, Fx.Teal, .3f);
            // no circles on the ground where one can do something: the words at the bottom say it (Owen, 30 December)
        }
        static void Pane(Vector3 c, float w, float h, Color k, float T, int s)
        {
            var side = new Vector3(.915f, 0, .403f * s); var up = Vector3.up; for (int j = 5; j > 0; j--) Fx.Dot(c, Mathf.Max(w, h) * .3f * j, Color.Lerp(k, new Color(.03f, .1f, .16f), .85f), .55f, false); for (int j = 0; j < 5; j++) for (int i = 0; i < 26; i++) { float a = i * .2f + T * .8f * s + j * Mathf.PI * .4f, r = 1 - i / 26f; var p = c + side * Mathf.Cos(a) * r * w * .92f + up * Mathf.Sin(a) * r * h * .92f; var q = c + side * Mathf.Cos(a + .24f) * (r - .04f) * w * .92f + up * Mathf.Sin(a + .24f) * (r - .04f) * h * .92f; Fx.Strip(p, q, .075f * r + .03f, .075f * r + .03f, k, .24f * (1.1f - r * .6f), .24f * (1.1f - r * .6f)); } Fx.Dot(c, 1.1f, Color.Lerp(k, Color.white, .3f), .5f);
        }
        static void Motes(float dt) { float T = Time.time; for (int i = 0; i < 18; i++) { float s = i * 17.3f; Fx.Dot(new Vector3((s * 5.1f + T * .6f) % 26 - 13, .3f + (i * .71f + T * .35f) % 4, (s * 9.7f + T * .4f) % 26 - 13), .09f, Fight.FloorCol, .6f + .3f * Mathf.Sin(T * 2.3f + i)); } }
        public static bool NoHud; void OnGUI() { if (parts != null || Cam.Watch != null || NoHud) return; Mark_.Hud.Begin(); if (MapView.Open) MapView.Draw(hero.pos, hero.a); else Hud.Draw(); Mark_.Hud.End(); }
        void OnDestroy() { if (hero != null) hero.rig.Destroy(); Fight.Clear(); Flow.Drop(); }
        void OnApplicationQuit() { if (Now != Mode.Pick) Save(); }
    }

    public static class Cam
    {
        public static Camera C; public static float Yaw, Pitch = .16f, Dist = 5.6f, Sens = 1; public static Vector3 Eye, Look = Vector3.forward; public static System.Action<Camera> Watch; static Vector3 at; static float near = 1, zoom, fov = 60, kick, kickA, kickL = .2f, kickYaw;
        // a blow knocks the camera the way it goes, once, and it comes straight back
        public static void Kick(float yaw, bool big) { if (Game.I.hero.c.far > 0 && !big) return; kick = 1; kickA = big ? .13f : .035f; kickL = big ? .26f : .14f; kickYaw = yaw; }
        /// the wheel: from close behind the shoulder to far off, in finer steps close by (Owen, 30 December: closer than the 3 metres of before)
        public static void Closer() { Dist = Mathf.Clamp(Dist - In.Wheel * (Dist < 3.05f ? .25f : .5f), 1.2f, 9); }
        /// how far the eye stands behind him in a room
        public static float Indoors { get { return Mathf.Min(3.4f, 1.05f + (Dist - 1.2f) * .5341f); } }
        public static void Init() { C = Camera.main; if (!C) { var g = new GameObject("Main Camera") { tag = "MainCamera" }; C = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); } C.nearClipPlane = .1f; C.farClipPlane = 2500; C.fieldOfView = 58; C.clearFlags = CameraClearFlags.Skybox; near = 1; }
        public static void Tick(float dt)
        {
            FirstEye.Begin(C); var P = Game.I.hero; if (P == null) return; if (Inside.Eye(C, dt)) return; if (Cave.Eye(C, dt)) return; if (Menus.Stand(C)) { Eye = C.transform.position; Look = C.transform.forward; return; }
            if (Game.Now == Mode.Pick)
            {
                if (PeopleStage.View(C, dt)) { Eye = C.transform.position; Look = C.transform.forward; return; }
                // the creator: the whole figure, or close to the face for eyes, hair and colours
                float h = P.rig.root.localScale.y, near = Hud.Tab >= 2 ? 1 : 0; zoom = Mathf.Lerp(zoom, near, 1 - Mathf.Exp(-6 * dt)); var t = P.pos + new Vector3(0, Mathf.Lerp(.93f, 1.665f, zoom) * h, 0); float d = Mathf.Lerp(4.3f, 1.42f, zoom); C.fieldOfView = 38; C.transform.position = t + new Vector3(0, .10f * (1 - zoom), -d); C.transform.LookAt(t); Eye = C.transform.position; Look = C.transform.forward; return;
            }
            kick = Mathf.Max(0, kick - dt / kickL); float kq = kick <= 0 ? 0 : (1 - kick) < .12f ? (1 - kick) / .12f : Mathf.Pow(kick / .88f, 2.4f); fov = Mathf.Lerp(fov, Combat.For(P) ? 60 : 60 + (P.Dashing ? 9 : P.speed > 7 ? 6 : 0) - kq * kickA * 26, 1 - Mathf.Exp(-9 * dt)); C.fieldOfView = fov * SpireTest.Set.Fov / 100;
            if (!Hud.Open) { var m = In.Look * Sens * (In.Aim && !P.peace ? .034f : .052f); m.y *= .7f; Yaw += m.x; Pitch = Mathf.Clamp(Pitch - (SpireTest.Set.Invert ? -m.y : m.y), FirstEye.Lo(-.5f), FirstEye.Hi(1.25f)); Closer(); }
            if (Fight.Lock != null && !Hud.Open) { var d = Fight.Lock.pos - P.pos; Yaw += Mathf.DeltaAngle(Yaw * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-5 * dt)); }
            at = Vector3.Lerp(at, P.pos + Vector3.up * (1.5f + Steed.Lift + Afloat.Lift + P.height * (Dev.Fly > 0 ? 1 : .55f)), (at - P.pos).magnitude > 8 ? 1 : 1 - Mathf.Exp(-14 * dt)); bool aim = In.Aim && !P.peace; float want = aim ? 3.3f : Dist + Steed.Lift * 2 + Afloat.Lift * 3.4f + (Steed.Riding ? Steed.Speed * .10f : 0); var rot = Quaternion.Euler(Pitch * Mathf.Rad2Deg, Yaw * Mathf.Rad2Deg, 0); var side = rot * Vector3.right * (aim ? .75f : .35f); var back = rot * Vector3.back * want; float k = 1;
            if (Game.Now == Mode.City && Isle.I && Isle.Outside(at)) k = Isle.I.Free(at, back);
            else if (Game.Now == Mode.Duel) k = Duel.See(at, back);
            else if (Game.Now == Mode.City) { if (!Inn.In) for (int i = 1; i <= 12; i++) { var q = at + back * (i / 12f); q.y = 0; if (Isle.I && q.z < -57 && q.z > -100 && Mathf.Abs(q.x) < 5.4f) continue; if ((Game.Walls(q, .5f) - q).magnitude > .02f) { k = (i - 1) / 12f; break; } } k = Mathf.Min(k, Inn.Free(at, back)); }
            // the ten pillars round an arena never stand between the camera and the hero
            else if (Game.Now == Mode.Spire) for (int i = 1; i <= 16 && k == 1; i++) { var q = at + side * Mathf.Min(1, i / 4f) + back * (i / 16f); float r = Mathf.Sqrt(q.x * q.x + q.z * q.z); if (r < 15.8f || r > 20.6f) continue; float g = Mathf.DeltaAngle(Mathf.Round((Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg - 18) / 36) * 36 + 18, Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg); if (Mathf.Abs(g) * Mathf.Deg2Rad * r < 1.55f) k = (i - 1) / 16f; }
            near = k < near ? Mathf.Lerp(near, k, 1 - Mathf.Exp(-22 * dt)) : Mathf.Lerp(near, k, 1 - Mathf.Exp(-4 * dt)); var e = at + side + back * Mathf.Max(.18f, near); e.y = Mathf.Max(e.y, (Isle.I && Isle.Outside(e) ? Isle.I.Floor(e.x, e.z) : P.pos.y) + .25f); if (Isle.I && Afloat.Over(e.x, e.z)) e.y = Mathf.Max(e.y, Afloat.Level(e.x, e.z) + .35f); if (Game.Now == Mode.City) e = EyeWall.Clear(Game.I.City_, at, at + side, e, P.pos.y, dt); /* EYE: it does not go into things */ float s = Fight.trauma * Fight.trauma * .22f * SpireTest.Set.Shake / 100; var shake = new Vector3(Mathf.PerlinNoise(Time.unscaledTime * 25, 0) - .5f, Mathf.PerlinNoise(0, Time.unscaledTime * 25) - .5f, 0) * s;
            var knock = new Vector3(Mathf.Sin(kickYaw), -.4f, Mathf.Cos(kickYaw)) * (kq * kickA * SpireTest.Set.Shake / 100); C.transform.position = e + rot * shake + knock; C.transform.rotation = rot; Eye = e; Look = rot * Vector3.forward; FirstEye.Eye(C, dt); if (Watch != null) Watch(C);
        }
    }
}
