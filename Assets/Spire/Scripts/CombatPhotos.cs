#if UNITY_EDITOR
// Tries out the action style (Combat.cs) for the menu Spire > Pictures of the rooms, word "waltzcombat": does everything go where one looks, does nothing lock on by itself, how much does the help help, and how soon follows one ability on another.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace SpireTest
{
    public static class CombatPhotos
    {
        static Foe foe; static readonly Vector3 at = new Vector3(0, 0, 14); static readonly BindingFlags In_ = BindingFlags.NonPublic | BindingFlags.Instance;
        static void Place(Hero P, float far, float side) { P.pos = at; P.height = P.vy = 0; P.move = null; P.peace = false; P.drawn = true; P.a = Mathf.PI; P.energy = P.stamina = 100; Array.Clear(P.ready, 0, P.ready.Length); Fight.Shots.Clear(); Fight.Zones.Clear(); Fight.Lock = null; foreach (var f in Fight.Foes) f.Remove(); Fight.Foes.Clear(); foe = new Foe("grunt", at + new Vector3(side, 0, -far), 1) { passive = true, hp = 99999, max = 99999 }; Fight.Foes.Add(foe); Cam.Pitch = .10f; Cam.Yaw = Mathf.PI; }
        // turns the camera until the crosshair lies on him, and then so many degrees off
        static bool Hover(Hero P, float off = 0) { var d = foe.pos - P.pos; float y0 = Mathf.Atan2(d.x, d.z); for (int i = 0; i < 160; i++) { float y = y0 + (i % 2 == 0 ? 1 : -1) * (i / 2) * .003f; var look = Quaternion.Euler(Cam.Pitch * Mathf.Rad2Deg, y * Mathf.Rad2Deg, 0) * Vector3.forward; var eye = Cam.Eye; var q = foe.pos + Vector3.up - eye; float u = Vector3.Dot(q, look); var p = eye + look * u - foe.pos; if (new Vector2(p.x, p.z).magnitude < foe.r * .5f) { Cam.Yaw = y + off * Mathf.Deg2Rad; return true; } } Cam.Yaw = y0 + off * Mathf.Deg2Rad; return false; }
        static float Deg(float a, float b) { return Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg)); }

        internal static IEnumerator Run(Action<string> say)
        {
            var G = Game.I; bool help = Set.Assist; float cap = Time.captureDeltaTime; Time.captureDeltaTime = 1 / 60f; Weather.FixKind = 0; Weather.FixHour = 11; Game.God = true; Cam.Watch = null; string dir = "Self-test/rooms/";
            foreach (var cls in Array.ConvertAll(DB.Classes, c => c.id))
            {
                G.Choose(Array.FindIndex(DB.Classes, c => c.id == cls), true); G.ToCity(true); yield return CrimsonPhotos.Wait(150); var P = G.hero; P.level = 50; int bad = 0;
                for (int way = 0; way < 3; way++)
                {
                    if (P.path != way) P.Walk(way); for (int i = 0; i < P.c.skills.Length; i++) P.own[i] = 0; Combat.Force = true; string slow = ""; var S = P.c.skills; int keys = 0;
                    for (int k = 0; k < S.Length; k++)
                    {
                        if (DoubleJump.Is(S[k])) continue; string q = Combat.Combo(cls, S[k].move); if (q == "") { say("  " + S[k].name + " has no keys"); bad++; continue; } Place(P, 4, 2.4f); yield return CrimsonPhotos.Wait(2); foe.pos = at + new Vector3(2.4f, 0, -4); Cam.Yaw = Mathf.PI;
                        bool got = Combat.Tried(P, q[0] == '-' ? "" : q[0].ToString(), q[1]); var bs = (int)typeof(Hero).GetField("bufferedSkill", In_).GetValue(P); if (got && bs == k) keys++; else { say("  " + S[k].name + " on " + Combat.Say(q) + " gives " + (got ? S[bs].name : "nothing")); bad++; }
                        typeof(Hero).GetMethod("Do", In_).Invoke(P, new object[] { "move", k }); if (P.move == null) { slow += ", " + S[k].name + " at once"; continue; } var ev = (List<KeyValuePair<float, Action>>)typeof(Hero).GetField("events", In_).GetValue(P); float free = (float)typeof(Hero).GetProperty("MoveFree", In_).GetValue(P), now = Combat.Free(P.move, ev, free); slow += ", " + S[k].name + " " + free.ToString("0.00") + ">" + now.ToString("0.00"); if (Deg(P.a, Combat.Yaw(P, P.pos + Cam.Look * 20)) > 6) { say("  " + S[k].name + " turned away from the look by " + Deg(P.a, Cam.Yaw).ToString("0")); bad++; }
                    }
                    say(cls + " way " + way + ": " + keys + " abilities answer to their keys. Next one after (s), before and now: " + slow.TrimStart(',', ' '));
                }
                if (P.path != 0) P.Walk(0); for (int i = 0; i < P.c.skills.Length; i++) P.own[i] = 0; if (cls != "archer" && cls != "dance") { say(cls + ": " + bad + " mistakes"); continue; }
                // an ability one has not learned lets the plain key through; one that is not ready does not
                { Place(P, 6, 0); yield return null; string c0 = Combat.Moves(cls)[0]; int s0 = Array.FindIndex(P.c.skills, s => s.move == c0); P.ready[s0] = Fight.T + 5; say("  left button while its ability rests: " + (Combat.Tried(P, "^", 'L') ? "WRONG" : "strikes")); P.own[s0] = -1; say("  not learned: " + (Combat.Tried(P, "^", 'L') ? "WRONG" : "strikes")); P.own[s0] = 0; }
                // straight on, beside, and beside in the classic way
                foreach (var t in new[] { new { n = "crosshair on him", act = true, off = 0f }, new { n = "15 degrees beside him", act = true, off = 15f }, new { n = "the same in the classic way", act = false, off = 15f } })
                {
                    int hit = 0; float most = 0; for (int k = 0; k < 8; k++) { Combat.Force = t.act; Set.Assist = false; Place(P, cls == "archer" ? 9 : 2.2f, 0); yield return CrimsonPhotos.Wait(20); Place_(P, cls == "archer" ? 9 : 2.2f); Hover(P, t.off * (cls == "archer" ? 1 : 6)); yield return null; float hp = foe.hp; P.Begin(P.c.chain[0]); most = Mathf.Max(most, Deg(P.a, Cam.Yaw)); yield return CrimsonPhotos.Wait(60); if (foe.hp < hp) hit++; } say("  " + t.n + ": " + hit + " of 8 hit, turned from the look by " + most.ToString("0.0") + " degrees");
                }
                if (cls == "archer") foreach (float v in new[] { 0f, 2f, 4f, 13f }) foreach (bool h in new[] { false, true })
                {
                    int hit = 0; for (int k = 0; k < 16; k++) { Combat.Force = true; Set.Assist = h; float far = 7 + k % 4 * 4, way = k % 2 == 0 ? 1 : -1; Place(P, far, 0); yield return CrimsonPhotos.Wait(6); Place_(P, far); Hover(P); float hp = foe.hp; P.Begin(P.c.chain[0]); bool flies = false; for (int i = 0; i < 90; i++) { if (Fight.Shots.Count > 0) flies = true; if (!flies) Hover(P); foe.pos = at + new Vector3(flies ? way * v * Mathf.Min(i, 999) / 60f * 0 + (foe.pos.x - at.x) + way * v / 60f : 0, 0, -far); yield return null; } if (foe.hp < hp) hit++; }
                    say("  he moves aside with " + v + " m/s once it flies, help " + (h ? "on" : "off") + ": " + hit + " of 16 hit");
                }
                // how it looks: the crosshair, the list, an empty bar
                Combat.Force = true; Set.Assist = true; bool combos = Set.Combos; Set.Combos = true; Place(P, 6, 0); Hover(P); for (int i = 0; i < 90; i++) { Hover(P); foe.pos = at + new Vector3(0, 0, -6); yield return null; } var pic = new Texture2D(1600, 900, TextureFormat.RGB24, false); yield return CrimsonPhotos.Shoot(pic, 0, 0, 1600, 900, 1); pic.Apply(); File.WriteAllBytes(dir + "combat_" + cls + ".jpg", pic.EncodeToJPG(90));
                bool hud = Menus.Showing; foreach (var page in new[] { "combat", "combos" }) { Menus.Preview(page); yield return CrimsonPhotos.Wait(40); yield return CrimsonPhotos.Shoot(pic, 0, 0, 1600, 900, 1); pic.Apply(); File.WriteAllBytes(dir + "combat_" + cls + "_" + page + ".jpg", pic.EncodeToJPG(90)); Menus.Preview(null); yield return null; } UnityEngine.Object.Destroy(pic); Set.Combos = combos; say(cls + ": " + bad + " mistakes");
            }
            Combat.Force = null; Set.Assist = help; Game.God = false; Time.captureDeltaTime = cap; CrimsonPhotos.Tidy();
        }
        static void Place_(Hero P, float far) { P.pos = at; foe.pos = at + new Vector3(0, 0, -far); P.move = null; }
    }
}
#endif
