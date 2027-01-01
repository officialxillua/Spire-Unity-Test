// Catches a black picture in the act (Owen, 1 January: "a black flicker again"). Only where one tries things out: players have nothing of it.
// Every picture is copied very small and looked at a moment later. Was one black while one played, the log says so, with what went on just then. Says it nothing although he saw one, the picture was whole when it left the game, and it was the screen or the driver.
#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class BlackWatch : MonoBehaviour
    {
        static int said, seen; static float last = -9, loaded = -9; RenderTexture big, small; readonly WaitForEndOfFrame end = new WaitForEndOfFrame();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { said = seen = 0; last = loaded = -9; if (Application.isBatchMode || !SystemInfo.supportsAsyncGPUReadback) return; var g = new GameObject("Black watch"); DontDestroyOnLoad(g); g.AddComponent<BlackWatch>(); }
        void OnEnable() { StartCoroutine(Look()); }
        void OnDestroy() { if (big) big.Release(); if (small) small.Release(); }
        static bool Playing { get { return !In.Robot && Game.I && !Game.Building && Game.I.hero != null && Application.isFocused && Cam.Watch == null; } }
        IEnumerator Look()
        {
            while (true)
            {
                yield return end; if (Loading.On) loaded = Time.unscaledTime; if (!Playing || Loading.On || Time.unscaledTime - loaded < .8f || Screen.width < 64) continue;
                if (!big || big.width != Screen.width || big.height != Screen.height) { if (big) big.Release(); big = new RenderTexture(Screen.width, Screen.height, 0) { useMipMap = true, autoGenerateMips = false }; if (!small) small = new RenderTexture(16, 9, 0, RenderTextureFormat.ARGB32); }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(big); big.GenerateMips(); Graphics.Blit(big, small); int f = Time.frameCount; float dt = Time.unscaledDeltaTime, at = Time.unscaledTime; bool book = Hud.Open;
                AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, r => { if (r.hasError) return; var d = r.GetData<Color32>(); int top = 0, n = 0, sum = 0; for (int i = 0; i < d.Length; i++) { int m = Mathf.Max(d[i].r, Mathf.Max(d[i].g, d[i].b)); if (m > top) top = m; sum += m; if (m < 6) n++; } if (n < d.Length * .8f) { seen = 0; return; } Tell(f, dt, at, book, n * 100 / d.Length, top); });
            }
        }
        static void Tell(int f, float dt, float at, bool book, int part, int top)
        {
            seen++; if (said > 30 || Time.unscaledTime - last < .5f && seen > 1) return; last = Time.unscaledTime; said++; if (Game.I == null || Game.I.hero == null) return; var p = Game.I.hero.pos;
            Debug.LogWarning("Spire: BLACK PICTURE no. " + f + ", " + part + "% of it, brightest " + top + ", took " + (dt * 1000).ToString("0") + " ms, " + at.ToString("0.0") + " s after the start, at " + p.x.ToString("0") + " " + p.z.ToString("0") + ", " + Menus.Spot() + (Inside.On ? ", in a room" : "") + (Cave.On ? ", in a cave" : "") + (book ? ", a page open" : "") + ", picture by " + Dlss.Says + ", DLSS " + Dlss.Names[Dlss.Mode] + ", eye " + (Cam.C ? Cam.C.transform.position + " " + Cam.C.transform.eulerAngles : "-") + ", HP " + Game.I.hero.hp.ToString("0") + (Game.I.hero.Striking ? ", using something" : ""));
        }
    }
}
#endif
