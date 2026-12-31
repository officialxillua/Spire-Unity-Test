// The way one has marked on the map, and the small round map in the corner.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    /// a place marked on the parchment map: a light stands over it, the compass and the round map point to it, and it goes out when one is there
    public static class Mark
    {
        public static bool On; public static Vector2 At; public static string Name = "Your mark"; public static readonly Color Col = new Color(.36f, .93f, .90f); static float t;
        public static void Reset() { On = false; }
        public static void Set(Vector2 p, string name) { At = p; Name = name; On = true; Sfx.Play("tick", .7f); }
        public static void Clear() { On = false; }
        public static float Far(Vector3 p) { return new Vector2(p.x - At.x, p.z - At.y).magnitude; }
        public static void Tick(Hero P, float dt)
        {
            if (!On || P == null || Game.Now != Mode.City) return; t += dt; float d = Far(P.pos); if (d < 5) { On = false; Menus.Say("You are there: " + Name); Sfx.Play("level", .35f); Fx.Ring(new Vector3(At.x, P.pos.y + .1f, At.y), .2f, 3, Col, .1f, .9f); return; }
            float y = Isle.I && new Vector2(At.x, At.y).magnitude > 90 ? Isle.Ground(At.x, At.y) : 0; var a = new Vector3(At.x, y, At.y); float w = Mathf.Clamp(d * .006f, .25f, 3), k = Mathf.Clamp01((d - 5) / 20); Fx.Strip(a, a + Vector3.up * 90, w * 1.6f, w * .4f, Col, .34f * k, 0); Fx.Strip(a, a + Vector3.up * 60, w * .5f, w * .1f, Color.white, .5f * k, 0);
            if (d < 120) for (int i = 0; i < 2; i++) { float q = (t * .5f + i * .5f) % 1; Fx.Ring(a + Vector3.up * .15f, 1.8f * q, 1.8f * q + .12f, Col, .8f * (1 - q), .8f * (1 - q)); }
        }
    }

    public static partial class Menus
    {
        static Material mini; static readonly int MiniAt = Shader.PropertyToID("_At"), MiniTurn = Shader.PropertyToID("_Turn"); static readonly string[] Four_ = { "N", "E", "S", "W" }; static string mapWhere, mapHour, mapLine; // HUD-LAY
        static void RoundMap()
        {
            const float s = 206; float x = W - s - 22, y = 18, c = x + s / 2, m = y + s / 2; var sheet = MapView.Paper; if (!sheet) return; bool town = Mathf.Abs(Cave.Out.x) < 95 && Mathf.Abs(Cave.Out.z) < 95; float reach = town ? 62 : 120, yaw = Cam.Yaw; float cs = Mathf.Cos(yaw), sn = Mathf.Sin(yaw);
            Mx.Img("shadow", x - 14, y - 8, s + 28, s + 30, new Color(0, 0, 0, .35f)); if (Event.current.type == EventType.Repaint) { if (!mini) { var sh = Resources.Load<Shader>("SpireShaders/SpireMini"); if (!sh) return; mini = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; } var u = MapView.Flat(Cave.Out.x, Cave.Out.z); var e = MapView.Size(reach); if (Cave.Maze) { sheet = Cave.MazeMap; u = Cave.MazeAt; u.y = 1 - u.y; e = Cave.MazeSize(37); } mini.SetVector(MiniAt, new Vector4(u.x, 1 - u.y, e.x, e.y)); mini.SetVector(MiniTurn, new Vector4(cs, sn, Mx.A, 0)); Graphics.DrawTexture(new Rect(x, y, s, s), sheet, mini); }
            float R = s / 2 * .93f; Vector2 on(float wx, float wz, float edge) /* HUD-LAY: functions of this one, no new objects in every picture */ { float dx = wx - Cave.Out.x, dz = wz - Cave.Out.z; var q = new Vector2(dx * cs - dz * sn, -(dx * sn + dz * cs)) / reach * R; float l = q.magnitude, most = R - edge; if (l > most) q *= most / l; return new Vector2(c, m) + q; }
            void pip(Vector2 q, float r, Color col) { Mx.Img("pip", q.x - r - 2, q.y - r - 2, r * 2 + 4, r * 2 + 4, new Color(.06f, .09f, .17f, .9f)); Mx.Img("pip", q.x - r, q.y - r, r * 2, r * 2, col); }
            if (Cave.Maze) goto you; if (Isle.I) foreach (var p in Isle.I.plan.places) if (p.big > 0 || p.kind == "dungeon") { float d = new Vector2(p.x - Cave.Out.x, p.z - Cave.Out.z).magnitude; if (d < reach) pip(on(p.x, p.z, 0), 5, p.kind == "dungeon" ? new Color(.62f, .42f, .86f) : new Color(.96f, .80f, .45f)); }
            foreach (var o in NetPlay.Near()) pip(on(o.x, o.z, 8), 5, Mx.Mint); var Q = HudQuest; /* HUD-LAY: looked up once in every picture */ if (Q != null && Q.on == 1) for (int i = 0; i < Q.goals.Length; i++) if (Q.have[i] < Q.goals[i].n && (Q.goals[i].x != 0 || Q.goals[i].z != 0)) { var to = QuestStar.At(Q.goals[i]); var q = on(to.x, to.y, 12); Mx.Img("star", q.x - 13, q.y - 13, 26, 26, Mx.Gold); break; }
            if (Mark.On) { var q = on(Mark.At.x, Mark.At.y, 12); Pin(q.x, q.y + 6, 26); }
            { float a = -yaw; for (int i = 0; i < 4; i++) { float g = a + i * Mathf.PI / 2; var q = new Vector2(c + Mathf.Sin(g) * (R + 1), m - Mathf.Cos(g) * (R + 1)); float r = i == 0 ? 13 : 9; Mx.Img("pip", q.x - r, q.y - r, r * 2, r * 2, new Color(.07f, .13f, .24f)); Mx.Img("piprim", q.x - r, q.y - r, r * 2, r * 2, Mx.Gold); Mx.Text(q.x - 20, q.y - 15, 40, 28, Four_[i], i == 0 ? 17 : 12, i == 0 ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); } }
            you:
            // you: an arrow that looks where the hero looks
            { var keep = GUI.matrix; float g = (P.a - yaw) * Mathf.Rad2Deg; GUI.matrix = keep * Matrix4x4.TRS(new Vector3(c, m, 0), Quaternion.Euler(0, 0, g), Vector3.one); Mx.Sign("up", -15, -15, 30, new Color(.06f, .09f, .17f)); Mx.Sign("up", -11, -12, 22, new Color(.45f, .95f, 1)); GUI.matrix = keep; }
            string at = NearName(); if (Weather.On) { string hour = HudWords.Hour(Weather.Hour); if (at == "") at = hour; else { if (mapLine == null || !ReferenceEquals(mapHour, hour) || mapWhere != at) { mapWhere = at; mapHour = hour; mapLine = at + "  " + hour; } at = mapLine; } } /* HUD-LAY: a new line only when place or time is another one */ if (at != "") Mx.Ring(x - 60, y + s - 2, s + 120, 28, at, 18, Mx.Cream, TextAnchor.MiddleCenter);
        }
        static void Pin(float x, float y, float s) { Mx.Img("pin", x - s / 2 - 2, y - s - 2, s + 4, s + 4, new Color(.05f, .10f, .18f)); Mx.Img("pin", x - s / 2, y - s, s, s, Mark.Col); }
        static string NearName() { if (Cave.On) return Cave.Name; if (!Isle.I) return "Lantern Square"; float best = 1e9f; string n = ""; foreach (var p in Isle.I.plan.places) { float d = new Vector2(p.x - Cave.Out.x, p.z - Cave.Out.z).magnitude, r = p.big > 0 ? 110 : 60; if (d < r && d < best) { best = d; n = p.name; } } return n; }
    }
}
