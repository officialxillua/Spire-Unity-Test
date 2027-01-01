// What stands in a house of one's own, and decorating it. Things are taken with the mouse, turned, coloured, put on tables, hung on walls and from the ceiling, in the living room, in the hall and up on the gallery.
using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpireTest
{
    public static partial class Nest
    {
        public static HouseS H; public static RoomD D; public static readonly List<Put> All = new List<Put>(); static Transform room; static Material own; static MaterialPropertyBlock mark; static float next;
        public static bool Here { get { return room != null; } }

        // ---- coming in and going out ----
        public static void Begin(HouseS h, RoomD d, Transform r) { h = Visits.Swap(h); /* NET-VISIT: a visitor sees the owner's house */ End(); H = h; D = d; room = r; Stuff_(); Home.Paint(h != null ? h.w : 0, h != null ? h.f : 0); if (h == null) return; foreach (var s in h.L) { var p = Home.Read(s); if (p != null) { p.area = Mathf.Min(p.area, Count - 1); if (Visits.On && !Fits(p)) continue; /* NET-VISIT: of somebody else's house only what stands inside this room's walls */ All.Add(p); Show(p); } } Rest(); if (!Visits.On) /* NET-VISIT: nothing of a visited house goes into anybody's store */ NewSteps(h); /* NestStairs.cs */ int sold = h.shop ? Home.Away(h) : 0; if (sold > 0) Menus.Say(sold + (sold == 1 ? " thing was" : " things were") + " sold while you were away"); next = 25; }
        static bool Fits(Put p) { var r = Rect(p.area); return HouseWords.Within(p.x, p.z, p.y, r.x, r.y, r.z, r.w, Top(p.area)); } // NET-VISIT
        static void Stuff_() { if (own == null) { own = new Material(Mats.Get("SpireRoom")); own.SetFloat("_Leaf", 1); mark = new MaterialPropertyBlock(); } }
        public static void End() { WhelpOff(); if (On) Stop(); foreach (var p in All) if (p.g) UnityEngine.Object.Destroy(p.g); All.Clear(); room = null; H = null; D = null; Shader.SetGlobalVector("_SpireDecor", Vector4.zero); }
        static void Show(Put p) { if (!p.g) { p.g = new GameObject(Home.P[p.k].n); p.g.transform.SetParent(room, false); p.g.AddComponent<MeshFilter>(); var r = p.g.AddComponent<MeshRenderer>(); r.sharedMaterial = own; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } p.g.GetComponent<MeshFilter>().sharedMesh = Home.Shape(p.k, p.v); Set(p); }
        static void Set(Put p) { p.g.transform.localPosition = new Vector3(-p.x, Base(p.area) + p.y, p.z); p.g.transform.localRotation = Quaternion.Euler(0, -p.a * Mathf.Rad2Deg, 0); }
        // small things know what they stand on
        static void Rest() { foreach (var p in All) { p.on = null; if (Home.P[p.k].k == "t" && p.y > .05f) p.on = Under(p.x, p.z, p.area, p); } }
        static float Base(int area) { return D.High ? D.Rooms[area].y : area == 2 ? D.U : 0; } /// how many parts the house has: its floors, or living room, hall and gallery
        static int Count { get { return D != null && D.High ? D.Rooms.Length : 3; } }
        static string[] Parts { get { return D != null && D.High ? Array.ConvertAll(D.Rooms, l => l.n) : Areas; } }
        // left, right, front, back of an area, and how high it is
        static Vector4 Rect(int area) { if (D.High) { var r = D.Rooms[area].R; return new Vector4(r[0], r[1], r[2], r[3]); } return area == 0 ? new Vector4(D.IR[0], D.IR[1], D.IR[2], D.IR[3]) : area == 1 ? new Vector4(D.R[0], D.R[1], D.R[2], D.R[3]) : new Vector4(D.z1[0], D.z1[1], D.z1[2], D.z1[3]); }
        static float Top(int area) { return D.High ? D.Rooms[area].top : area == 0 ? D.IR[1] - D.IR[0] < 7 ? 2.9f : 3.2f : area == 1 ? D.U - .12f : 2.7f; }

        // ---- what others need to know: where one cannot walk, what shines, where one can sit ----
        /// out of the furniture of one floor of a house with several. k: the level of the way up; nothing stands on a landing
        public static Vector2 PushOn(Vector2 q, int k) { if (H == null || k < 0 || k >= D.lv.Length || D.lv[k].land > 0) return q; int floor = D.FloorOf(k); for (int n = 0; n < 2; n++) foreach (var p in All) { var o = Home.P[p.k]; if (p.area != floor || o.k != "f" && (o.k != "t" || p.y > .05f) || o.h < .12f) continue; q = Inside.Box(q, p.x, p.z, p.a, o.w, o.d); } return q; }
        public static Vector2 Push(Vector2 q, bool up) { if (D != null && D.High) return PushOn(q, up ? 1 : 0); if (H == null) return q; for (int n = 0; n < 2; n++) foreach (var p in All) { var o = Home.P[p.k]; if ((p.area == 2) != up || o.k != "f" && (o.k != "t" || p.y > .05f) || o.h < .12f) continue; q = Inside.Box(q, p.x, p.z, p.a, o.w, o.d); } return q; }
        public static int Lamps(Vector4[] P, Vector4[] C, int n) { if (H == null) return n; foreach (var p in All) { var l = Home.P[p.k].l; if (l == null || l.Length < 5 || n >= P.Length) continue; float c = Mathf.Cos(p.a), s = Mathf.Sin(p.a); Vector3 at = room.TransformPoint(new Vector3(-(p.x + c * l[0] + s * l[2]), Base(p.area) + p.y + l[1] + (Home.P[p.k].k == "h" ? Home.P[p.k].h : 0), p.z - s * l[0] + c * l[2])); P[n] = new Vector4(at.x, at.y, at.z, l[3] * 1.25f); C[n++] = l[4] > .5f ? new Vector4(.80f, .62f, .40f) : new Vector4(.85f, .50f, .24f); } return n; }
        public static void Spots(List<Spot> L)
        {
            if (H == null) return; foreach (var p in All)
            {
                var o = Home.P[p.k]; if (p.area == 2 && !D.High) continue; float c = Mathf.Cos(p.a), s = Mathf.Sin(p.a), up = D.High ? Base(p.area) : 0; var at = room.TransformPoint(new Vector3(-p.x, up, p.z)); string n = o.n;
                if (o.b > 0) { if (!Visits.On) /* NET-VISIT: a visitor is not offered somebody else's bed as his own */ L.Add(new Spot { p = at, r = o.w / 2 + .9f, quiet = true, say = "Rest in your own bed", go = () => { Game.I.hero.HealQuiet(9999); Menus.Say("You slept well"); Sfx.Play("heal", .6f); Quests.Do("rest", "home"); } }); continue; }
                int g = n == "Blackjack table" ? 0 : n == "Ember wheel table" ? 1 : n == "Wishing cabinet" ? 2 : n == "Wheel of fortune" ? 3 : -1; if (g >= 0) { L.Add(new Spot { p = at, r = o.d / 2 + 1.1f, quiet = true, say = Inside.GameSay[g], go = () => Menus.Table(g) }); continue; }
                if (o.q == null) continue; for (int i = 0; i + 2 < o.q.Length; i += 3) { var w = room.TransformPoint(new Vector3(-(p.x + c * o.q[i] + s * o.q[i + 1]), up, p.z - s * o.q[i] + c * o.q[i + 1])); var seat = new Folk.Seat { p = w, a = room.eulerAngles.y * Mathf.Deg2Rad - p.a - o.q[i + 2], h = o.h < .7f ? o.h : .5f }; L.Add(new Spot { p = w, r = .75f, quiet = true, say = "Sit down", go = () => { Folk.Sitting = seat; } }); }
            }
        }
        public static void Tick(float dt) { Thumbs(); Whelp(dt); /* NestPet.cs */ if (H == null || !H.shop || On) return; next -= dt; if (next > 0) return; next = UnityEngine.Random.Range(28f, 70f); var s = Home.Visit(H, new System.Random(Environment.TickCount)); if (s != null) { Bag.Tell(s); Sfx.Play("metal", .4f); H.t = Home.Now; Bag.Save(); } }

        /// how high it is over a place, in a house whose floors know it: under a slope less than in the middle
        static float Over(Put p) { var F = D.High ? D.Rooms[p.area].h : null; if (F == null || F.Length < 3) return 1e9f; var o = Home.P[p.k]; float c = Mathf.Cos(p.a), s = Mathf.Sin(p.a), low = 1e9f; for (int i = 0; i < 4; i++) { float u = (i % 2 == 0 ? -1 : 1) * o.w / 2, v = (i < 2 ? -1 : 1) * o.d / 2, x = p.x + u * c + v * s, z = p.z - u * s + v * c; for (int k = 0; k + 2 < F.Length; k += 3) low = Mathf.Min(low, F[k] + F[k + 1] * x + F[k + 2] * z); } return low; }
        static string Tall(Put p) { var o = Home.P[p.k]; return o.k == "r" || p.y + o.h <= Over(p) + (o.k == "h" ? .16f : .01f) ? "" : "That is too tall for this place"; }

        // ---- decorating ----
        public static bool On; static Put held, was; static int area; static float yaw = .6f, pitch = .95f, dist = 8.5f; static Vector3 mid; static bool fine, loose; static string why = ""; static readonly List<string[]> undo = new List<string[]>(); static Vector2 lastMouse;
        public static void Start() { if (H == null || On) return; WhelpOff(); On = true; held = null; area = Inside.Floor; undo.Clear(); var r = Rect(area); mid = new Vector3((r.x + r.y) / 2, 0, (r.z + r.w) / 2); dist = Mathf.Max(r.y - r.x, r.w - r.z) * 1.12f + 1; yaw = Mathf.PI + .5f; pitch = .92f; Menus.Open(Win.Nest); }
        public static void Stop() { if (!On) return; On = false; if (held != null) Away(); Keep(); Shader.SetGlobalVector("_SpireDecor", Vector4.zero); Bag.Save(); if (Inside.I) Inside.I.Again(); }
        static void Keep() { if (H == null) return; var o = new List<string>(); foreach (var p in All) if (p != held) o.Add(Home.Write(p)); H.L = o.ToArray(); }
        static void Mark() { Keep(); undo.Add((string[])H.L.Clone()); if (undo.Count > 40) undo.RemoveAt(0); }
        static void Back()
        {
            if (undo.Count == 0) { Menus.Say("Nothing to take back"); return; } if (held != null) Away(); var L = undo[undo.Count - 1]; undo.RemoveAt(undo.Count - 1); Lay(L);
        }
        // puts a plan into the room with what one owns: all goes into the store first
        static int Lay(string[] L) { foreach (var p in All) { Home.Store(p.k, 1); if (p.g) UnityEngine.Object.Destroy(p.g); } All.Clear(); int miss = 0; foreach (var s in L) { var p = Home.Read(s); if (p == null) continue; p.area = Mathf.Min(p.area, Count - 1); if (Home.Have(p.k) < 1) { miss++; continue; } Home.Store(p.k, -1); All.Add(p); Show(p); } Rest(); Keep(); return miss; }
        /// takes a piece into the hand, out of the store. Nothing is bought in the house: furniture is sold in one place of the city (Owen, 30 December)
        static void Take(int k)
        {
            var o = Home.P[k]; if (All.Count >= Home.Places) { Menus.Say("The house is full"); return; } if (held != null) Away(); if (Home.Have(k) < 1) { Menus.Say(SoldAt); return; } Home.Store(k, -1);
            Mark(); held = new Put { k = k, area = area, x = mid.x, z = mid.z, y = o.k == "w" || o.k == "c" ? o.y : 0, v = lastV }; All.Add(held); was = null; Show(held); Sfx.Play("tick", .5f);
        }
        public static int Try(string[] L) { return Lay(L); } public static string Check() { string o = ""; foreach (var p in All) { var w = Why(p); if (w != "") o += Home.P[p.k].n + ": " + w + "; "; } return o; }
        static int lastV;
        static void Lift(Put p) { Mark(); held = p; was = p.Copy(); foreach (var q in All) if (q.on == p) q.on = null; }
        static void Away() { if (held == null) return; Home.Store(held.k, 1); foreach (var q in All) if (q.on == held) { q.y = 0; q.on = null; Set(q); } if (held.g) UnityEngine.Object.Destroy(held.g); All.Remove(held); held = null; Paint(null, false); }
        static void Drop() { if (held == null) return; if (why != "") { Menus.Say(why); Sfx.Play("tick", .6f); return; } var o = Home.P[held.k]; if (o.k == "t") held.on = Under(held.x, held.z, held.area, held); Paint(held, false); int k = held.k; bool more = In_(6) && Home.Have(k) > 0; held = null; Keep(); Sfx.Play("step", .8f); if (more) Take(k); }
        static void Paint(Put p, bool bad) { if (p == null || !p.g) return; mark.SetVector("_Mark", bad ? new Vector4(1, .25f, .2f, .55f) : p == held ? new Vector4(.5f, 1, .8f, .22f) : Vector4.zero); p.g.GetComponent<Renderer>().SetPropertyBlock(mark); }

        // keys that only decorating knows. 0 turn left, 1 turn right, 2 colour, 3 into the store, 4 fine steps, 5 take back, 6 one more of the same, 7 anywhere
#if ENABLE_INPUT_SYSTEM
        static bool Key_(int i) { var k = Keyboard.current; if (k == null || In.Robot || In.Chat) return false; switch (i) { case 0: return k.rKey.wasPressedThisFrame && k.shiftKey.isPressed; case 1: return k.rKey.wasPressedThisFrame && !k.shiftKey.isPressed; case 2: return k.cKey.wasPressedThisFrame; case 3: return k.xKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame; case 4: return k.fKey.wasPressedThisFrame; case 5: return k.zKey.wasPressedThisFrame; case 7: return k.gKey.wasPressedThisFrame; } return false; }
        static bool In_(int i) { var k = Keyboard.current; if (k == null || In.Robot || In.Chat) return false; switch (i) { case 6: return k.shiftKey.isPressed; case 8: return k.qKey.isPressed; case 9: return k.eKey.isPressed; case 10: return k.leftArrowKey.isPressed || k.aKey.isPressed; case 11: return k.rightArrowKey.isPressed || k.dKey.isPressed; case 12: return k.upArrowKey.isPressed || k.wKey.isPressed; case 13: return k.downArrowKey.isPressed || k.sKey.isPressed; } return false; }
        static bool Right { get { return !In.Robot && !In.Chat && Mouse.current != null && Mouse.current.rightButton.isPressed; } }
#else
        static bool Key_(int i) { bool sh = Input.GetKey(KeyCode.LeftShift); switch (i) { case 0: return Input.GetKeyDown(KeyCode.R) && sh; case 1: return Input.GetKeyDown(KeyCode.R) && !sh; case 2: return Input.GetKeyDown(KeyCode.C); case 3: return Input.GetKeyDown(KeyCode.X); case 4: return Input.GetKeyDown(KeyCode.F); case 5: return Input.GetKeyDown(KeyCode.Z); case 7: return Input.GetKeyDown(KeyCode.G); } return false; }
        static bool In_(int i) { switch (i) { case 6: return Input.GetKey(KeyCode.LeftShift); case 8: return Input.GetKey(KeyCode.Q); case 9: return Input.GetKey(KeyCode.E); case 10: return Input.GetKey(KeyCode.LeftArrow); case 11: return Input.GetKey(KeyCode.RightArrow); case 12: return Input.GetKey(KeyCode.UpArrow); case 13: return Input.GetKey(KeyCode.DownArrow); } return false; }
        static bool Right { get { return Input.GetMouseButton(1); } }
#endif
        public static void Work(float dt)
        {
            if (!On) return; if (H == null || !room) { On = false; return; } Thumbs(); var m = MKeys.Mouse; var dm = m - lastMouse; lastMouse = m; if (Right) { yaw += dm.x * .006f; pitch = Mathf.Clamp(pitch + -dm.y * .005f, .35f, 1.45f); } if (In_(8)) yaw += dt * 1.8f; if (In_(9)) yaw -= dt * 1.8f;
            var go = new Vector2((In_(11) ? 1 : 0) - (In_(10) ? 1 : 0), (In_(12) ? 1 : 0) - (In_(13) ? 1 : 0)) * dt * 5; if (go != Vector2.zero) { float s = Mathf.Sin(yaw), c = Mathf.Cos(yaw); var r = Rect(area); mid.x = Mathf.Clamp(mid.x - (go.x * c + go.y * s), r.x, r.y); mid.z = Mathf.Clamp(mid.z + (go.y * c - go.x * s), r.z, r.w); }
            bool ui = Mx.Over(Mx.W - 470, 0, 470, Mx.H) || Mx.Over(0, Mx.H - 120, Mx.W, 120) || Mx.Over(0, 0, Mx.W, 90); if (!ui && MKeys.Wheel != 0) { if (held != null && (Home.P[held.k].k == "w" || Home.P[held.k].k == "c")) held.y = Mathf.Clamp(held.y + MKeys.Wheel * .1f, .1f, Top(held.area) - Home.P[held.k].h); else dist = Mathf.Clamp(dist - MKeys.Wheel * .8f, 3, 16); }
            if (Key_(4)) fine = !fine; if (Key_(7)) loose = !loose; if (Key_(5)) Back(); if (held != null) { float step = (fine ? 15 : 45) * Mathf.Deg2Rad; if (Key_(1)) held.a += step; if (Key_(0)) held.a -= step; if (Key_(2)) Colour(); if (Key_(3)) { Away(); return; } }
            else if (!ui && Pick() != null) { if (Key_(2)) { var p = Pick(); Mark(); p.v = (p.v + 1) % 8; lastV = p.v; Show(p); Keep(); } else if (Key_(3)) { Lift(Pick()); Away(); Keep(); } }
            if (held != null) { if (!ui) Follow(); why = loose ? Tall(held) : Why(held); Set(held); Paint(held, why != ""); foreach (var q in All) if (q.on == held) { q.on = null; } }
            if (MKeys.Click && !ui && age > .3f) { if (held != null) Drop(); else { var p = Pick(); if (p != null) Lift(p); } } age += dt;
        }
        static float age; static void Colour() { held.v = (held.v + 1) % 8; lastV = held.v; Show(held); }

        // the eye over the room
        public static bool Eye(Camera C, float dt)
        {
            if (!On || !room) return false; float b = Base(area), s = Mathf.Sin(yaw), c = Mathf.Cos(yaw); var at = new Vector3(-mid.x, b + .6f, mid.z); var dir = new Vector3(-s * Mathf.Cos(pitch), Mathf.Sin(pitch), c * Mathf.Cos(pitch)); Vector3 e = room.TransformPoint(at + dir * dist), l = room.TransformPoint(at); C.fieldOfView = 46; C.transform.position = e; C.transform.rotation = Quaternion.LookRotation(l - e); Cam.Eye = e; Cam.Look = C.transform.forward;
            var r = Rect(area); Shader.SetGlobalMatrix("_SpireRoomM", room.worldToLocalMatrix); Shader.SetGlobalVector("_SpireDecor", new Vector4(-r.y, -r.x, r.z, r.w)); Shader.SetGlobalVector("_SpireDecorY", new Vector4(b, b + Top(area) - .3f, 1, 0)); return true;
        }
        static Ray Look() { var r = Cam.C.ScreenPointToRay(MKeys.Mouse); return new Ray(room.InverseTransformPoint(r.origin), room.InverseTransformDirection(r.direction)); }
        static bool Plane(Ray r, float y, out float x, out float z) { x = z = 0; if (Mathf.Abs(r.direction.y) < 1e-4f) return false; float t = (y - r.origin.y) / r.direction.y; if (t < 0) return false; var p = r.origin + r.direction * t; x = -p.x; z = p.z; return true; }
        static Put Under(float x, float z, int area, Put not) { Put best = null; foreach (var p in All) { var o = Home.P[p.k]; if (p == not || p.area != area || o.s <= 0) continue; float dx = x - p.x, dz = z - p.z, c = Mathf.Cos(p.a), s = Mathf.Sin(p.a); if (Mathf.Abs(dx * c - dz * s) < o.w / 2 && Mathf.Abs(dx * s + dz * c) < o.d / 2) best = p; } return best; }
        static Put Pick()
        {
            var r = Look(); Put best = null; float bt = 1e9f; foreach (var p in All)
            {
                if (p == held) continue; var o = Home.P[p.k]; if (p.area != area) continue; float c = Mathf.Cos(p.a), s = Mathf.Sin(p.a); Vector3 q = r.origin - new Vector3(-p.x, Base(p.area) + p.y, p.z), d = r.direction; float ox = -q.x, oz = q.z, dx = -d.x, dz = d.z; Vector3 O = new Vector3(ox * c - oz * s, q.y, ox * s + oz * c), V = new Vector3(dx * c - dz * s, d.y, dx * s + dz * c); float t0 = 0, t1 = 1e9f; float[] lo = { -o.w / 2, 0, -o.d / 2 }, hi = { o.w / 2, Mathf.Max(o.h, .05f), o.d / 2 }; bool hit = true;
                for (int i = 0; i < 3 && hit; i++) { if (Mathf.Abs(V[i]) < 1e-6f) { if (O[i] < lo[i] || O[i] > hi[i]) hit = false; continue; } float a = (lo[i] - O[i]) / V[i], b = (hi[i] - O[i]) / V[i]; if (a > b) { var w = a; a = b; b = w; } t0 = Mathf.Max(t0, a); t1 = Mathf.Min(t1, b); if (t0 > t1) hit = false; } if (!hit) continue; float score = t0 + (o.k == "r" ? .4f : 0); if (score < bt) { bt = score; best = p; }
            }
            return best;
        }
        static readonly float[] WallA = { 0, -Mathf.PI / 2, Mathf.PI, Mathf.PI / 2 };
        // the piece in the hand goes where the mouse points
        static void Follow()
        {
            var o = Home.P[held.k]; var r = Look(); held.area = area; var R = Rect(area); float b = Base(area), g = fine ? .05f : .25f, x, z; Func<float, float> snap = v => Mathf.Round(v / g) * g;
            if (o.k == "w" || o.k == "c")
            {
                if (D.High && D.Rooms[area].w != null && D.Rooms[area].w.Length > 3) { Hang(o, r, b, g); return; }
                // the wall that is seen through the mouse: the one behind the room
                float bt = -1; for (int i = 0; i < 4; i++) { if (D.High && (D.Rooms[area].walls >> i & 1) == 0) continue; bool ax = i % 2 == 1; float w = i == 0 ? R.z : i == 1 ? R.y : i == 2 ? R.w : R.x, oo = ax ? -r.origin.x : r.origin.z, dd = ax ? -r.direction.x : r.direction.z; if (Mathf.Abs(dd) < 1e-4f) continue; float t = (w - oo) / dd; if (t < 0) continue; var p = r.origin + r.direction * t; float u = ax ? p.z : -p.x, lo = ax ? R.z : R.x, hi = ax ? R.w : R.y; bool face = i == 0 || i == 3 ? dd < 0 : dd > 0; if (!face || u < lo - .3f || u > hi + .3f || p.y < b - 1 || p.y > b + Top(area) + 1) continue; if (t > bt) { bt = t; held.wall = i; held.a = WallA[i]; u = Mathf.Clamp(snap(u), lo + o.w / 2, hi - o.w / 2); float n = o.d / 2 + .01f; held.x = i == 1 ? R.y - n : i == 3 ? R.x + n : u; held.z = i == 0 ? R.z + n : i == 2 ? R.w - n : u; held.y = Mathf.Clamp(Mathf.Round((p.y - b - o.h / 2) / .05f) * .05f, .1f, Mathf.Max(.1f, Top(area) - o.h - .05f)); } } return;
            }
            held.wall = -1; Put on = null; if (o.k == "t") { float best = 1e9f; foreach (var p in All) { var q = Home.P[p.k]; if (p == held || p.area != area || q.s <= 0) continue; if (Plane(r, b + p.y + q.s, out x, out z) && Under(x, z, area, held) == p) { float d = (new Vector3(-x, b + p.y + q.s, z) - r.origin).magnitude; if (d < best) { best = d; on = p; } } } }
            float y = on != null ? on.y + Home.P[on.k].s : o.k == "h" ? Top(area) - o.h : 0; if (!Plane(r, b + (o.k == "h" ? 0 : y), out x, out z)) return; if (on != null) g = .05f; float ca = Mathf.Abs(Mathf.Cos(held.a)), sa = Mathf.Abs(Mathf.Sin(held.a)), hw = ca * o.w / 2 + sa * o.d / 2, hd = sa * o.w / 2 + ca * o.d / 2; held.x = Mathf.Clamp(snap(x), R.x + hw, Mathf.Max(R.x + hw, R.y - hw)); held.z = Mathf.Clamp(snap(z), R.z + hd, Mathf.Max(R.z + hd, R.w - hd)); held.y = y; if (o.k == "h" && D.High) { float free = Over(held); if (free < 1e8f) held.y = Mathf.Max(.1f, Mathf.Min(Top(area), free + .15f) - o.h); }
        }
        // walls that go round, in a house that says where they are: LevelD.w, pieces from one point to the next, the room on their left. What is wider than its piece hangs a little before it
        static void Hang(PieceD o, Ray r, float b, float g)
        {
            var W = D.Rooms[area].w; float best = -1; for (int i = 0; i + 3 < W.Length; i += 4)
            {
                float dx = W[i + 2] - W[i], dz = W[i + 3] - W[i + 1], L = Mathf.Sqrt(dx * dx + dz * dz); if (L < .1f || o.w > L + .9f) continue; dx /= L; dz /= L; float nx = -dz, nz = dx, down = -r.direction.x * nx + r.direction.z * nz; if (down > -1e-4f) continue;
                float t = ((W[i] + r.origin.x) * nx + (W[i + 1] - r.origin.z) * nz) / down; if (t < 0 || t <= best) continue; var p = r.origin + r.direction * t; float u = (-p.x - W[i]) * dx + (p.z - W[i + 1]) * dz; if (u < -.05f || u > L + .05f || p.y < b - 1 || p.y > b + Top(area) + 1) continue;
                best = t; u = o.w >= L ? L / 2 : Mathf.Clamp(Mathf.Round(u / g) * g, o.w / 2, L - o.w / 2); float n = o.d / 2 + .01f + Mathf.Max(0, o.w - L) * .2f; held.wall = 0; held.a = Mathf.Atan2(nx, nz); held.x = W[i] + dx * u + nx * n; held.z = W[i + 1] + dz * u + nz * n; held.y = Mathf.Clamp(Mathf.Round((p.y - b - o.h / 2) / .05f) * .05f, .1f, Mathf.Max(.1f, Top(area) - o.h - .05f));
            }
        }
        static bool Cross(float ax, float az, float aa, float aw, float ad, float bx, float bz, float ba, float bw, float bd)
        {
            float[] A = { aa, aa + Mathf.PI / 2, ba, ba + Mathf.PI / 2 }; foreach (float t in A) { float ux = Mathf.Cos(t), uz = -Mathf.Sin(t); Func<float, float, float, float> ext = (a, w, d) => Mathf.Abs(Mathf.Cos(a) * ux - Mathf.Sin(a) * uz) * w / 2 + Mathf.Abs(Mathf.Sin(a) * ux + Mathf.Cos(a) * uz) * d / 2; if (Mathf.Abs((ax - bx) * ux + (az - bz) * uz) > ext(aa, aw, ad) + ext(ba, bw, bd) - .02f) return false; } return true;
        }
        static string Why(Put p)
        {
            var o = Home.P[p.k]; if (o.k == "r") return ""; var tall = Tall(p); if (tall != "") return tall; bool low = o.k == "f" || o.k == "t" && p.y < .05f; if (low && D.High)
            {
                var F = D.Rooms[p.area]; if (F.f != null) for (int i = 0; i + 4 < F.f.Length; i += 5) if (Cross(p.x, p.z, p.a, o.w, o.d, F.f[i], F.f[i + 1], F.f[i + 2], F.f[i + 3], F.f[i + 4])) return p.area == 0 && i == 0 ? "The door must stay free" : p.area == 0 && i == 5 ? "That is too close to the fire" : "The stairs must stay free";
                if (F.B != null) for (int i = 0; i + 4 < F.B.Length; i += 5) if (Cross(p.x, p.z, p.a, o.w, o.d, F.B[i], F.B[i + 1], F.B[i + 2], F.B[i + 3], F.B[i + 4])) return "Something stands there already";
            }
            else if (low)
            {
                if (p.area == 0 && Cross(p.x, p.z, p.a, o.w, o.d, D.IR[1] - D.IR[0] < 7 ? -1.6f : 0, D.IR[2] + .55f, 0, 1.3f, 1.1f)) return "The door must stay free"; if (p.area == 0 && Cross(p.x, p.z, p.a, o.w, o.d, D.hearth[0] + Mathf.Sin(D.hearth[4]) * .3f, D.hearth[2] + Mathf.Cos(D.hearth[4]) * .3f, D.hearth[4], D.hearth[3], 1)) return "That is too close to the fire";
                if (p.area == 1) { if (Cross(p.x, p.z, p.a, o.w, o.d, D.door[0], D.door[1] + .7f, 0, 1.4f, 1.5f)) return "The door must stay free"; if (Cross(p.x, p.z, p.a, o.w, o.d, D.IR[1] - D.IR[0] < 7 ? -1.6f : 0, D.R[3] - .5f, 0, 1.3f, 1.1f)) return "The way into the room must stay free"; if (Cross(p.x, p.z, p.a, o.w, o.d, D.sb[0], D.sb[1], D.sb[2], D.sb[3], D.sb[4]) || Cross(p.x, p.z, p.a, o.w, o.d, D.st[0] - D.st[2] * .5f, D.st[1] - D.st[3] * .5f, 0, .9f, .9f)) return "The stairs must stay free"; for (int i = 0; i + 4 < D.B.Length; i += 5) if (Cross(p.x, p.z, p.a, o.w, o.d, D.B[i], D.B[i + 1], D.B[i + 2], D.B[i + 3], D.B[i + 4])) return "Something stands there already"; }
                if (p.area == 2 && Cross(p.x, p.z, p.a, o.w, o.d, D.st[0] + D.st[2] * (D.st[4] + .5f), D.st[1], 0, 1.2f, 1.4f)) return "The stairs must stay free";
            }
            foreach (var q in All) { if (q == p || q.area != p.area || q.on == p) continue; var u = Home.P[q.k]; if (u.k == "r" || p.y >= q.y + u.h - .02f || q.y >= p.y + o.h - .02f) continue; if (o.k == "t" && u.s > 0 && Mathf.Abs(p.y - (q.y + u.s)) < .05f) continue; if (Cross(p.x, p.z, p.a, o.w, o.d, q.x, q.z, q.a, u.w, u.d)) return "Something stands there already"; } return "";
        }
        // small pictures of the pieces: one each frame
        static readonly Dictionary<int, RenderTexture> pics = new Dictionary<int, RenderTexture>(); static readonly Queue<int> wish = new Queue<int>(); static Camera eye;
        /// the picture of a piece, for the counter that sells it (MenusTown.cs). It is there a moment later
        public static Texture Picture(int k) { return Home.P != null && k >= 0 && k < Home.P.Length ? Pic(k) : null; }
        // Juno: each little picture is about 1.1 MB on the card (176 x 176, four samples, with depth) and all 177 stayed until the game was closed. Now the 64 used last stay;
        // the oldest goes, never one drawn within the last 30 pictures. One that went is painted again when it is asked for, as it was painted the first time.
        public static readonly Hold Pics = new Hold("furniture pictures", 64, 30) { Pieces = true }; static string[] keys = new string[0]; static int trimmed = -1;
        static string Key(int k) { if (k >= keys.Length) { int was = keys.Length; Array.Resize(ref keys, k + 64); for (int i = was; i < keys.Length; i++) keys[i] = i.ToString(); } return keys[k]; }
        static void Away(RenderTexture t) { if (!t) return; t.Release(); UnityEngine.Object.Destroy(t); }
        static void Trim() { trimmed = Time.frameCount; foreach (var s in Pics.Over(trimmed)) { int k = int.Parse(s); RenderTexture o; if (pics.TryGetValue(k, out o)) Away(o); pics.Remove(k); Pics.Gone(s); } }
        static Texture Pic(int k) { if (Time.frameCount != trimmed) Trim(); RenderTexture t; if (pics.TryGetValue(k, out t) && t && t.IsCreated()) { Pics.Use(Key(k), 1, trimmed); return t; } if (!wish.Contains(k)) wish.Enqueue(k); return null; }
        static void Thumbs()
        {
            if (wish.Count == 0) return; Stuff_(); int k = wish.Dequeue(); var o = Home.P[k]; if (!eye) { eye = new GameObject("Furniture pictures").AddComponent<Camera>(); eye.enabled = false; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0, 0, 0, 0); eye.cullingMask = 1 << 31; eye.fieldOfView = 24; eye.allowHDR = false; eye.nearClipPlane = .05f; eye.farClipPlane = 40; } var rt = new RenderTexture(176, 176, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; { RenderTexture before; if (pics.TryGetValue(k, out before) && before != rt) Away(before); } /* Juno: one that the card lost was left lying */ pics[k] = rt; Pics.Use(Key(k), 1, Time.frameCount);
            var g = new GameObject("piece") { layer = 31 }; g.transform.position = new Vector3(0, -900, 0); g.AddComponent<MeshFilter>().sharedMesh = Home.Shape(k, 0); g.AddComponent<MeshRenderer>().sharedMaterial = own; float s = Mathf.Sqrt(o.w * o.w + o.h * o.h + o.d * o.d) * .5f; var at = g.transform.position + Vector3.up * o.h / 2; var dir = new Vector3(-.55f, .42f, 1).normalized; if (o.k == "r") dir = new Vector3(-.3f, 1.2f, .7f).normalized; eye.transform.position = at + dir * (s / Mathf.Tan(12 * Mathf.Deg2Rad) * 1.02f); eye.transform.LookAt(at); eye.targetTexture = rt; eye.Render(); eye.targetTexture = null; UnityEngine.Object.DestroyImmediate(g);
        }
    }
}
