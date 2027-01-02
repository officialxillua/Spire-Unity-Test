// A thin glowing line over the ground that leads to the next step of the quest one tracks (Owen, 1 January: "press a button and have that quest line show a thin glowing line to show you where to go for your next quest").
// R switches it on and off (F5 for the Warlock, who has his pets on R). Violet for the campaign, gold for everything else. It goes off by itself when one has arrived.
// The way is looked for on a net of 3 metres (A*), a little in every picture, so that nothing stutters: round walls and houses, over bridges, and through water only when there is no other way. By Jerry Jr
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus { /* what the tracker shows just now */ public static Quest Tracked { get { return Game.I != null && Game.I.hero != null && On ? HudQuest : null; } } /* a window lies over the picture of the game */ public static bool Covers { get { return win != Win.None && win != Win.Emotes && win != Win.Arrange; } } }

    public class GuideLine : MonoBehaviour
    {
        static GuideLine I; public static bool On { get; private set; } static bool broken; static float shown, slow, moan; static string quest = "", part = ""; static Vector3 to, sought; static Color tone = Cine.Violet;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { On = broken = false; shown = slow = moan = 0; quest = part = ""; way.Clear(); busy = false; code = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode || !Game.I) return; var g = new GameObject("Guide line"); DontDestroyOnLoad(g); I = g.AddComponent<GuideLine>(); }
        static int code, codeFor = -1; static bool Lock_ { get { return Bag.Class == WarlockWays.Cls; } }
        public static string Key { get { return Lock_ ? "F5" : "R"; } }
        static bool Pressed { get { int w = Lock_ ? 1 : 0; if (w != codeFor) { codeFor = w; code = In.KeyOf(Key); } return code != 0 && !Boxes.Uses(code) && In.Code(code); } }
        static bool Outdoors { get { return Game.Now == Mode.City && Isle.I && !Inside.On && !Cave.On && !Inn.In && !Duel.On && !Loading.On; } }

        // ---- where to ----
        static bool Goal(out Vector3 at, out string id)
        {
            at = Vector3.zero; id = ""; var q = Menus.Tracked; if (q == null || q.on != 1) return false; for (int i = 0; i < q.goals.Length; i++) { var g = q.goals[i]; if (q.have[i] >= g.n || g.x == 0 && g.z == 0 || q.id != QuestNext.Id && !Quests.Due(q, i)) continue; var p = QuestStar.At(g); at = new Vector3(p.x, 0, p.y); id = q.id + "/" + q.part + "/" + i; tone = Cine.Main(q) ? Cine.Glow : new Color(1, .74f, .30f); return true; } return false;
        }
        public static void Switch(bool on) { On = on; slow = 0; if (on) { way.Clear(); busy = false; part = ""; } }
        void Update()
        {
            if (broken || Game.I == null || Game.Building || Game.I.hero == null || !Menus.On) return; try { Step(Mathf.Min(.1f, Time.unscaledDeltaTime)); } catch (Exception e) { broken = true; On = false; Debug.LogException(e); }
        }
        public static void Toggle()
        {
            Vector3 a; string b; if (On) { Switch(false); Sfx.Play("tick", .5f, .8f); }
            else if (!Outdoors) Hud.Note("Go outside first. Then the line shows you the way", 2.4f); else if (!Goal(out a, out b)) { var q = Menus.Tracked; Hud.Note(q == null ? "You track no quest. Choose one in your journal (" + MKeys.Names[(int)MKey.Quests] + ")" : q.on == 2 ? "You have to decide first, in your journal (" + MKeys.Names[(int)MKey.Quests] + ")" : "This step has no place. Look at the list on the right", 2.8f); } else { Switch(true); Sfx.Play("tick", .6f, 1.3f); }
        }
        /// the button on the quest in the corner (MenusHud.cs, Tracker): only while the pointer is free (Ctrl) and lies on it
        public static void Button(float x, float y, float w, float h)
        {
            if (!In.Loose || Menus.Busy || !Mx.Over(x - 6, y - 6, w + 20, Mathf.Max(70, h) + 12)) return; string s = On ? "Hide the way" : "Show the way"; float bw = Mx.Wide(s, 18, Mx.Bold) + Mx.CapW(Key, 24) + 44, bx = x + w - bw + 8, by = y; bool o = Mx.Over(bx, by, bw, 40);
            Mx.Card(bx, by, bw, 40, o ? new Color(.30f, .20f, .56f, .98f) : new Color(.13f, .10f, .28f, .97f)); Mx.CardRim(bx, by, bw, 40, Mx.Of(Cine.Violet, o ? 1 : .6f)); Mx.KeyCap(bx + 12, by + 8, Key, 24); Mx.Text(bx + 22 + Mx.CapW(Key, 24), by, bw, 40, s, 18, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (o && Mx.Click) { Mx.TakeClick(); Game.Next = Toggle; }
        }
        static void Step(float dt)
        {
            if (Pressed && !Hud.Open && !Menus.Busy && !Cine.On && Game.Now == Mode.City) Toggle();
            bool can = On && Outdoors && !Cine.On; if (can && (slow -= dt) <= 0)
            {
                slow = .4f; Vector3 a; string b; if (!Goal(out a, out b)) { can = false; way.Clear(); } else
                {
                    var P = Game.I.hero.pos; float d = Flat(P - a); if (b == part && d < 5) { if (b != "" && way.Count > 0) { Hud.Note("You are there", 1.6f); Switch(false); } return; } bool other = b != part || Flat(a - to) > 6; if (other && !busy || way.Count > 0 && !busy && Off(P) > 11) { part = b; to = a; Seek(P, a); }
                }
            }
            if (busy) Search(2.2f); shown = Mathf.MoveTowards(shown, can && way.Count > 1 ? 1 : 0, dt * 2.5f); if (shown > 0 && Outdoors && !Cine.On) Draw(); if (!On && shown <= 0) way.Clear();
        }
        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }

        // ---- the way: a search that goes on a little in every picture ----
        const float Net = 3; const int Most = 150000; static readonly Dictionary<long, float> cost = new Dictionary<long, float>(); static readonly Dictionary<long, long> from = new Dictionary<long, long>(); static readonly Dictionary<long, bool> open_ = new Dictionary<long, bool>(); static readonly List<long> heapK = new List<long>(); static readonly List<float> heapV = new List<float>(); static bool busy; static long goal, bestK; static float bestD; static Vector3 start; static readonly List<Vector3> way = new List<Vector3>();
        static long K(int x, int z) { return ((long)(x + 100000) << 20) | (uint)(z + 100000); } static int X(long k) { return (int)(k >> 20) - 100000; } static int Z(long k) { return (int)(k & 0xFFFFF) - 100000; }
        static int C(float v) { return Mathf.RoundToInt(v / Net); }
        static float High(float x, float z) { return Isle.Outside(new Vector3(x, 0, z)) ? Isle.I.Floor(x, z) : 0; }
        static bool Free(float x, float z) { var p = new Vector3(x, High(x, z), z); var q = p; Game.I.Keep(ref q); return Flat(q - p) < .28f; }
        static bool Cell(long k) { bool v; if (open_.TryGetValue(k, out v)) return v; float x = X(k) * Net, z = Z(k) * Net; v = Free(x, z); return open_[k] = v; }
        static void Seek(Vector3 a, Vector3 b)
        {
            cost.Clear(); from.Clear(); open_.Clear(); heapK.Clear(); heapV.Clear(); start = a; sought = b; goal = K(C(b.x), C(b.z)); int cx = C(a.x), cz = C(a.z); bool any = false; for (int r = 0; r < 4 && !any; r++) for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++) { if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != r) continue; long k = K(cx + i, cz + j); if (!Cell(k)) continue; any = true; cost[k] = r * Net; Push(k, r * Net + Guess(k)); } bestD = 1e9f; bestK = 0; busy = any; if (!any) Straight();
        }
        static float Guess(long k) { float x = Mathf.Abs(X(k) - X(goal)), z = Mathf.Abs(Z(k) - Z(goal)); return (Mathf.Max(x, z) + .414f * Mathf.Min(x, z)) * Net * 1.12f; }
        static void Push(long k, float v) { heapK.Add(k); heapV.Add(v); int i = heapK.Count - 1; while (i > 0) { int u = (i - 1) / 2; if (heapV[u] <= heapV[i]) break; Swap(i, u); i = u; } }
        static void Swap(int a, int b) { var k = heapK[a]; heapK[a] = heapK[b]; heapK[b] = k; var v = heapV[a]; heapV[a] = heapV[b]; heapV[b] = v; }
        static long Pop() { var k = heapK[0]; int n = heapK.Count - 1; Swap(0, n); heapK.RemoveAt(n); heapV.RemoveAt(n); int i = 0; while (true) { int a = i * 2 + 1, m = i; if (a < n && heapV[a] < heapV[m]) m = a; if (a + 1 < n && heapV[a + 1] < heapV[m]) m = a + 1; if (m == i) break; Swap(i, m); i = m; } return k; }
        static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch(); static readonly HashSet<long> shut = new HashSet<long>();
        static void Search(float ms)
        {
            if (cost.Count < 40) shut.Clear(); watch.Restart(); int n = 0; while (heapK.Count > 0)
            {
                if ((++n & 15) == 0 && watch.Elapsed.TotalMilliseconds > ms) return; var k = Pop(); if (!shut.Add(k)) continue; float g = Guess(k); if (g < bestD) { bestD = g; bestK = k; } if (k == goal || g < Net * 1.2f || cost.Count > Most) break; int x = X(k), z = Z(k); float c = cost[k], hy = High(x * Net, z * Net);
                for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++)
                    {
                        if (i == 0 && j == 0) continue; long m = K(x + i, z + j); if (shut.Contains(m) || !Cell(m)) continue; float mx = (x + i * .5f) * Net, mz = (z + j * .5f) * Net; if (!Free(mx, mz)) continue; float len = i != 0 && j != 0 ? Net * 1.414f : Net, h = High((x + i) * Net, (z + j) * Net), up = Mathf.Abs(h - hy); if (up > 4.5f) continue; float w = len * (1 + up * .5f) * (h < -1.1f ? 5 : 1), o, v = c + w; if (cost.TryGetValue(m, out o) && o <= v) continue; cost[m] = v; from[m] = k; Push(m, v + Guess(m));
                    }
            }
            busy = false; Found();
        }
        static void Straight() { way.Clear(); way.Add(start); way.Add(sought); Fine(); }
        static void Found()
        {
            if (bestK == 0) { Straight(); return; } var L = new List<Vector3>(); long k = bestK, f; while (true) { L.Add(new Vector3(X(k) * Net, 0, Z(k) * Net)); if (!from.TryGetValue(k, out f) || L.Count > 4000) break; k = f; } L.Add(start); L.Reverse(); if (bestD < 14) L.Add(sought);
            // corners that nobody needs are left out
            way.Clear(); int i = 0; way.Add(L[0]); while (i < L.Count - 1) { int j = Mathf.Min(L.Count - 1, i + 14); while (j > i + 1 && !Sees(L[i], L[j])) j--; way.Add(L[j]); i = j; } Fine();
        }
        static bool Sees(Vector3 a, Vector3 b) { float d = Flat(b - a); int n = Mathf.CeilToInt(d / 1.2f); float was = High(a.x, a.z); for (int i = 1; i < n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); float h = High(p.x, p.z); if (h < -1.1f || Mathf.Abs(h - was) > 1.3f || !Free(p.x, p.z)) return false; was = h; } return true; }
        // round corners, and a point about every 1.3 metres that lies on the ground
        static void Fine()
        {
            var L = new List<Vector3>(way); for (int r = 0; r < 2 && L.Count > 2; r++) { var M = new List<Vector3> { L[0] }; for (int i = 0; i + 1 < L.Count; i++) { float d = Flat(L[i + 1] - L[i]), u = Mathf.Min(.3f, 2.4f / Mathf.Max(.1f, d)); if (i > 0) M.Add(Vector3.Lerp(L[i], L[i + 1], u)); if (i + 2 < L.Count) M.Add(Vector3.Lerp(L[i], L[i + 1], 1 - u)); } M.Add(L[L.Count - 1]); L = M; }
            way.Clear(); for (int i = 0; i + 1 < L.Count; i++) { int n = Mathf.Max(1, Mathf.CeilToInt(Flat(L[i + 1] - L[i]) / 1.3f)); for (int j = 0; j < n; j++) { var p = Vector3.Lerp(L[i], L[i + 1], j / (float)n); p.y = Mathf.Max(High(p.x, p.z), -1.5f); way.Add(p); } } { var p = L[L.Count - 1]; p.y = Mathf.Max(High(p.x, p.z), -1.5f); way.Add(p); } near = 0;
        }

        // ---- what one sees ----
        static int near; static float Off(Vector3 P) { float b = 1e9f; for (int i = Mathf.Max(0, near - 30); i < way.Count && i < near + 120; i++) { float d = Flat(way[i] - P); if (d < b) b = d; } return b; }
        static void Draw()
        {
            var P = Game.I.hero.pos; float b = 1e9f; int at = near; for (int i = Mathf.Max(0, near - 30); i < way.Count && i < near + 120; i++) { float d = Flat(way[i] - P); if (d < b) { b = d; at = i; } } near = at; var eye = Cam.C.transform.position; float T = Time.time; var core = Color.Lerp(tone, Color.white, .15f); const int Long = 44;
            for (int i = at; i + 1 < way.Count && i < at + Long; i++)
            {
                float u = (i - at) / (float)Long, fade = shown * Mathf.Clamp01((i - at - .2f) / 2.5f) * (1 - u * u), run = Mathf.Repeat(i * .085f - T * .9f, 1), pulse = .16f + .30f * Mathf.Pow(run, 6); /* quiet: "make the tracker be less noticeable" (Owen) */ var p = way[i] + Vector3.up * .13f; var q = way[i + 1] + Vector3.up * .13f; float far = Mathf.Max(1, (p - eye).magnitude / 16); float a = Mathf.Min(1, fade * pulse); Fx.Strip(p, q, .09f * far, .09f * far, tone, a * .30f, a * .30f); Fx.Strip(p, q, .018f * far, .018f * far, core, a, a);
            }
            if (way.Count > 0 && way.Count - at < Long) { var e = way[way.Count - 1]; float s = .8f + .2f * Mathf.Sin(T * 3); Fx.Dot(e + Vector3.up * (1.1f + .15f * Mathf.Sin(T * 2)), .34f * s, tone, .28f * shown); Fx.Star(e + Vector3.up * (1.1f + .15f * Mathf.Sin(T * 2)), .4f * s, T * .6f, core, .28f * shown); }
        }

#if UNITY_EDITOR
        // ---- pictures and times of some ways: menu Spire > Try the guide line ----
        const string Flag = "Temp/spire-guide", Dir = "Self-test/guide";
        [UnityEditor.MenuItem("Spire/Try the guide line", priority = 36)] static void Run_() { if (Application.isPlaying) return; System.IO.File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        System.Collections.IEnumerator Start()
        {
            if (!System.IO.File.Exists(Flag)) yield break; System.IO.File.Delete(Flag); System.IO.Directory.CreateDirectory(Dir); System.IO.File.WriteAllText(Dir + "/report.txt", ""); Action<string> log = s => System.IO.File.AppendAllText(Dir + "/report.txt", s + "\n"); int errors = 0; Application.LogCallback hear = (s, k, t) => { if (t == LogType.Exception || t == LogType.Error) { errors++; if (errors < 9) log("ERROR " + s + "\n" + k); } }; Application.logMessageReceived += hear; Application.runInBackground = true; In.Robot = true; var G = Game.I; while (Game.Building) yield return null; G.Choose(0, true); G.ToCity(true); for (int i = 0; i < 150; i++) yield return null; Menus.Force = true; Cam.Dist = 7;
            var names = new[] { "city", "gate", "wood", "stair", "lake", "mill" }; var A = new[] { new Vector3(6, 0, 8), new Vector3(-20, 0, 10), new Vector3(0, 0, -150), new Vector3(0, 0, -560), new Vector3(0, 0, -900), new Vector3(0, 0, -95) }; var B_ = new[] { new Vector3(16.5f, 0, -19), new Vector3(7, 0, -206), new Vector3(-70, 0, -408), new Vector3(34, 0, -636), new Vector3(222, 0, -1220), new Vector3(-291, 0, 36) };
            for (int i = 0; i < names.Length; i++)
            {
                G.hero.pos = A[i]; G.Keep(ref G.hero.pos); for (int k = 0; k < 40; k++) yield return null; On = true; slow = 99; way.Clear(); float t0 = Time.unscaledTime; int pics = 0; float worst = 0; Seek(G.hero.pos, B_[i]); while (busy) { pics++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; } float len = 0; for (int k = 1; k < way.Count; k++) len += Flat(way[k] - way[k - 1]); int wet = 0, hit = 0; foreach (var p in way) { if (p.y < -1.1f) wet++; if (!Free(p.x, p.z)) hit++; } log(names[i] + ": " + (Time.unscaledTime - t0).ToString("0.00") + " s, " + cost.Count + " places, way " + len.ToString("0") + " m, straight " + Flat(B_[i] - A[i]).ToString("0") + " m, in water " + wet + ", against something " + hit + ", ends " + bestD.ToString("0") + " m off, longest picture " + (worst * 1000).ToString("0") + " ms");
                shown = 1; var w = way.Count > 12 ? way[12] - way[0] : Vector3.forward; Cam.Yaw = Mathf.Atan2(w.x, w.z); Cam.Pitch = .32f; for (int k = 0; k < 40; k++) { slow = 99; yield return null; } yield return new WaitForEndOfFrame(); var s = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/" + names[i] + ".jpg", s.EncodeToJPG(86)); Destroy(s); yield return null;
            }
            // the button on the quest: the pointer is laid on it, and then it clicks
            Switch(false); G.hero.pos = new Vector3(6, 0, 8); In.Loose = true; for (int k = 0; k < 60; k++) yield return null; MKeys.RMouse = new Vector2(Screen.width - 110 * Mx.Scale, Screen.height - 292 * Mx.Scale); for (int k = 0; k < 6; k++) yield return null; yield return new WaitForEndOfFrame(); { var s = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/button.jpg", s.EncodeToJPG(88)); Destroy(s); } yield return null; bool was = On; MKeys.RClick = true; yield return null; MKeys.RClick = false; for (int k = 0; k < 30; k++) yield return null; log("button: before " + was + ", after the click " + On + ", mouse " + Mx.Mouse + " of " + Mx.W + " x " + Mx.H); MKeys.RMouse = new Vector2(-99, -99); In.Loose = false;
            log("errors " + errors + "\nfinished"); Application.logMessageReceived -= hear; Switch(false); Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
#endif
    }
}
