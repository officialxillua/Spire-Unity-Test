// Jerry Jr to be seen: the figure, what he holds, his horse, his rod, the name over his head and what he says. The same for the one who called him (Jerry.cs) and for the others (JerrySeen.cs).
// Looks and gear are those of the game: steel armour in dull metal, a dark green cloak, a Paladin's sword and shield. The rules are in JerryCore.cs.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class JerryBody
    {
        public const string Cls = "shield"; public Rig rig; public Vector3 pos; public float a, flash; public string line = "", under = ""; public float lineUntil, lw, lh; public bool Mounted { get { return horse != null && !comes && up >= 1; } }
        static PersonLook who; static int[] worn; static Look look; static ClassD cls; static readonly float[] Sheet = new float[29];
        MoveD move; float t, idle, lean; float[] from; int moveNr = -1; Angler.Seen rod; float rodT; Quad horse; Vector3 hp; float ha, hv, up, goneT; bool comes, goes; bool lay;

        // ---- how he looks ----
        public static PersonLook Face { get { if (who != null) return who; var l = new PersonLook(false); FaceLook.Of(false)[5].Put(l); l.hair = "mback"; l.hairColor = "#7b6f66"; l.tipColor = ""; l.browColor = ""; l.skin = "#dba57e"; l.eyeColor = "#8c93a8"; foreach (var s in new[] { "age=62", "height=18", "weight=12", "muscle=38", "shoulders=25", "jaw=20", "chinwidth=18" }) { var q = s.Split('='); l[q[0]] = int.Parse(q[1]); } return who = l; } }
        /// the steel armour piece by piece, without a helmet. Pine for cloak and skirts, Ash for the metal (Dyes.cs)
        static int[] Worn { get { if (worn != null) return worn; var w = new int[6]; for (int s = 1; s < 6; s++) w[s] = Gear.Code(s, 28); return worn = Dyes.With(Cls, w, false, new BagS { dy = new[] { "steel 3.4 4.4 12.12" } }); } }
        static Look Short { get { return look ?? (look = People.Short(Face)); } }
        static ClassD Class { get { return cls ?? (cls = Array.Find(DB.Classes, c => c.id == Cls) ?? DB.Classes[0]); } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { who = null; worn = null; look = null; cls = null; All.Clear(); }
        /// are his clothes at hand? Asked before he is made, so that the game does not stop for them
        public static bool Ready { get { return Gowns.Ready(Cls, Worn, false); } }
        /// the same face, armour and cloak for somebody made elsewhere (the arena)
        public static void Dress(Rig r) { r.Who = () => Face; r.Outfit = Worn; r.Gown = Masks.Gown(Cls, Worn); r.WearHero(Cls, false, Short); }

        public static readonly List<JerryBody> All = new List<JerryBody>();
        public JerryBody(Vector3 at, float yaw)
        {
            pos = at; a = yaw; var c = Class; rig = new Rig("other", 1, 1, c.stance); rig.Who = () => Face; rig.Outfit = Worn; rig.Gown = Masks.Gown(Cls, Worn); rig.WearSoon(c.id, false, Short); rig.WearArms(Geo.Body("arm_" + c.id)); rig.freeLeft = true; rig.Armed(false); Array.Copy(Person.Rest, rig.cur, 29); All.Add(this);
        }
        public void Destroy() { All.Remove(this); Unrod(); Unhorse(); if (rig != null) rig.Destroy(); rig = null; }
        public void Still() { if (rig != null) rig.Still(); }
        /// he is somewhere one cannot see; the next Tick shows him again
        public void Hide() { move = null; Unrod(); Unhorse(); if (rig != null && rig.root) rig.root.gameObject.SetActive(false); }
        void Unrod() { if (rod != null) Angler.Drop(rod); rod = null; } void Unhorse() { if (horse != null) horse.Destroy(); horse = null; comes = goes = false; up = 0; }

        // ---- a move ----
        public MoveD Move { get { return move; } } public float MoveT { get { return t; } }
        /// one of JerryAt.Moves begins
        public void Do(int i) { MoveD m; if (i < 1 || i >= JerryAt.Moves.Length || !DB.Moves.TryGetValue(JerryAt.Moves[i], out m)) return; move = m; t = 0; from = (float[])rig.cur.Clone(); Sfx.Play("whoosh", .35f, 1, pos); }
        public void Stop() { move = null; }
        /// for the others: nr says when a new one begins
        public void Heard(int i, int nr) { if (nr == moveNr) return; bool first = moveNr < 0; moveNr = nr; if (!first && i > 0) Do(i); }

        // ---- once a picture ----
        public Vector3 Head { get { return rig.root ? rig.root.position + Vector3.up * (lay ? 1 : horse != null && up > .5f ? 1.55f + up : 2.12f) : pos + Vector3.up * 2; } }
        static float[] Breathe(float[] o, float T) { float s = Mathf.Sin(T * 1.6f), slow = Mathf.Sin(T * .37f); o[4] += .02f * s; o[8] = slow * .3f; o[0] = -.006f * (1 + s); o[3] = .03f * slow; o[6] = -.03f * slow; return o; }
        static float Leg(float[] p, int i) { return (.45f * Mathf.Cos(p[i]) + .45f * Mathf.Cos(p[i] + p[i + 3])) * Mathf.Cos(p[i + 2]); }
        // on the ground before a fire: knees up, arms round them. 29 numbers as everywhere (Rig.Set); the hips .25 m over the ground
        static float[] Ground(float T) { var p = Sheet; Array.Clear(p, 0, 29); float s = Mathf.Sin(T * .8f); p[1] = -.12f; p[4] = .34f + .015f * s; p[7] = -.12f + .03f * s; p[8] = .28f * Mathf.Sin(T * .29f); p[10] = p[14] = -1.02f; p[12] = -.10f; p[16] = .10f; p[13] = p[17] = -.72f; p[18] = p[22] = -1.95f; p[20] = -.14f; p[24] = .14f; p[21] = p[25] = 2.55f; p[26] = 1.45f; p[0] = .25f - (Leg(p, 18) + .05f); return p; }
        // rod in both hands, waiting (as Angler.Body has it)
        static float[] Angles(float T) { var p = Sheet; Array.Clear(p, 0, 29); float b = Mathf.Sin(T * 1.3f); p[4] = .05f + .012f * b; p[7] = .12f; p[8] = .05f * Mathf.Sin(T * .4f); p[10] = -.66f; p[11] = .14f; p[12] = -.12f; p[13] = -1.12f; p[14] = -.86f; p[15] = -.46f; p[16] = .12f; p[17] = -1.18f; Legs(p, .23f); return p; }
        // both hands at somebody's line, leaning back with every pull (as Giants.Body has it)
        float[] Hauls(float T, float dt) { lean = Mathf.Lerp(lean, Mathf.Sin(T * 2.4f) > .1f ? 1 : 0, 1 - Mathf.Exp(-6 * dt)); var p = Sheet; Array.Clear(p, 0, 29); p[4] = -.10f - .20f * lean; p[5] = .05f * Mathf.Sin(T * 2.2f); p[7] = .02f; p[10] = -.95f - .40f * lean; p[11] = .16f; p[12] = -.12f; p[13] = -1.20f; p[14] = -1.00f - .34f * lean; p[15] = -.42f; p[16] = .12f; p[17] = -1.22f; Legs(p, .42f + .10f * lean); return p; }
        static void Legs(float[] p, float bn) { p[18] = -.18f - bn * .55f; p[21] = bn * 1.1f; p[22] = .16f - bn * .55f; p[25] = bn * 1.1f + .05f; p[20] = -.13f; p[24] = .13f; p[26] = 1.45f; }
        static float[] Rider(float high, float tilt, float v, float T) { var p = Sheet; Array.Clear(p, 0, 29); float fast = Mathf.InverseLerp(10.4f, 13.6f, v), beat = Mathf.Sin(T * (v > 6 ? 16 : 12)) * Mathf.InverseLerp(2, 6, v); p[1] = tilt * .72f + .03f + fast * .30f; p[4] = .05f + fast * .38f + .04f * beat; p[7] = -.05f - fast * .5f - tilt * .3f; p[8] = v < .3f ? .3f * Mathf.Sin(T * .4f) : 0; p[10] = p[14] = -.62f - .5f * fast; p[12] = -.16f; p[16] = .16f; p[13] = p[17] = -1.05f + .3f * fast; p[18] = p[22] = -1.05f; p[20] = -.55f; p[24] = .55f; p[21] = p[25] = 1.25f; p[26] = 1.45f; p[0] = high + .015f * Mathf.Max(0, beat) - (Leg(p, 18) + .05f); return p; }

        /// flags as in JerryAt. water: where his float lies, if he fishes
        public void Tick(Vector3 at, float yaw, float v, int flags, Vector3 water, float dt)
        {
            var was = pos; pos = at; a = yaw; idle += dt; flash = Mathf.Max(0, flash - dt); if (rig == null) return; if (rig.Fitting()) { if (rig.root.gameObject.activeSelf) rig.root.gameObject.SetActive(false); return; } if (!rig.root.gameObject.activeSelf) { rig.root.gameObject.SetActive(true); rig.Still(); } if ((pos - was).sqrMagnitude > 25) rig.Still();
            bool armed = (flags & JerryAt.Armed) != 0, lies = (flags & JerryAt.Lies) != 0, sits = (flags & JerryAt.Sits) != 0, fishes = (flags & JerryAt.Fishes) != 0, hauls = (flags & JerryAt.Hauls) != 0; lay = lies; float T = Time.time; if (lies || sits || fishes || hauls) move = null; if (move != null && (t += dt) >= move.d * .97f) move = null; Steeds((flags & JerryAt.Rides) != 0, v, dt);
            if (!fishes && rod != null) Unrod(); rig.Flash(Color.white, Mathf.Clamp01(flash / .13f) * .6f); rig.Blow = null; rig.Free = rig.Steps = rig.Ready = rig.Side = rig.Air = rig.Busy = rig.Saddle = false; rig.Up = 0; rig.Armed(armed && !sits && !fishes && !hauls && (horse == null || goes)); var where = pos; float turn = a, rate = 12; float[] p;
            if (lies) { rig.Halt(); rig.Set(pos, a, DB.Kinds["grunt"].down.k[0].p, 10, dt); rig.After(dt, false); return; }
            if (horse != null && !comes && !goes) { var s = horse.Saddle; var to = new Vector3(s.x, hp.y, s.z); var side = new Vector3(Mathf.Cos(ha), 0, -Mathf.Sin(ha)) * .8f; float k = Mathf.SmoothStep(0, 1, up); where = Vector3.Lerp(hp - side, to, k); p = Rider(Mathf.Lerp(.98f, s.y - hp.y + .098f, k), horse.Tilt, v, T); turn = ha; rate = 20; rig.Busy = rig.Saddle = true; }
            else if (move != null) { p = Rig.Along(move.k, t, from); rate = 34; rig.Busy = true; }
            else if (sits) { p = Ground(T); rig.Busy = true; rate = 8; }
            else if (fishes) { p = Angles(T); rig.Busy = true; }
            else if (hauls) { p = Hauls(T, dt); rig.Busy = true; rate = 16; }
            else
            {
                var stand = armed && rig.way != null && rig.way.ok ? rig.way.ready : armed ? Class.stance : Person.Rest; if (v > .15f) { p = rig.StrideOwn(stand, v, dt); rig.Steps = true; rig.Free = !armed; rate = 20; } else { p = rig.Own(stand); if (armed) { p[4] += .02f * Mathf.Sin(idle * 2.1f); rig.Ready = (flags & JerryAt.Blocks) == 0; } else { Breathe(p, T); rig.Steps = rig.Free = true; } rate = 9; }
                if ((flags & JerryAt.Blocks) != 0) { p[14] = -1.35f; p[15] = -.35f; p[16] = .1f; p[17] = -1.15f; p[4] += .1f; rig.Halt(); rig.Free = false; rig.Side = true; }
            }
            rig.Set(where, turn, p, rate, dt); if (move != null) { rig.Blow = move.id; rig.BlowT = t; } if (!Cam.C || (where - Cam.Eye).sqrMagnitude < 90 * 90) rig.After(dt);
            if (fishes) { if (rod == null) { rod = new Angler.Seen { S = Angler.Ph.Cast, pole = 0 }; rodT = 0; } rodT += dt; rod.S = rodT < .95f ? Angler.Ph.Cast : Angler.Ph.Wait; rod.t = rodT < .95f ? rodT : rodT - .95f; rod.spot = water; rod.nib = Mathf.Repeat(rodT, 4.3f) > 4 ? .2f : 0; Angler.DrawFor(rod, rig, pos, a, dt); }
        }

        // ---- his horse: a bay with a green cloth. It comes running, he gets on; when he gets off it runs away again ----
        static float Floor(Vector3 p) { var q = p; Game.I.Keep(ref q); return q.y; }
        void Steeds(bool rides, float v, float dt)
        {
            if (rides && horse == null) { horse = Steed.MakeFor(3, 4, false); if (horse == null) return; comes = true; goes = false; up = 0; hp = pos - new Vector3(Mathf.Sin(a + .5f), 0, Mathf.Cos(a + .5f)) * 11; ha = a; Sfx.Play("whinny", .3f, .9f, hp); } if (horse == null) return;
            if (!rides && !goes) { goes = true; comes = false; up = 0; goneT = 0; } if (rides && goes) { goes = false; comes = true; }
            if (comes || goes) { var d = comes ? pos - hp : new Vector3(Mathf.Sin(ha), 0, Mathf.Cos(ha)); d.y = 0; float D = d.magnitude; if (comes) { ha += Mathf.DeltaAngle(ha * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-8 * dt)); if (D > 30) { hp = pos - d / D * 12; D = 12; } } hv = Mathf.MoveTowards(hv, comes ? Mathf.Max(9, v + 5) : 9, 14 * dt); hp += d / Mathf.Max(.01f, D) * Mathf.Min(hv * dt, comes ? D : 99); if (comes && D < .9f) comes = false; if (goes && (goneT += dt) > 2.6f) { Unhorse(); return; } }
            else { hp.x = pos.x; hp.z = pos.z; ha = a; hv = v; up = Mathf.Min(1, up + dt / .8f); }
            hp.y = Mathf.Lerp(hp.y, comes || goes ? Floor(hp) : pos.y, 1 - Mathf.Exp(-20 * dt)); horse.Show(true); horse.Tick(hp, ha, hv > .2f ? hv : 0, dt);
        }

        // ---- what he says ----
        public void Say(string s) { line = s; lw = 0; lineUntil = Time.unscaledTime + Mathf.Clamp(2.6f + s.Length * .07f, 3.4f, 7); }
    }

    /// his name and his words over his head, as the helpers in the city have them (CrewFolk.cs)
    public class JerryNames : MonoBehaviour
    {
        GUIStyle st; Font body, bold; readonly GUIContent c = new GUIContent(); [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (Application.isBatchMode) return; var g = new GameObject("Name of Jerry Jr"); DontDestroyOnLoad(g); g.AddComponent<JerryNames>(); }
        void Awake() { useGUILayout = false; }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Loading.Hides || Cam.Watch != null || !Cam.C || Game.NoHud || Dev.NoText) return; if (Menus.win == Win.None && !Hud.Open) { var m = GUI.matrix; Jerry.DrawOrders(); GUI.matrix = m; GUI.color = Color.white; } if (JerryBody.All.Count == 0 || Hud.Open || Menus.win != Win.None) return;
            if (st == null) { st = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false, clipping = TextClipping.Overflow }; body = Resources.Load<Font>("SpireFonts/Kanit-Regular"); bold = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); } float k = Screen.height / 1080f; var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.depth = 6; for (int i = 0; i < JerryBody.All.Count; i++) One(JerryBody.All[i], k); GUI.matrix = keep;
        }
        void One(JerryBody o, float k)
        {
            if (o.rig == null || !o.rig.root || !o.rig.root.gameObject.activeSelf) return; var v = Cam.C.WorldToScreenPoint(o.Head); if (v.z < .3f || v.z > 40) return; float x = v.x / k, y = (Screen.height - v.y) / k, A = Mathf.Clamp01((40 - v.z) / 8); Put(x - 200, y - 26 - (o.under != "" ? 18 : 0), 400, 26, Jerry.Name, 19, new Color(.80f, .95f, .78f, A), true); if (o.under != "") Put(x - 300, y - 22, 600, 20, o.under, 14, new Color(.92f, .95f, 1, A), false);
            float T = Time.unscaledTime; if (T > o.lineUntil || o.line == "") return; st.font = body; st.fontSize = 19; st.alignment = TextAnchor.UpperCenter; if (o.lw == 0) { c.text = o.line; st.wordWrap = false; o.lw = Mathf.Min(340, st.CalcSize(c).x + 8); st.wordWrap = true; o.lh = st.CalcHeight(c, o.lw); }
            float a = Mathf.Clamp01((o.lineUntil - T) * 2), top = y - 58 - o.lh; var was = GUI.color; GUI.color = new Color(.07f, .09f, .20f, .80f * a); GUI.DrawTexture(new Rect(x - o.lw / 2 - 12, top - 4, o.lw + 24, o.lh + 10), Texture2D.whiteTexture); GUI.color = was; st.wordWrap = true; Put(x - o.lw / 2, top, o.lw, o.lh, o.line, 19, new Color(1, 1, 1, a), false); st.wordWrap = false;
        }
        void Put(float x, float y, float w, float h, string s, int size, Color q, bool strong) { st.font = strong ? bold : body; st.fontSize = size; st.alignment = TextAnchor.UpperCenter; st.normal.textColor = new Color(.05f, .03f, .14f, q.a * .75f); GUI.Label(new Rect(x + 1, y + 2, w, h), s, st); st.normal.textColor = q; GUI.Label(new Rect(x, y, w, h), s, st); }
    }
}
