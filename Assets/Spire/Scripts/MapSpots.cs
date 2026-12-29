// The places on the maps of the other floors: they light up under the mouse and say what they are, and a click goes nearer. Assets/Spire/Floors~/places.txt says where they stand, one to a line:
// floor | kind | x | y | name | text, with x and y from 0 to 1 over the map part of the sheet. By Jerry Jr, for Owen.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static partial class MapView
    {
        class Spot2 { public string name, text; public bool wide; public Vector2 at; public float a, b; /* half as wide and as high, in parts of the width of the picture */ }
        static readonly List<Spot2> spots = new List<Spot2>(); static Spot2 spot; static Texture2D ring;
        static void Spots_(int floor)
        {
            spots.Clear(); spot = null; if (floor == 0) return;
#if UNITY_EDITOR
            var f = Application.dataPath + "/Spire/Floors~/places.txt"; if (!System.IO.File.Exists(f)) return; string head_ = (floor + 1) + "|"; foreach (var l in System.IO.File.ReadAllLines(f))
            {
                if (!l.StartsWith(head_, StringComparison.Ordinal)) continue; var q = l.Split(new[] { '|' }, 6); float x, y; if (q.Length < 6 || !float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(q[3], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) continue;
                bool land = q[1] == "land", town = q[1] == "town"; spots.Add(new Spot2 { name = q[4], text = q[5], wide = land, at = new Vector2(x, y) / Torn, a = land ? .075f : town ? .050f : .046f, b = land ? .036f : town ? .040f : .021f });
            }
#endif
        }
        static Spot2 SpotAt(Vector2 m, Rect r) { Spot2 b = null; float best = 1e9f; foreach (var s in spots) { float x = (m.x - r.x - s.at.x * r.width) / r.width / s.a, y = (m.y - r.y - s.at.y * r.height) / r.width / s.b, d = x * x + y * y; if (d >= 1) continue; d += s.wide ? 2 : 0; if (d < best) { best = d; b = s; } } return b; }
        static void SpotLight(Rect r)
        {
            if (spot == null) return; if (!ring) { const int N = 256; ring = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave }; var c = new Color32[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float d = 112 - new Vector2(i - 127.5f, j - 127.5f).magnitude, on = Mathf.Clamp01(d + .5f), rim = on * Mathf.Clamp01(1 - d / 6), glow = d < 0 ? Mathf.Clamp01(1 + d / 14) * .30f : 0; c[j * N + i] = new Color(1, 1, 1, Mathf.Max(on * .28f + rim * .62f, glow)); } ring.SetPixels32(c); ring.Apply(true, true); }
            float a = spot.a * r.width * 128 / 112, b = spot.b * r.width * 128 / 112; GUI.color = new Color(Blue_.r, Blue_.g, Blue_.b, .88f + .12f * Mathf.Sin(Time.unscaledTime * 4)); GUI.DrawTexture(new Rect(r.x + spot.at.x * r.width - a, r.y + spot.at.y * r.height - b, a * 2, b * 2), ring); GUI.color = Color.white;
        }
    }
}
