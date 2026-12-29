// The sky behind the maps: every floor has its own, taken from its picture (Resources/SpireIsle/skies.bytes: one column for each floor, the 51st is the new picture of Floor One), and soft clouds. By Jerry Jr, for Owen.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class MapView
    {
        static Texture2D skies, puffs;
        static Texture2D Picture(string n, bool keep = false) { var a = Resources.Load<TextAsset>("SpireIsle/" + n); if (!a) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, !keep, false) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; t.LoadImage(a.bytes, !keep); Resources.UnloadAsset(a); return t; }
        static bool Skies() { if (!skies) { skies = Picture("skies", true); if (skies) skies.filterMode = FilterMode.Bilinear; } if (!puffs) puffs = Picture("skyclouds"); return skies; }
        static float Column(int floor) { return ((floor == 0 ? 50 : floor % 50) + .5f) / 51; }
        // a part of the screen painted with the sky of a floor. y0 and h: where its picture begins and how high it is, so that both run on into each other
        static void SkyPart(Rect r, int floor, float y0, float h, float a) { GUI.color = new Color(1, 1, 1, a); GUI.DrawTextureWithTexCoords(r, skies, new Rect(Column(floor), 1 - (r.yMax - y0) / h, 0, r.height / h)); GUI.color = Color.white; }
        // the edges of the picture melt into the sky
        static void Feather(Rect p, int floor, float right, float u)
        {
            const int N = 26; float s = 3.2f * u; for (int i = 0; i < N; i++)
            {
                float a = 1 - i / (float)N; a *= a; if (p.x > .5f) SkyPart(new Rect(p.x + i * s, p.y, s + .3f, p.height), floor, p.y, p.height, a); if (p.xMax < right - .5f) SkyPart(new Rect(p.xMax - (i + 1) * s, p.y, s + .3f, p.height), floor, p.y, p.height, a);
                if (p.y > .5f) SkyPart(new Rect(p.x, p.y + i * s, p.width, s + .3f), floor, p.y, p.height, a); if (p.yMax < Screen.height - .5f && i < 8) SkyPart(new Rect(p.x, p.yMax - (i + 1) * s * .6f, p.width, s * .6f + .3f), floor, p.y, p.height, Mathf.Pow(1 - i / 8f, 2));
            }
        }
        static void Puff(int kind, Vector2 c, float w, Color k) { if (!puffs || k.a < .01f) return; GUI.color = k; GUI.DrawTextureWithTexCoords(new Rect(c.x - w / 2, c.y - w / 4, w, w / 2), puffs, new Rect(kind % 2 * .5f, kind / 2 % 2 * .5f, .5f, .5f)); GUI.color = Color.white; }
        // clouds wear a little of the colour of their sky
        static Color Cloudy(int floor, float y, float a) { var c = skies.GetPixelBilinear(Column(floor), 1 - y); c = Color.Lerp(Color.white, c, .38f); c.a = a; return c; }
        // a few clouds to the left and right of a map that does not fill the screen
        static void SideClouds(Rect p, int floor, float right, float u)
        {
            for (int side = 0; side < 2; side++) { float x0 = side == 0 ? 0 : p.xMax, x1 = side == 0 ? p.x : right, room = x1 - x0; if (room < 170 * u) continue; for (int i = 0; i < 4; i++) { int n = side * 4 + i; float w = Mathf.Min(room * .82f, (190 + n * 71 % 120) * u), t = Time.unscaledTime * (.012f + n % 3 * .004f) + n * 1.7f, y = (.20f + .21f * i + side * .09f) * Screen.height; Puff(n, new Vector2(x0 + room / 2 + Mathf.Sin(t) * (room - w) * .5f, y), w, Cloudy(floor, y / Screen.height, .80f)); } }
        }

        // ---- the sky behind all the floors: that of the map one has looked at last. Whoever stays at another floor for three seconds gets the sky of that one, softly ----
        static int skyNow, skyNext = -1, skyNear; static float skyWait, skyFade; const float SkyStay = 3, SkyTime = 1.6f;
        static void SkyOf(int floor) { skyNow = skyNear = floor; skyNext = -1; skyWait = 0; }
        static void FloorsSky(float u)
        {
            float sw = Screen.width, sh = Screen.height, dt = Mathf.Min(Time.unscaledDeltaTime, .1f); if (!Skies()) { GUI.color = new Color(.30f, .55f, .80f); GUI.DrawTexture(new Rect(0, 0, sw, sh), Texture2D.whiteTexture); GUI.color = Color.white; return; }
            int near = Mathf.Clamp(Mathf.RoundToInt(floorAt), 0, Top_ - 1); if (near != skyNear) { skyNear = near; skyWait = 0; } if (skyNext >= 0) { skyFade += dt / SkyTime; if (skyFade >= 1) { skyNow = skyNext; skyNext = -1; } } else if (near != skyNow && (skyWait += dt) > SkyStay) { skyNext = near; skyFade = 0; skyWait = 0; }
            var all = new Rect(0, 0, sw, sh); float k = skyNext >= 0 ? Mathf.SmoothStep(0, 1, skyFade) : 0; SkyPart(all, skyNow, 0, sh, 1); if (k > 0) SkyPart(all, skyNext, 0, sh, k);
            // near ones are larger, and go by faster when one goes up
            for (int i = 0; i < 13; i++) { float far = .35f + i % 5 * .16f, w = (250 + i * 97 % 260) * (.6f + far * .7f) * u, x = Mathf.Repeat(i * .6180f + Time.unscaledTime * .0022f * far, 1) * (sw + w) - w / 2, y = Mathf.Repeat(i * .3819f + floorAt * .34f * far, 1) * (sh + w / 2) - w / 4, yy = Mathf.Clamp01(y / sh); var c = Cloudy(skyNow, yy, .45f + .45f * far); if (k > 0) c = Color.Lerp(c, Cloudy(skyNext, yy, c.a), k); Puff(i, new Vector2(x, y), w, c); }
        }
    }
}
