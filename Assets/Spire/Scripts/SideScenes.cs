// A short scene for a few of the side quests, not for all of them (Owen, 1 January: "if you wanna put detail like that in the side quests, not so much but much more cinematic", "not all of them").
// The shots stand in Cine.cs beside the others, with ids that begin with "q_". Here: when each of them comes, and the small lights that are in them. It never comes twice by itself; the journal shows it again. By Jerry Jr
using System;
using UnityEngine;

namespace SpireTest
{
    public class SideScenes : MonoBehaviour
    {
        // tale: its number in menus.json. last: it comes when the last part begins, else when the quest is over
        class On_ { public string id; public int tale; public bool last; }
        static readonly On_[] All = { new On_ { id = "q_hill", tale = 0, last = true }, new On_ { id = "q_plates", tale = 25 }, new On_ { id = "q_mill", tale = 30, last = true }, new On_ { id = "q_boat", tale = 31, last = true }, new On_ { id = "q_lamps", tale = 33 } };
        static SideScenes I; static QuestS of; static readonly int[] was = new int[8]; static float wait; static bool broken;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { of = null; wait = 0; broken = false; Array.Clear(was, 0, 8); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode || !Game.I) return; var g = new GameObject("Side scenes"); DontDestroyOnLoad(g); I = g.AddComponent<SideScenes>(); }
        static int Stand(QuestS q, On_ o) { if (q.tales == null || o.tale >= q.tales.Length || q.tales[o.tale] == null) return 0; var r = q.tales[o.tale]; var P = Quests.Tale(o.tale).p; if (r.on >= 3) return 2; return o.last && r.on > 0 && P != null && r.part >= P.Length - 1 ? 1 : 0; }
        void Update()
        {
            if (broken || Game.I == null || Game.Building || Game.I.hero == null) return; try { if (Cine.On) Draw(Time.deltaTime); if ((wait -= Time.unscaledDeltaTime) > 0 || In.Robot || !Menus.On || Game.Now == Mode.Pick) return; wait = .5f; var q = Quests.Me; if (q == null) return; bool fresh = q != of; of = q; for (int i = 0; i < All.Length; i++) { int s = Stand(q, All[i]); bool came = !fresh && was[i] == 0 && s > 0; was[i] = s; if (came && !Cine.Seen(All[i].id)) Cine.Wish(All[i].id, 1.2f); } } catch (Exception e) { broken = true; Debug.LogException(e); }
        }
        static float H(int i, int k) { float v = Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.547f; return v - Mathf.Floor(v); }
        static void Flame(float x, float z, float up, float big) { var p = new Vector3(x, Isle.Ground(x, z) + up, z); float f = 1 + .12f * Mathf.Sin(Time.time * 11 + x) + .07f * Mathf.Sin(Time.time * 17); Fx.Dot(p, .16f * big, new Color(1, .86f, .55f), .95f); Fx.Dot(p, .75f * big * f, new Color(1, .62f, .28f), .32f); Fx.Light(p + Vector3.up * .3f, 7 * big, new Color(1, .66f, .34f), .12f, 1.1f * f); }
        static void Draw(float dt)
        {
            float T = Time.time; if (Cine.Is("q_boat")) for (int i = 0; i < 130; i++) { float u = Mathf.Repeat(H(i, 1) + T * (.016f + .006f * H(i, 2)), 1), x = Mathf.Lerp(560, 640, u), z = -1250 + (H(i, 3) - .5f) * 26 * (1.15f - u) + Mathf.Sin(T * .7f + i) * .5f; float a = Mathf.Sin(u * Mathf.PI) * (.45f + .4f * Mathf.Sin(T * 2 + i * 1.7f)); var p = new Vector3(x, -1.5f, z); Fx.Dot(p, .11f, new Color(.72f, 1, .92f), a); Fx.Dot(p, .55f, new Color(.25f, .9f, .78f), a * .3f); }
            if (Cine.Is("q_hill")) Flame(-108.6f, -384.2f, .5f, 1.2f);
            if (Cine.Is("q_plates")) { float up = -.30f; Flame(250.5f, -1273, up - Isle.Ground(250.5f, -1273), .8f); Flame(251.7f, -1273.5f, up - Isle.Ground(251.7f, -1273.5f), .8f); }
        }
    }
}
