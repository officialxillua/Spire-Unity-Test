// What stands in the world while a quest speaks of it: the sheep of Highcroft at the east fence, and the tent of the two people on the Long Lea. For this hero only, and only with the new quests on. By Billy.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class QuestThings : MonoBehaviour
    {
        static QuestThings I; readonly List<Transform> sheep = new List<Transform>(); readonly List<Person> folk = new List<Person>(); GameObject tent; string on = ""; float look, cough = 6, broken; Vector3 fire;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Quest things"); DontDestroyOnLoad(g); I = g.AddComponent<QuestThings>(); }
        void LateUpdate()
        {
            if (broken > 0) return; try { Step(Mathf.Min(Time.deltaTime, .05f)); } catch (Exception e) { broken = 1; Debug.LogException(e); try { Clear(); } catch (Exception) { } }
        }
        void Clear() { foreach (var s in sheep) if (s) Destroy(s.gameObject); sheep.Clear(); foreach (var p in folk) p.Destroy(); folk.Clear(); if (tent) Destroy(tent); tent = null; on = ""; }
        static Vector3 Ground(float x, float z) { var p = new Vector3(x, 0, z); Game.I.Keep(ref p); return p; }
        static readonly Vector2 FoldAt = new Vector2(368.6f, 130.3f), LeaAt = new Vector2(-60, -1281); static bool Runs(string id, int part) { int p = Quests.PartOf(id); return p >= 0 && p <= part; }
        // people of the chapter that runs. Whoever is there stays until the hero has gone away, and says each of his things once
        class Here_ { public FolkD d; public Person p; public int line; public float wait; } readonly List<Here_> here = new List<Here_>(); float seek;
        void People(float dt)
        {
            var G = Game.I; if (G == null || G.hero == null || Game.Now != Mode.City || !Isle.I || Menus.Showing || Cave.On || Inside.On) { foreach (var h in here) h.p.Destroy(); here.Clear(); return; } var me = G.hero.pos;
            if ((seek -= dt) <= 0)
            {
                seek = .5f; var F = Quests.Folk; if (F != null) foreach (var d in F)
                {
                    if (new Vector2(me.x - d.x, me.z - d.z).magnitude > 60) continue; var h = here.Find(q => q.d.n == d.n && q.d.x == d.x && q.d.z == d.z); if (h == null) here.Add(new Here_ { d = d, wait = .6f, p = new Person(d.n, d.fem > 0, string.IsNullOrEmpty(d.trade) ? "general" : d.trade, Ground(d.x, d.z), 0) }); else if (h.d != d) { h.d = d; h.line = 0; h.wait = Mathf.Max(h.wait, .6f); }
                }
                for (int i = here.Count - 1; i >= 0; i--) { var h = here[i]; if ((me - h.p.p).magnitude > (F != null && Array.IndexOf(F, h.d) >= 0 ? 65 : 32)) { h.p.Destroy(); here.RemoveAt(i); } }
            }
            foreach (var h in here) { float D = new Vector2(me.x - h.p.p.x, me.z - h.p.p.z).magnitude; if (D < 14) h.p.Face(me, dt, 2); h.p.Tick(dt, D < 8); if (D > 8.5f || Hud.Open || h.line >= h.d.t.Length || (h.wait -= dt) > 0) continue; var s = h.d.t[h.line++]; float l = Mathf.Clamp(s.Length * .055f + 1, 2.6f, 5); h.wait = l + .3f; Hud.Note(h.d.n + ": \"" + s + "\"", l); Sfx.Play("tick", .3f); }
        }
        void Step(float dt)
        {
            People(dt);
            var G = Game.I; if (G == null || G.hero == null || Game.Now != Mode.City || !Isle.I || !Quests.New || Menus.Showing) { if (on != "") Clear(); return; } var me = G.hero.pos; look -= dt;
            if (look <= 0)
            {
                look = .5f; string want = ""; if (!Cave.On && !Inside.On) { var h = new Vector2(me.x, me.z); if ((h - FoldAt).magnitude < 75 && (on == "fold" || Runs("t2", 1))) want = "fold"; else if ((h - LeaAt).magnitude < 75 && (on == "lea" || Runs("t8", 1))) want = "lea"; /* whoever is there stays until the hero has gone away */ }
                if (want != on) { Clear(); on = want; if (want == "fold") Fold(); else if (want == "lea") Lea(); }
            }
            float T = Time.time; if (on == "fold")
            {
                for (int i = 0; i < sheep.Count; i++) { float k = i * 1.7f, graze = Mathf.Sin(T * .23f + k); sheep[i].rotation = Quaternion.Euler(graze > .2f ? 9 + 3 * Mathf.Sin(T * 2.1f + k) : 0, k * 61 + 14 * Mathf.Sin(T * .11f + k), 0); }
                // the last one is not quite like the others
                if ((cough -= dt) < 0) { cough = 11; var s = sheep[sheep.Count - 1].position; bool near = (me - s).magnitude < 14; if (near) Pops.Say(s + Vector3.up * 1.5f, Quests.PartOf("t2") != 0 ? "Baa." : UnityEngine.Random.value < .5f ? "Ahem." : "...forty-one", Pops.Plain); }
            }
            else if (on == "lea")
            {
                foreach (var p in folk) { if ((me - p.p).magnitude < 6) p.Face(me, dt); p.Tick(dt, (me - p.p).magnitude < 5); }
                Fx.Dot(fire + Vector3.up * .3f, 1.5f, new Color(1, .55f, .22f), .16f); for (int j = 0; j < 5; j++) { float v = Mathf.Repeat(T * 1.1f + j / 5f, 1); Fx.Dot(fire + new Vector3(Mathf.Sin(T * 6 + j * 2.1f) * .1f, .8f * v, 0), .22f * (1 - v), new Color(1, Mathf.Lerp(.8f, .3f, v), .2f), .8f); }
            }
        }
        void Fold()
        {
            for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = 2.2f + 1.45f * Mathf.Sqrt(i) + (i % 3) * .5f; var p = Ground(FoldAt.x + Mathf.Sin(a) * r, FoldAt.y + Mathf.Cos(a) * r); var t = Geo.Put(WaySkills.OneSheep, null, p).transform; t.name = "Sheep"; t.localScale = Vector3.one * (i == 13 ? .86f : 1.05f + .06f * (i % 4)); sheep.Add(t); }
        }
        void Lea()
        {
            var at = Ground(-56, -1276); var c = new Wild.Clay(); c.Turn(new[] { 1.75f, 0, 1.70f, .08f, .06f, 2.15f, .001f, 2.2f }, 4, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 45, 0), Vector3.one), "#b9a078", "#ecdcb6", .02f, 3); c.Turn(new[] { .62f, 0, .02f, 1.45f }, 4, Matrix4x4.TRS(new Vector3(0, 0, -.86f), Quaternion.Euler(-14, 45, 0), new Vector3(1, 1, .7f)), "#4a3a34", "#6b5546"); c.Ball(new Vector3(1.9f, .22f, .3f), new Vector3(.34f, .22f, .26f), "#7a5a40", "#a57e58", .1f, 5); tent = Geo.Put(c.Made("Tent"), null, at); tent.transform.rotation = Quaternion.Euler(0, 40, 0);
            fire = Ground(-59, -1279.5f); folk.Add(new Person("Settler Maren", true, "general", Ground(-60.6f, -1278.4f), 2.4f)); folk.Add(new Person("Settler Joss", false, "general", Ground(-57.6f, -1281f), 5.6f));
        }
    }
    public static partial class WaySkills { public static Mesh OneSheep { get { return Sheep; } } }
}
