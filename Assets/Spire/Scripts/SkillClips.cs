// The little films of the skills: whoever points at a skill in the talent tree sees it done. The films (Resources/SpireClips) are made by the menu Spire > Pictures of the rooms with the word "films" (RoomPhotos.cs).
using UnityEngine;
using UnityEngine.Video;

namespace SpireTest
{
    public class SkillClips : MonoBehaviour
    {
        static SkillClips I; VideoPlayer player; RenderTexture film; string now = "", want = ""; ResourceRequest load; float since, seen; int last; Vector2 at; float reach; bool above, none, ready; string title = "";
        public static string Key(string cls, string move) { return cls + "_" + move; }
        static SkillClips Me { get { if (I) return I; var g = new GameObject("Films of the skills"); DontDestroyOnLoad(g); I = g.AddComponent<SkillClips>(); I.player = g.AddComponent<VideoPlayer>(); var p = I.player; p.playOnAwake = false; p.isLooping = true; p.audioOutputMode = VideoAudioOutputMode.None; p.renderMode = VideoRenderMode.RenderTexture; p.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; p.skipOnDrop = true; p.waitForFirstFrame = true; p.sendFrameReadyEvents = true; p.frameReady += (q, f) => I.ready = true; return I; } }
        /// the hand rests on this skill: c the middle of its diamond, r how far it reaches, below: whether there is more room under it
        public static void Over(string cls, string move, string name, Vector2 c, float r, bool below) { var m = Me; string k = Key(cls, move); if (m.want != k) { m.want = k; m.since = 0; m.seen = 0; } m.last = Time.frameCount; m.at = c; m.reach = r; m.above = !below; m.title = name; }
        void Update()
        {
            if (Time.frameCount > last + 3) { if (want != "" || player.clip) { want = now = ""; load = null; player.Stop(); player.clip = null; ready = false; if (film) { film.Release(); Destroy(film); film = null; } } return; }
            since += Time.unscaledDeltaTime; if (now != want && since > .10f) { now = want; player.Stop(); player.clip = null; ready = none = false; load = Resources.LoadAsync<VideoClip>("SpireClips/" + now); }
            if (load != null && load.isDone) { var c = load.asset as VideoClip; load = null; if (!c) { none = true; return; } if (!film) film = new RenderTexture((int)c.width, (int)c.height, 0) { name = "Film of a skill" }; player.targetTexture = film; player.clip = c; player.Play(); } if (ready && now == want) seen = Mathf.Min(1, seen + Time.unscaledDeltaTime / .14f);
        }
        /// last of all on the page, so that it lies over everything. left and right: how far it may go
        public static void Draw(float left, float right)
        {
            var m = I; if (!m || Time.frameCount > m.last + 1 || m.none || m.now != m.want || !m.ready || !m.film || m.seen <= 0) return; float k = m.seen * m.seen * (3 - 2 * m.seen), w = 500, h = w * m.film.height / m.film.width, x = Mathf.Clamp(m.at.x - w / 2, left, right - w), y = m.above ? m.at.y - m.reach - h - 58 + 10 * (1 - k) : m.at.y + m.reach + 58 - 10 * (1 - k);
            Mx.Box(x - 10, y - 10, w + 20, h + 58, new Color(.04f, .09f, .15f, .97f * k), 16); Mx.Pic(m.film, x, y, w, h, new Color(1, 1, 1, k), 10); Mx.CardRim(x - 10, y - 10, w + 20, h + 58, Mx.Of(Mx.Gold, k)); Mx.Text(x, y + h + 5, w, 36, m.title, 21, Mx.Of(Mx.Cream, k), TextAnchor.MiddleCenter, Mx.Bold);
        }
        void OnDestroy() { if (film) film.Release(); }
    }
}
