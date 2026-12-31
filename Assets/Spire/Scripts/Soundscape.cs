// Music and room sound of the tower levels. So far only level 1, The Gate: a calm piece, a fight layer of the same length, key and beat that fades in over it,
// the sound of the room (wind, two fires, the three chains that hum), and small sounds now and then. Files: Resources/SpireSound/level1.
// Below it, "the places": a background for the city, the villages, the wild and the caves of Floor One, and the sound of the room on levels 2 to 10 (no music there yet). One at a time, the next fades in over the last. Files: Resources/SpireSound/land and small.
// On in the editor, off for players: ForPlayers. In the editor: menu Spire > Sound. It starts by itself and changes nothing in Sfx.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Soundscape : MonoBehaviour
    {
        /// the switch: true lets players hear it too
        public const bool ForPlayers = false;
        /// how loud, against the blows and steps (these follow the Master slider as well)
        public static float Music = .62f, Room = .45f, Small = .5f, Back = .45f;
        /// the city, by day and by night, against all other places: hardly to be noticed (Owen, 29 December)
        public static float InCity = .16f, InCitySmall = .35f;
        static float Hush(string n) { return n != null && n.StartsWith("city", System.StringComparison.Ordinal) ? InCity : 1; }
        /// only in the editor: off to hear the game as players do
        public static bool Try = true;
        static bool On { get { return (ForPlayers || Application.isEditor && Try) && !In.Robot; } }

        static readonly string[] Smalls = { "gate_groan", "chain", "grit", "gust", "far_blow" };
        static Soundscape I;
        AudioSource calm, fight, room, small; ResourceRequest[] asked; AudioClip[] bits; int at; bool failed, begun; float calmV, fightV, roomV, hold, next = 8; int was = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { I = null; Try = true; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin()
        {
            if (I || Application.isBatchMode || !ForPlayers && !Application.isEditor) return; var g = new GameObject("Soundscape"); DontDestroyOnLoad(g); I = g.AddComponent<Soundscape>();
        }

        // the level whose sounds belong here now; 0: none
        static int Here { get { return On && Game.I != null && Game.Now == Mode.Spire && Fight.Floor == 1 ? 1 : 0; } }
        // somebody is after the hero. A visit in peace is always calm
        static bool Fighting
        {
            get { if (QuietLevel.On || !Fight.Active || Fight.Won || Fight.P == null || Fight.P.down) return false; foreach (var f in Fight.Foes) if (f.Alive && !f.passive) return true; return false; }
        }

        AudioSource Source(string n, bool loop) { var g = new GameObject(n); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0; s.volume = 0; s.priority = 32; return s; }

        void Load(int level)
        {
            if (!calm) { calm = Source("Calm", true); fight = Source("Fight", true); room = Source("Room", true); small = Source("Small sounds", false); }
            at = level; begun = false; failed = false; calmV = fightV = roomV = hold = 0; next = Random.Range(6f, 12f); string d = "SpireSound/level" + level + "/"; asked = new ResourceRequest[3 + Smalls.Length];
            for (int i = 0; i < asked.Length; i++) asked[i] = Resources.LoadAsync<AudioClip>(d + (i == 0 ? "calm" : i == 1 ? "fight" : i == 2 ? "room" : "small_" + Smalls[i - 3]));
        }
        /// the music of a level is still on its way
        public static bool Waits { get { return waits; } } static bool waits;
        // true once all is there
        bool Ready()
        {
            if (asked != null)
            {
                foreach (var q in asked) if (!q.isDone) return false; calm.clip = asked[0].asset as AudioClip; fight.clip = asked[1].asset as AudioClip; room.clip = asked[2].asset as AudioClip; bits = new AudioClip[Smalls.Length]; for (int i = 0; i < bits.Length; i++) bits[i] = asked[i + 3].asset as AudioClip; asked = null;
                if (!calm.clip || !fight.clip || !room.clip) { failed = true; Debug.LogWarning("Spire: the music of level " + at + " is missing (Resources/SpireSound/level" + at + ")"); }
            }
            return !failed && calm.clip.loadState == AudioDataLoadState.Loaded && fight.clip.loadState == AudioDataLoadState.Loaded && room.clip.loadState == AudioDataLoadState.Loaded;
        }
        // both pieces begin on the same sample. They are equally long, so they stay together for as long as they turn
        void Together() { calm.Stop(); fight.Stop(); calm.timeSamples = fight.timeSamples = 0; double t = AudioSettings.dspTime + .15; calm.PlayScheduled(t); fight.PlayScheduled(t); if (!room.isPlaying) room.Play(); begun = true; }
        void Drop()
        {
            foreach (var s in new[] { calm, fight, room, small }) { s.Stop(); var c = s.clip; s.clip = null; if (c && s != small) Resources.UnloadAsset(c); } if (bits != null) foreach (var b in bits) if (b) Resources.UnloadAsset(b); bits = null; asked = null; at = 0; begun = false;
        }

        void Update()
        {
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime); Places(dt); int here = Here;
            if (at == 0) { if (here == 0) return; Load(here); } if (asked != null && here == 0) { foreach (var q in asked) if (!q.isDone) return; }
            waits = here > 0 && asked != null; if (!Ready()) { if (here == 0) Drop(); return; }
            if (!begun || !calm.isPlaying || !fight.isPlaying) { if (here == 0) { Drop(); return; } Together(); }
            bool war = here > 0 && Fighting; if (war) hold = 4; else hold -= dt; if (Fight.Won || QuietLevel.On) hold = Mathf.Min(hold, .5f); bool loud = here > 0 && hold > 0; // it stays through the short breath between two waves
            float strong = Fight.Wave >= 4 ? 1 : Fight.Wave == 1 ? .8f : .9f;
            calmV = Mathf.MoveTowards(calmV, here == 0 ? 0 : loud ? .8f : 1, dt / 2.5f); fightV = Mathf.MoveTowards(fightV, loud ? strong : 0, dt / (loud ? 2 : 5)); roomV = Mathf.MoveTowards(roomV, here == 0 ? 0 : 1, dt / 2);
            float m = Music * Sfx.Volume * (1 - BossSong.In_); calm.volume = calmV * m; fight.volume = fightV * m; room.volume = roomV * Room * Sfx.Volume;
            if (here == 0) { if (calmV <= 0 && fightV <= 0 && roomV <= 0) Drop(); return; }
            next -= dt; if (next < 0)
            {
                next = Random.Range(9f, 24f); int k = Random.Range(0, bits.Length); if (k == was) k = (k + 1) % bits.Length; was = k; if (!bits[k] || small.isPlaying) return;
                small.clip = bits[k]; small.pitch = Random.Range(.92f, 1.06f); small.panStereo = Random.Range(-.6f, .6f); small.volume = Small * Sfx.Volume * Random.Range(.6f, 1) * (loud ? .6f : 1); small.Play();
            }
        }

        // ---- the places ----
        // where one is: the middle and half the width and depth in metres (as the map lights them up, MapMore.cs), its sound by day and by night, and what is heard there now and then. The smallest one that holds the hero counts
        class Area { public string day, night; public float x, z, w, d; public string[] some, dark; }
        static Area A(string day, string night, float x, float z, float w, float d, string some, string dark = "owl wolf_far breeze") { return new Area { day = day, night = night, x = x, z = z, w = w, d = d, some = some.Split(' '), dark = dark.Split(' ') }; }
        static readonly Area City = A("city", "city_night", 0, 0, 0, 0, "dog hammer breeze", "dog owl breeze"), Open = A("meadow", "night", 0, 0, 0, 0, "bird bird2 breeze crow");
        static readonly Area[] Areas =
        {
            A("village", "night", -3.5f, -1188.3f, 52, 52, "donkey dog bird", "dog owl"),                 // The Three Ways
            A("village", "night", -301, 46.3f, 78, 78, "mill donkey crow", "mill dog owl"),               // Barleymoor
            A("village", "night", 329, 109.9f, 78, 78, "sheep dog breeze", "dog owl wolf_far"),           // Highcroft
            A("village", "night", -525, -342.6f, 78, 78, "chop creak bird", "creak owl"),                 // Mossgate
            A("village", "night", 518, -413.3f, 78, 78, "bird bird2 dog", "dog owl"),                     // Amberstead
            A("village", "night", -315, -1294.1f, 78, 78, "hammer crow breeze", "dog breeze"),            // Slatewick
            A("lake", "lake", 241.5f, -1332.8f, 78, 78, "gull splash dog", "splash dog"),                 // Pikeholt
            A("meadow", "night", 0, -181, 85, 85, "bird bird2 breeze"),                                   // The meadow
            A("forest", "night", -560, -511, 105, 105, "creak woodpecker bird", "creak owl wolf_far"),    // The Oldwood
            A("forest", "night", -553, -688.6f, 60, 60, "creak woodpecker", "creak owl"),                 // before the Heart Oak
            A("hills", "night", 600, -301, 105, 105, "crow breeze woodpecker"),                           // Emberleaf Hills
            A("hills", "night", -430, -1406, 105, 105, "bird breeze crow"),                               // The Golden Birches
            A("marsh", "marsh", 420, -1511, 105, 105, "frog splash", "frog owl"),                         // Willow Banks
            A("meadow", "night", -60, -1281, 105, 105, "bird bird2 breeze"),                              // The Long Lea
            A("tower", "tower", 0, -864, 150, 150, "crow breeze", "breeze wolf_far"),                     // The great tower
            A("lake", "lake", 417, -1258, 238, 100, "gull splash", "splash frog"),                        // The Broadmere
            A("forest", "night", 8, -545, 205, 155, "bird bird2 woodpecker creak", "owl creak wolf_far")  // Fernshade
        };
        static Area Under(string key)
        {
            switch (key)
            {
                case "well": case "fall": return Well; case "ice": return Ice; case "crack": return Crack; case "caps": return Caps; case "oak": return Oak; case "bell": return Bell; case "watch": return Watch; case "tower": return Maze; default: return Den;
            }
        }
        static Area In_(string n, string some) { return A(n, n, 0, 0, 0, 0, some, some); }
        static readonly Area Well = In_("cave_wet", "drop pebble"), Den = In_("cave_dry", "pebble snuffle"), Ice = In_("cave_ice", "crack drop"), Crack = In_("cave_ice", "stone_hum crack"), Caps = In_("cave_caps", "puff drop"), Oak = In_("cave_oak", "creak root_move"), Bell = In_("cave_bell", "deep_bell drop bubbles"), Watch = In_("cave_watch", "chain pebble whistle"), Maze = In_("maze", "goblins chain far_gate");
        // levels 2 to 10. Level 1 has its own above
        static readonly Area[] Levels = { In_("level2", "bones whistle pebble"), In_("level3", "root_move creak"), In_("level4", "bubbles water_moan surge"), In_("level5", "steam cinders anvil rumble"), In_("level6", "ice_crack cold_sigh shiver"), In_("level7", "skitter silk hiss egg"), In_("level8", "ratchet clunk spring steam"), In_("level9", "whisper echo_step lost_voice"), In_("level10", "star_fall high_gust shimmer") };

        class Bed { public string n; public AudioSource s; public ResourceRequest q; public float v; }
        readonly List<Bed> beds = new List<Bed>(); Area place, seen; string now; bool dark; float look, stay, calmDown = 1, nextBit = 8; AudioSource bit; ResourceRequest bitQ; string lastBit = "";
        static bool Holds(Area a, Vector3 p, float more) { float x = (p.x - a.x) / (a.w * more), z = (p.z - a.z) / (a.d * more); return x * x + z * z < 1; }
        // the place whose sound belongs here now; null: none
        Area Where()
        {
            if (!On || Game.I == null) return null; if (Game.Now == Mode.Spire) return Fight.Floor > 1 && Fight.Floor < 11 ? Levels[Fight.Floor - 2] : null; if (Game.Now != Mode.City || Game.I.hero == null) return null;
            if (Cave.On) return Under(Cave.Key); if (Inn.In) return null; /* the band plays there */ if (Inside.On) return place ?? City; var p = Game.I.hero.pos; if (!Isle.I || !Isle.Outside(p)) return City;
            Area best = null; float size = 1e9f; foreach (var a in Areas) { float q = a.w * a.d; if (q < size && Holds(a, p, a == place ? 1.08f : 1)) { size = q; best = a; } } return best ?? Open;
        }
        void Places(float dt)
        {
            look -= dt; if (look < 0)
            {
                look = .25f; if (!Inside.On) dark = Weather.On && Weather.Night > (dark ? .4f : .6f); var w = Where(); if (w != seen) { seen = w; stay = 0; } else stay += .25f;
                // not at every step over a border: one has to have been there a moment. Leaving altogether counts at once
                if (w != place && (stay >= .75f || w == null || place == null)) { place = w; nextBit = Random.Range(5f, 12f); }
                now = place == null ? null : dark ? place.night : place.day; if (now != null && !beds.Exists(b => b.n == now)) { var s = Source("Place " + now, true); s.priority = 40; beds.Add(new Bed { n = now, s = s, q = Resources.LoadAsync<AudioClip>("SpireSound/land/" + now) }); }
            }
            calmDown = Mathf.MoveTowards(calmDown, Inside.On ? .3f : 1, dt / 1.5f);
            for (int i = beds.Count - 1; i >= 0; i--)
            {
                var b = beds[i]; bool mine = b.n == now;
                if (b.q != null)
                {
                    if (!b.q.isDone) continue; b.s.clip = b.q.asset as AudioClip; b.q = null; if (!b.s.clip) Debug.LogWarning("Spire: the sound of a place is missing (Resources/SpireSound/land/" + b.n + ")");
                }
                if (b.s.clip && b.s.clip.loadState == AudioDataLoadState.Loaded)
                {
                    // it does not begin at the same spot every time
                    if (mine && !b.s.isPlaying) { b.s.timeSamples = Random.Range(0, b.s.clip.samples); b.s.Play(); }
                    b.v = Mathf.MoveTowards(b.v, mine ? 1 : 0, dt / 3); b.s.volume = Mathf.Sin(b.v * Mathf.PI * .5f) * Back * Hush(b.n) * calmDown * Sfx.Volume;
                }
                if (mine || b.v > 0) continue; var c = b.s.clip; b.s.Stop(); b.s.clip = null; Destroy(b.s.gameObject); if (c) Resources.UnloadAsset(c); beds.RemoveAt(i);
            }
            Bits(dt);
        }
        // now and then a small sound of the place, from one side or the other
        void Bits(float dt)
        {
            if (!bit) bit = Source("Small sounds of a place", false);
            if (bitQ != null)
            {
                if (!bitQ.isDone) return; var c = bitQ.asset as AudioClip; if (c && c.loadState == AudioDataLoadState.Loading) return; bitQ = null; if (!c) return; if (place == null || Inside.On) { Resources.UnloadAsset(c); return; }
                bit.clip = c; bit.pitch = Random.Range(.93f, 1.05f); bit.panStereo = Random.Range(-.7f, .7f); bit.volume = Small * Sfx.Volume * Random.Range(.5f, .9f) * (Game.Now == Mode.Spire && Fighting ? .6f : 1) * (place == City ? InCitySmall : 1); bit.Play(); return;
            }
            if (bit.clip && !bit.isPlaying) { var c = bit.clip; bit.clip = null; Resources.UnloadAsset(c); } if (place == null) { if (bit.clip) bit.volume = Mathf.MoveTowards(bit.volume, 0, dt); return; }
            nextBit -= dt; if (nextBit > 0 || bit.clip || Inside.On) return; nextBit = Random.Range(12f, 34f); var some = dark ? place.dark : place.some; int k = Random.Range(0, some.Length); if (some[k] == lastBit) k = (k + 1) % some.Length; lastBit = some[k]; bitQ = Resources.LoadAsync<AudioClip>("SpireSound/small/" + lastBit);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Spire/Sound/Music and places, on or off")] static void Turn() { Try = !Try; Debug.Log("Spire: music and sound of the places " + (Try ? "on" : "off")); }
#endif
    }
}
