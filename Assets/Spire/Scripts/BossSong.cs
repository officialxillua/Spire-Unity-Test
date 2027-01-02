// A song with a guitar solo for every lord of the Spire, as slow or as quick as he fights (Owen, 30 December). Resources/SpireSound/lords/1 to 10, made by ready/jj/songs/songs.py; each runs round without a seam.
// It begins when the lord comes on the stage, grows a little louder when he is enraged, and dies away when he falls, when the hero falls or leaves.
using UnityEngine;

namespace SpireTest
{
    public class BossSong : MonoBehaviour
    {
        /// how loud, against everything else, and how much louder once the lord is enraged
        public static float Loud = .30f, Rage = 1.2f;
        /// how far the song has come in, 0 to 1: the music of the level gives way to it (Soundscape.cs)
        public static float In_ { get; private set; }
        AudioSource s; ResourceRequest ask; int at; float v, hot = 1; bool failed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { In_ = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (Application.isBatchMode) return; var g = new GameObject("Songs of the lords"); DontDestroyOnLoad(g); g.AddComponent<BossSong>(); }

        // the level whose lord stands there and fights; 0: none
        static int Want(out bool rage)
        {
            rage = false; if (In.Robot || Game.I == null || Game.Now != Mode.Spire || QuietLevel.On || !Fight.Active || Fight.Won || Fight.P == null || Fight.P.down) return 0;
            foreach (var f in Fight.Foes) if (f.boss && !f.clone && (!f.passive || Cine.On) && f.Alive) { rage = f.rage; return Fight.Floor >= 1 && Fight.Floor <= 10 ? Fight.Floor : 0; } return 0;
        }
        void Awake() { s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = true; s.spatialBlend = 0; s.volume = 0; s.priority = 20; }
        void Drop() { s.Stop(); var c = s.clip; s.clip = null; if (c) Resources.UnloadAsset(c); at = 0; v = 0; hot = 1; In_ = 0; failed = false; }
        void Update()
        {
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime); bool rage; int want = Want(out rage);
            if (at == 0) { if (want == 0) return; at = want; ask = Resources.LoadAsync<AudioClip>("SpireSound/lords/" + at); }
            if (ask != null) { if (!ask.isDone) return; s.clip = ask.asset as AudioClip; ask = null; if (!s.clip) { failed = true; Debug.LogWarning("Spire: the song of level " + at + " is missing (Resources/SpireSound/lords/" + at + ")"); } }
            if (failed) { if (want != at) Drop(); return; } if (s.clip.loadState == AudioDataLoadState.Loading) return; if (s.clip.loadState != AudioDataLoadState.Loaded) { s.clip.LoadAudioData(); return; }
            bool on = want == at; if (on && !s.isPlaying) { s.time = 0; s.Play(); } v = Mathf.MoveTowards(v, on ? 1 : 0, dt / (on ? 1.2f : 2.6f)); hot = Mathf.MoveTowards(hot, on && rage ? Rage : 1, dt * .15f); In_ = v; s.volume = v * v * hot * Loud * Sfx.Volume; if (!on && v <= 0) Drop();
        }
    }
}
