// One click measures the game (Otto, 31 December; Owen: we have guessed long enough). Dev menu, page Agents, "Measure the game".
// The hero is taken by itself to eight places: the city square, a street, The Gilded Magpie, a village room, the open land, a wood, a fight with ten enemies, the main menu.
// At each place it waits until things are still and then counts for about ten seconds: how long a picture takes (average, the slowest hundredth, the longest), the main thread, the render thread
// and the graphics card where Unity tells them, draw calls, triangles, and the garbage a picture leaves. Then the same place again, shorter, with one test switch turned at a time.
// Everything goes into one plain table, Logs/spire-measure.txt in the project; it is written anew after every place, so that a run that was stopped still leaves what it had.
// It runs as the picture scripts do (In.Robot): nothing is saved meanwhile, the keys of the game are dead, the weather stands still at noon, other players are not shown. Before it begins it saves
// what the player has, as every change of place does; at the end hero, bag and quests are read again from what is saved, the settings and switches are put back, and the hero stands where he stood.
// Esc stops it at once, with the same tidying up. Only in the Unity editor: in a build that goes to players nothing of this exists.
// Without a click (01b): Unity's menu Spire > Measure the game leaves the note Temp/spire-measure and starts Play. The game then waits until it stands, takes the first hero of level 50
// among the saved ones (else the highest) into the city, measures, and leaves Play. On that way nothing at all is saved, not even which hero was looked at last: robot mode is on before the hero is taken.
// Unity may lie behind other windows: the game is told to run on, and the table says whether the window was in front.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
#if UNITY_EDITOR
    public class Measure : MonoBehaviour
    {
        public const string File = "Logs/spire-measure.txt", Flag = "Temp/spire-measure"; const float Long = 10, Short = 5; // seconds of counting: the place as it is, and with a switch turned
        public static bool On { get { return me; } } public static string Says = "";
        /// only out in the open, in the city or on Floor One: from there the hero can be put back
        public static bool Can { get { return !me && Game.I && Game.I.hero != null && Game.Now == Mode.City && !Inside.On && !Inside.Auto && !Inn.In && !Cave.On && !Duel.On && !In.Robot; } }
        static Measure me; readonly Stack<IEnumerator> doing = new Stack<IEnumerator>(); readonly List<string> rows = new List<string>(); readonly List<string> notes = new List<string>(); bool stop, done, broke; int errors; Count counting;
        // what was, to be put back
        Vector3 wasAt; float wasYaw, wasCamYaw, wasCamPitch, wasSpeed; bool wasShade, wasGod, wasStill, wasForce, wasNoHud, wasNoText; int wasNines, wasShadow, wasSync, wasCap; IsleHeaps heaps; bool heapsWere; readonly List<Renderer> hidden = new List<Renderer>();

        /// step 6/05: the short run leaves out what is answered (clouds, simple room shadows, menu frames, people in pieces, their photographs, the probe). Unity's menu "Spire > Measure everything" asks for all of it
        public static bool Everything;
        public static void Go(bool everything = false) { if (!Can) return; Everything = everything; me = new GameObject("Measure the game").AddComponent<Measure>(); }
        // started by Unity's menu: the note lies there when the game begins
        bool auto, wasBack, armed; string who = ""; static int counted, away; bool front;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin()
        {
            if (!System.IO.File.Exists(Flag)) return; bool all = System.IO.File.ReadAllText(Flag).Trim() == "all"; System.IO.File.Delete(Flag); if (me || Application.isBatchMode) return; Everything = all; var g = new GameObject("Measure the game"); DontDestroyOnLoad(g); me = g.AddComponent<Measure>(); me.auto = true; me.wasBack = Application.runInBackground; Application.runInBackground = true;
        }
        void Start()
        {
            Application.logMessageReceived += Heard; counted = away = 0; front = Application.isFocused; if (auto) { doing.Push(FromMenu()); return; }
            var G = Game.I; var H = G.hero; wasBack = Application.runInBackground; Application.runInBackground = true; wasAt = H.pos; wasYaw = H.a; wasCamYaw = Cam.Yaw; wasCamPitch = Cam.Pitch; Remember();
            // what the player has is saved as it is, then nothing more until the end
            G.Save(); Bag.Save(); Quests.Save(); Arm(); Hud.Show(Panel.None); doing.Push(Tour());
        }
        bool wasLight, wasOne, wasTrim, wasCores, wasKeep, wasCalm; int wasPiece; /* Juno: the collector's piece */ int wasFast; int triedFast = -1; void Remember() { wasCalm = SpireTest.Calm.On; wasPiece = SpireTest.Calm.Piece; wasKeep = HudKeep.On; wasCores = Lean.Cores; wasFast = Isle.Fast; wasOne = PeopleFar.One; wasTrim = Lean.Trim; wasLight = IsleHeaps.Light; wasSpeed = Dev.Speed; wasShade = Inside.SimpleShade; wasGod = Game.God; wasStill = Lean.Still; wasForce = Menus.Force; wasNoHud = Game.NoHud; wasNoText = Dev.NoText; wasNines = Mx.Nines; wasShadow = Set.Shadow; wasSync = Gfx.Sync; wasCap = Application.targetFrameRate; }
        void Arm() { armed = true; In.Robot = true; Menus.Force = true; Game.God = true; Lean.Still = true; Dev.Speed = 1; Dev.NoText = false; Game.NoHud = false; Time.captureDeltaTime = 0; Gfx.Sync = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
        // from Unity's menu: wait until the game stands, take the test hero into the city without saving anything, then the tour
        IEnumerator FromMenu()
        {
            yield return Until(() => Game.I && Game.I.hero != null, 240); if (!Game.I || Game.I.hero == null) { notes.Add("the game did not come up within four minutes: nothing was measured"); yield break; }
            yield return Wait(3); yield return Until(() => !Loading.On, 120); var G = Game.I; Remember();
            // the saved heroes are only read here; the one played last comes first in the list
            Made pick = null; foreach (var h in Heroes.List) if (h.level >= 50) { pick = h; break; } if (pick == null) foreach (var h in Heroes.List) if (pick == null || h.level > pick.level) pick = h;
            Arm(); // from here on the game saves nothing
            if (pick != null) { who = DB.Classes[pick.i].name + " of level " + pick.level; G.Choose(pick.i, pick.fem); } else { who = "no saved hero: the one the game shows"; notes.Add("no saved hero was found, so the measurement runs with the hero the game shows at its start"); }
            G.ToCity(); yield return Wait(2); if (Game.Now != Mode.City) { notes.Add("the city could not be entered: nothing was measured"); yield break; }
            yield return Until(() => Towns.Left() == 0, 30); yield return Wait(3); yield return Tour();
        }
        // every different error once, with how often it came and where it came first
        readonly Dictionary<string, int> heard = new Dictionary<string, int>(); readonly List<string> heardOrder = new List<string>(), heardAt = new List<string>();
        void Heard(string s, string stack, LogType t) { if (t == LogType.Log || t == LogType.Warning) return; errors++; string line = stack ?? ""; int cut = line.IndexOf('\n'); if (cut >= 0) line = line.Substring(0, cut); string k = s + (line.Length > 0 ? "   at " + line.Trim() : ""); int n; if (heard.TryGetValue(k, out n)) heard[k] = n + 1; else if (heard.Count < 40) { heard[k] = 1; heardOrder.Add(k); heardAt.Add(Says ?? ""); } }
        // one step of the tour in every picture. A fault anywhere ends it, and everything is put back
        void Update()
        {
            if (done) return; var k = UnityEngine.InputSystem.Keyboard.current; if (k != null && k.escapeKey.wasPressedThisFrame) stop = true;
            try
            {
                if (stop) { notes.Add("stopped with Esc: the table is not whole"); End(); return; }
                while (doing.Count > 0) { var top = doing.Peek(); if (!top.MoveNext()) { doing.Pop(); continue; } var sub = top.Current as IEnumerator; if (sub != null) { doing.Push(sub); continue; } break; }
                if (doing.Count == 0) End();
            }
            catch (System.Exception e) { Debug.LogException(e); broke = true; notes.Add("it broke off with a fault: " + e.GetType().Name + " " + e.Message); try { End(); } catch (System.Exception e2) { Debug.LogException(e2); done = true; if (auto) UnityEditor.EditorApplication.isPlaying = false; else In.Robot = false; Destroy(gameObject); } }
        }
        void OnDestroy() { Application.logMessageReceived -= Heard; if (me == this) me = null; }

        // ---- the tour ----
        static IEnumerator Wait(float seconds) { float t = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < t) yield return null; }
        static IEnumerator Until(System.Func<bool> ready, float most) { float t = Time.realtimeSinceStartup + most; while (!ready() && Time.realtimeSinceStartup < t) yield return null; }
        static void Stand(float x, float z, float yaw, float pitch) { var G = Game.I; var p = new Vector3(x, 0, z); G.Keep(ref p); G.hero.pos = p; G.hero.a = yaw; G.hero.rig.Still(); Cam.Yaw = yaw; Cam.Pitch = pitch; if (Isle.I) Isle.I.Jumped = true; }
        IEnumerator Tour()
        {
            var G = Game.I; Hud.Note("Measuring the game: about " + (Everything ? "twenty-two" : "thirteen") + " minutes. Esc stops", 4); yield return Wait(1);
            // 1 the city square, from its edge across the middle
            Stand(0, -16, 0, .12f); yield return Place("City square", 1); yield return Look("City square"); yield return LookKeep("City square"); yield return LookPeople("City square"); Menus.Open(Pg.Set); yield return Wait(1.5f); yield return Look("Settings page"); Menus.Open(Win.None); yield return Wait(.5f);
            // 2 a street, half way out, looking back to the square
            Stand(21.2f, 21.2f, Mathf.PI * 1.25f, .10f); yield return Place("Street", 1); yield return LookWood("Street");
            // 3 The Gilded Magpie, 4 a room in a village (The Mossy Lantern in Fernshade)
            foreach (int door in new[] { 28, 32 })
            {
                var I = Inside.I; Vector3 at, o; if (!I || !I.DoorAt(door, out at, out o)) { notes.Add("door " + door + " is not there: that room was left out"); continue; }
                /* as the picture script of the rooms does it: before the door, wait until the room is read, then walk in */ { var p = at + o * 3.2f; p.y = Inside.InCity(door) || !Isle.I ? 0 : Isle.I.Floor(p.x, p.z); G.hero.pos = p; G.hero.a = Mathf.Atan2(-o.x, -o.z); G.hero.rig.Still(); Cam.Yaw = G.hero.a; Cam.Pitch = .10f; if (Isle.I) Isle.I.Jumped = true; } yield return Until(() => I.Ready(door), 15); yield return Wait(1); I.EnterBy(door); yield return Wait(.5f); yield return Until(() => !Inside.Auto, 20);
                if (!Inside.On) { notes.Add("door " + door + " did not let the hero in: that room was left out"); continue; }
                yield return Until(() => I.Peopled, 8); yield return Place(door == 28 ? "The Gilded Magpie" : "Village room (" + I.Name + ")", 2); if (door == 28) yield return LookPeople("The Gilded Magpie");
                I.OutNow(); yield return Wait(.5f); yield return Until(() => !Inside.Auto && !Inside.On, 20);
            }
            // 5 the open land before the great gate, looking out, 6 the wood of Fernshade
            Stand(-3, -128, Mathf.PI, .02f); yield return Place("Open land", 1);
            Stand(0, -436, Mathf.PI, .08f); yield return Place("Wood (Fernshade)", 1); yield return LookWood("Wood");
            // 7 a fight: level 3 of the Spire, ten enemies that cannot fall, a hero who cannot be hurt and does not strike
            G.Enter(3); yield return Wait(2);
            if (Game.Now == Mode.Spire)
            {
                for (int i = 0; Fight.Foes.Count < 10 && i < 10; i++) { float a = i * 2.39f; Fight.Foes.Add(new Foe("grunt", new Vector3(Mathf.Sin(a) * 7, 0, Mathf.Cos(a) * 7), 3)); }
                foreach (var f in Fight.Foes) { f.max = 999999; f.hp = 999999; }
                Cam.Yaw = 0; Cam.Pitch = .18f; yield return Place("Fight, " + Fight.Foes.Count + " enemies", 3); yield return Look("Fight");
            }
            else notes.Add("the Spire could not be entered: the fight was left out");
            // 8 the main menu
            G.ToPick(); Menus.Open(Win.Main); yield return Place("Main menu", 4); yield return Look("Main menu"); yield return Probe();
        }
        // not before the draw calls stand still: two seconds in a row within a fiftieth of the second before (at most 25 s)
        IEnumerator Still(string name)
        {
            float t0 = Time.realtimeSinceStartup; double last = -1; int ok = 0; while (Time.realtimeSinceStartup - t0 < 25 && ok < 2) { var c = counting = new Count(); yield return c.Run(1); double d = c.draws / Mathf.Max(1, c.n); ok = last >= 0 && System.Math.Abs(d - last) <= last * .02 + 2 ? ok + 1 : 0; last = d; }
            if (ok < 2) notes.Add(name + ": the draw calls did not come to rest within 25 s (" + F(last, "0") + " at the end); it was counted all the same");
        }
        // kind: 1 under the sky, 2 in a room, 3 the Spire, 4 a menu
        IEnumerator Place(string name, int kind)
        {
            Says = name + ": waiting until all is still"; yield return Wait(2.5f); yield return Until(() => Towns.Left() == 0, 10); yield return Wait(1.5f); yield return Still(name);
            var c = counting = new Count(); Says = name; yield return c.Run(Long); Row(name, "as it is", c, null, null); yield return Parts(name, c.Mean, c);
            // every switch is counted between two short counts of the place as it is, one before and one after, and compared with their mean: what drifts by itself (parts of the HUD that fade, people who arrive) then no longer looks like a gain
            Says = name + ", as it is"; var before = counting = new Count(); yield return before.Run(Short);
            for (int s = 0; s < 17; s++)
            {
                string what = null; float settle = 1;
                if (s == 0 && kind == 2 && Everything) { if (Inside.HasShell && !Rays.On) { Inside.SimpleShade = !wasShade; what = "Simple room shadows " + (wasShade ? "off" : "on"); } else notes.Add(name + ": simple room shadows cannot be tried here (" + (Rays.On ? "ray tracing is on" : "this room has no shell") + ")"); }
                else if ((s == 1 || s == 11 || s == 12) && Everything) { int pos = s == 1 ? 0 : s - 10; if (pos != wasNines) { Mx.Nines = pos; what = pos == 0 ? "Menu frames: nine pieces (the old way)" : pos == 1 ? "Menu frames: one piece where the same" : "Menu frames: all in one piece"; } }
                else if (s == 2 && kind != 4) { if (wasShadow != 0) { Set.Shadow = 0; Gfx.Apply(); what = "Shadows off"; settle = 2; } else notes.Add("shadows were off already: not tried"); }
                else if (s == 3 && kind == 1 && Everything) { if (!heaps) foreach (var h in Object.FindObjectsByType<IsleHeaps>(FindObjectsInactive.Include)) { heaps = h; break; } if (heaps && heaps.enabled) { heapsWere = true; heaps.enabled = false; what = "Clouds off"; } else if (!heaps) notes.Add(name + ": no clouds found to switch off"); }
                else if (s == 6 && kind == 1 && Everything) { if (Gfx.Slices >= 2) { IsleHeaps.Light = true; what = "Clouds of the light kind (as on Low)"; } else notes.Add("the clouds are of the light kind already at this quality: not tried"); }
                else if (s == 7 && kind != 4 && Everything) { if (wasOne) { PeopleFar.One = false; Lean.Trim = false; what = "People in pieces (the old way)"; settle = 10; /* every figure looks at the switch within six pictures */ } else notes.Add("people in one piece was off already: the old way was not tried against it"); }
                else if ((s == 8 || s == 9) && kind == 1 && name != "City square") { int pos = s == 8 ? 0 : 3; /* Juno's switch for the wood (Isle.Fast): the old lines and "chosen beside the game" against what is set; position 1 is settled, 2 is the standard */ if (pos != wasFast) { Isle.Fast = pos; triedFast = pos; what = pos == 0 ? "Wood: the old lines" : "Wood: chosen beside the game (new)"; settle = 2; } }
                else if (s == 13 && (kind == 2 || name == "City square" || name == "Street")) { /* Kit's step: hair and cloth of all but the hero on the other cores (Lean.Cores) */ if (wasCores) { Lean.Cores = false; what = "Hair, cloth on the main thread (the old way)"; settle = 2; } else notes.Add("hair and cloth on the other cores was off already: the old way was not tried against it"); }
                else if (s == 14 && kind <= 2) { /* the row of key hints kept as one picture (HudKeep): the other way than what is set */ HudKeep.On = !wasKeep; what = wasKeep ? "Key hints drawn in every picture (the old way)" : "Key hints as one picture"; }
                else if (s == 15 && (name == "City square" || name == "Street")) { /* Juno's step: people who come into view are made ready gently (Calm.On) */ if (wasCalm) { SpireTest.Calm.On = false; what = "People who come, the old way"; settle = 2; } else notes.Add("the gentle way for people who come was off already: the old way was not tried against it"); }
                else if (s == 16) { /* Juno: the garbage collector's pieces of 1 ms against what is set (Calm.Piece; 0 is Unity's own 3 ms). Look at "slowest 1 %" and "longest", not at the mean */ SpireTest.Calm.Piece = wasPiece == 1 ? 0 : 1; what = wasPiece == 1 ? "Collector: Unity's own pieces" : "Collector: pieces of 1 ms"; settle = 1; }
                else if (s == 4) { Game.NoHud = true; what = "Screen texts off"; }
                else if (s == 5 && kind != 4) { foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)) if (r && r.enabled && !r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); } what = "People not drawn (" + hidden.Count + " parts)"; }
                if (what == null) continue;
                Says = name + ", " + what; yield return Wait(settle); c = counting = new Count(); yield return c.Run(Short); if (triedFast >= 0) { if (Isle.Fast != triedFast) notes.Add(name + ", " + what + ": the wood switched itself to position " + Isle.Fast + " meanwhile, so this row does not show position " + triedFast); triedFast = -1; } Switches(); yield return Wait(s == 7 ? 6f /* the figures are laid together again: .7 s, then one every second picture */ : s == 2 ? 2 : 1);
                Says = name + ", as it is again"; var after = counting = new Count(); yield return after.Run(Short); Row(name, what, c, before, after); before = after;
            }
            Write(false);
        }
        // ---- where the main thread's time goes (step 03): every mark Unity knows is read for a few seconds, and the longest are written down. Our own marks begin with "Spire" ----
        const float Split = 10; /* 6/05: ten seconds, so that jerks are caught */ static readonly HashSet<string> wraps = new HashSet<string> { "PlayerLoop", "Main Thread", "Application.Tick", "Application.UpdateScene", "UpdateSceneIfNeeded", "UpdateScene", "CPU Total Frame Time", "CPU Main Thread Frame Time", /* 6/08: the editor's wrappers round the game's picture, which filled the list */ "GameView.Repaint", "GameView.Paint", "GameView.Render", "UIR.DrawChain", "GUIView.RepaintAll.PlayerLoopController", "UIElementsUtility.DoDispatch(Repaint Event)", "IMGUIContainer", "RenderPlayModeViewCameras", "Inl_UniversalRenderTotal", "Inl_RenderCameraStack", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate" }; readonly List<string> jerks = new List<string>(); class Jerk { public double ms; public int at, frame; public double[] v, v2; } const int Lines = 70; readonly List<Unity.Profiling.ProfilerRecorder> marks = new List<Unity.Profiling.ProfilerRecorder>(); readonly List<string> parts = new List<string>();
        void FreeMarks() { foreach (var r in marks) r.Dispose(); marks.Clear(); }
        IEnumerator Parts(string name, float plainMs, Count plain)
        {
            Says = name + ": where the time goes"; var hs = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(hs); var ns = new List<string>();
            foreach (var h in hs) { var ds = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (ds.UnitType != Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds) continue; var r = new Unity.Profiling.ProfilerRecorder(h, 1, Unity.Profiling.ProfilerRecorderOptions.Default | Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame); r.Start(); marks.Add(r); ns.Add(ds.Name); }
            var sum = new double[marks.Count]; var most = new double[marks.Count]; int n = 0; double ms = 0; float end = Time.realtimeSinceStartup + Split; yield return null; yield return null; HudCost.Clear(); HudCost.On = true;
            var ten = new List<Jerk>(); var each = new List<float>(); Jerk last = null;
            while (Time.realtimeSinceStartup < end && n < 20000)
            {
                yield return null; n++; double dt = Time.unscaledDeltaTime * 1000; ms += dt; each.Add((float)dt);
                // the ten longest pictures keep what every mark said in them
                Jerk j = null; if (ten.Count < 10) { j = new Jerk { v = new double[sum.Length], v2 = new double[sum.Length] }; ten.Add(j); } else { int low = 0; for (int q = 1; q < 10; q++) if (ten[q].ms < ten[low].ms) low = q; if (dt > ten[low].ms) j = ten[low]; } if (j == last) last = null; /* it is written anew: nothing of the picture before belongs to it */ if (j != null) { j.ms = dt; j.at = n; j.frame = Time.frameCount - 1; /* the marks read now are those of the picture before */ System.Array.Clear(j.v2, 0, j.v2.Length); }
                for (int k = 0; k < sum.Length; k++) { double v = marks[k].LastValue / 1e6; sum[k] += v; if (v > most[k]) most[k] = v; if (j != null) j.v[k] = v; if (last != null) last.v2[k] = v; }
                last = j; // Unity may book a mark one picture later than the clock does: what the marks say in the picture after a long one is kept too, and the larger of the two counts
            }
            FreeMarks(); HudCost.On = false; if (n == 0) yield break; var top = new List<KeyValuePair<double, int>>(); int odd = 0; for (int k = 0; k < sum.Length; k++) if (sum[k] > 0) { /* some marks begin on one thread and end on another, and what they say on this one is no time at all (ScheduleJob, Object.Register ...): whatever is longer than three pictures is left out */ if (sum[k] < 0 || sum[k] / n > ms / n * 3 + 1) { odd++; continue; } top.Add(new KeyValuePair<double, int>(sum[k] / n, k)); } top.Sort((a, b) => b.Key.CompareTo(a.Key));
            {
                // ---- the jerks (6/05, for Juno): how often a picture took more than twice the mean, and what the ten longest pictures contained more than usual ----
                double mean = ms / n; int twice = 0; foreach (var v in each) if (v > mean * 2) twice++; int pTwice = 0; float pMean = plain.Mean, pLong = 0; foreach (var v in plain.ms) { if (v > pMean * 2) pTwice++; if (v > pLong) pLong = v; }
                jerks.Add(""); jerks.Add("THE JERKS: " + name); jerks.Add("   counted plainly (" + plain.ms.Count + " pictures, mean " + F(pMean) + " ms): " + pTwice + " pictures took more than twice the mean; the longest " + F(pLong) + " ms");
                jerks.Add("   while every mark is read (" + n + " pictures in " + Split + " s, mean " + F(mean) + " ms): " + twice + " pictures took more than twice the mean. The ten longest, and the marks that took most MORE than their own mean in just that picture (ms more: ms in that picture against mean; a star: a mark of ours; a mark may be booked one picture after the clock, so the larger of that picture and the next is taken):");
                ten.Sort((x, y) => y.ms.CompareTo(x.ms)); var more = new List<KeyValuePair<double, int>>();
                foreach (var j in ten)
                {
                    jerks.Add("   picture " + j.at + " of " + n + ": " + F(j.ms) + " ms, " + F(j.ms / mean, "0.0") + " times the mean"); more.Clear();
                    for (int k = 0; k < sum.Length; k++) { double usual = sum[k] / n, v = System.Math.Max(j.v[k], j.v2[k]); if (usual < 0 || v < 0 || usual > 1e6 || v > 1e6 /* 6/08: marks with impossible numbers (GfxResource.Register) */ || usual > mean * 3 + 1 || v > j.ms + 1 || v - usual < .2 || wraps.Contains(ns[k])) continue; more.Add(new KeyValuePair<double, int>(v - usual, k)); }
                    more.Sort((x, y) => y.Key.CompareTo(x.Key)); int said2 = 0; foreach (var q in more) { bool own = ns[q.Value].StartsWith("Spire"), gc = ns[q.Value].StartsWith("GC.") || ns[q.Value].StartsWith("GarbageCollector"); /* the garbage collector is always named */ if (!own && !gc && said2 >= 12) continue; if (!own && !gc) said2++; jerks.Add(("+" + F(q.Key)).PadLeft(14) + "  (" + F(System.Math.Max(j.v[q.Value], j.v2[q.Value])) + " against " + F(sum[q.Value] / n) + ")  " + (own ? "* " : "  ") + ns[q.Value] + (j.v2[q.Value] > j.v[q.Value] ? "   (booked in the picture after)" : "")); }
                    { string did = HudCost.Notes(j.frame, j.frame + 1); if (did != "") jerks.Add("          the screen texts noted in it: " + did); }
                    if (more.Count == 0) jerks.Add("          no mark on the main thread took .2 ms more than usual in it: the time went elsewhere (another thread, the graphics card, or Windows)");
                }
            }
            parts.Add(""); parts.Add("WHERE THE MAIN THREAD'S TIME GOES: " + name + "   (" + n + " pictures, " + F(ms / n) + " ms a picture while every mark is read; " + F(plainMs) + " ms without. " + ns.Count + " marks known, " + top.Count + " at work, " + odd + " left out as no true times)"); parts.Add("   in the game here: " + Fight.Foes.Count + " enemies and beasts awake, " + Towns.Awake + " townspeople made");
            if (HudCost.All.Count > 0) { parts.Add("   THE SCREEN TEXTS, part by part (ms and draws in one picture; a draw is one picture or one word handed to Unity; parts lie inside ALL):"); var hud = new List<KeyValuePair<string, HudCost.Sum>>(HudCost.All); hud.Sort((x, y) => y.Value.ms.CompareTo(x.Value.ms)); foreach (var h in hud) parts.Add(F(h.Value.ms / n).PadLeft(15) + " ms | " + F((double)h.Value.draws / n, "0").PadLeft(6) + " draws | " + h.Key); HudCost.Clear(); }
            parts.Add("   ms a picture | longest ms | mark"); int said = 0; foreach (var q in top) { string m = ns[q.Value]; bool own = m.StartsWith("Spire"); if (own ? q.Key < .005 : said >= Lines || q.Key < .02) continue; if (!own) said++; parts.Add(F(q.Key).PadLeft(15) + " | " + F(most[q.Value]).PadLeft(10) + " | " + (own ? "* " : "  ") + m); }
        }
        // ---- do the menu frames look the same when they are drawn in one piece? (step 04) The game is held still, and the picture is taken four times: twice as it is (that shows what changes
        // by itself from one picture to the next: the frame rate line, a pulse), then with "where the same" and with "all". The pictures are compared dot by dot, and kept as files ----
        public const string Shots = "Logs/spire-frames"; Color32[] shot; int shotW, shotH; bool shooting, noShots; float heldTime = -1; readonly List<string> looks = new List<string>();
        IEnumerator ShootNow(string file)
        {
            yield return new WaitForEndOfFrame();
            try { var t = ScreenCapture.CaptureScreenshotAsTexture(); if (t) { shot = t.GetPixels32(); shotW = t.width; shotH = t.height; if (file != null) { System.IO.Directory.CreateDirectory(Shots); System.IO.File.WriteAllBytes(Shots + "/" + file + ".png", t.EncodeToPNG()); } Destroy(t); } } catch (System.Exception e) { notes.Add("a picture of the screen could not be taken: " + e.Message); }
            shooting = false;
        }
        IEnumerator Shoot(string file) { shot = null; shooting = true; StartCoroutine(ShootNow(file)); float t = Time.realtimeSinceStartup + 5; while (shooting && Time.realtimeSinceStartup < t) yield return null; shooting = false; }
        string Differ(string place, string what, Color32[] a, Color32[] b)
        {
            if (a == null || b == null || a.Length != b.Length || shotW <= 0) return null; int n = 0, most = 0, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
            for (int i = 0; i < a.Length; i++) { int d = Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Max(Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b))); if (d > most) most = d; if (d <= 2) continue; n++; int x = i % shotW, y = shotH - 1 - i / shotW; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            return place.PadRight(22) + " | " + what.PadRight(44) + " | " + n.ToString().PadLeft(9) + " | " + a.Length.ToString().PadLeft(9) + " | " + most.ToString().PadLeft(7) + " | " + (n == 0 ? "" : x0 + "," + y0 + " to " + x1 + "," + y1);
        }
        // while the HUD is photographed the world is not drawn (the camera sees no layer and clears to black): water, fire, clouds and the trembling of DLSS moved a million dots by themselves in the run of 09:18
        Camera darkCam; int darkMask; CameraClearFlags darkFlags; Color darkBack; int dlssWas = -1;
        void Dark(bool on) { if (on) { var c = Cam.C; if (!c || darkCam) return; darkCam = c; darkMask = c.cullingMask; darkFlags = c.clearFlags; darkBack = c.backgroundColor; c.cullingMask = 0; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; } else if (darkCam) { darkCam.cullingMask = darkMask; darkCam.clearFlags = darkFlags; darkCam.backgroundColor = darkBack; darkCam = null; } }
        // and while people are photographed DLSS is off, so that the picture does not tremble
        void Calm(bool on) { if (on) { if (dlssWas < 0 && Dlss.Mode != 0) { dlssWas = Dlss.Mode; Dlss.Mode = 0; Gfx.Apply(); } } else if (dlssWas >= 0) { Dlss.Mode = dlssWas; dlssWas = -1; Gfx.Apply(); } }
        IEnumerator Look(string place)
        {
            if (noShots || !Everything) yield break; Says = place + ": do the menu frames look the same"; string f = place.Replace(' ', '_').Replace(",", ""); int was = Mx.Nines; heldTime = Time.timeScale; Time.timeScale = 0; Mx.Nines = 0; Dark(true); for (int i = 0; i < 6; i++) yield return null;
            yield return Shoot(f + "_0_nine_pieces"); var a = shot; yield return null; yield return Shoot(null); var a2 = shot; Mx.Nines = 1; yield return null; yield return null; yield return Shoot(f + "_1_where_the_same"); var b = shot; Mx.Nines = 2; yield return null; yield return null; yield return Shoot(f + "_2_all"); var c = shot;
            Mx.Nines = was; Dark(false); Time.timeScale = heldTime; heldTime = -1; if (a == null || a2 == null || b == null || c == null) { noShots = true; notes.Add(place + ": the screen could not be photographed (is the Game view shown?), so the look of the menu frames was not compared"); yield break; }
            looks.Add(Differ(place, "twice as it is (what changes by itself)", a, a2) ?? place + ": pictures of different size"); looks.Add(Differ(place, "one piece where the same, against as it is", a2, b) ?? ""); looks.Add(Differ(place, "all in one piece, against as it is", a2, c) ?? "");
        }
        // step 6/04: the key hints drawn the old way and as one kept picture, the world not drawn, time held
        string keepSays = "";
        IEnumerator LookKeep(string place)
        {
            if (noShots) yield break; Says = place + ": do the key hints look the same as one picture"; string f = place.Replace(' ', '_').Replace(",", ""); heldTime = Time.timeScale; Time.timeScale = 0; Dark(true); HudKeep.On = false; for (int i = 0; i < 8; i++) yield return null;
            yield return Shoot(f + "_key_hints_old"); var a = shot; yield return null; yield return Shoot(null); var a2 = shot;
            int made = HudKeep.Made, failed = HudKeep.Failed, shown = HudKeep.Shown; HudKeep.On = true; float t = Time.realtimeSinceStartup + 1.5f; while (Time.realtimeSinceStartup < t) yield return null;
            yield return Shoot(f + "_key_hints_one_picture"); var b = shot; keepSays = "key hints as one picture: made " + (HudKeep.Made - made) + " times, failed " + (HudKeep.Failed - failed) + " times, laid down in " + (HudKeep.Shown - shown) + " pictures; " + HudKeep.Says;
            HudKeep.On = wasKeep; Dark(false); Time.timeScale = heldTime; heldTime = -1; if (a == null || a2 == null || b == null) { noShots = true; notes.Add(place + ": the screen could not be photographed, so the key hints were not compared"); yield break; }
            looks.Add(Differ(place, "key hints: twice the old way (by itself)", a, a2) ?? ""); looks.Add(Differ(place, "key hints as one picture, against the old way", a2, b) ?? "");
        }
        // the same for Kit's people in one piece (step 05): one moment, photographed with the people in one piece and in pieces (the old way). Time is not held wholly here, or the figures would not look
        // at the switch: it runs ten thousand times slower, so that nobody moves by a dot
        // Juno's wood in three of its positions (0 the old lines, 2 the standard, 3 chosen beside the game), photographed at one moment (time held, DLSS off). Only in "Measure everything"
        IEnumerator LookWood(string place)
        {
            if (noShots || !Everything) yield break; Says = place + ": the wood in three positions, photographed"; Calm(true); yield return Wait(1.5f); heldTime = Time.timeScale; Time.timeScale = .0001f; var p = new Color32[3][]; Color32[] twice = null; int[] pos = { 0, 2, 3 };
            for (int i = 0; i < 3; i++) { Isle.Fast = pos[i]; for (int k = 0; k < 20; k++) yield return null; yield return Wait(.6f); yield return Shoot(place + "_wood_" + pos[i] + (i == 0 ? "_old_lines" : i == 1 ? "_colours_in_one_call" : "_chosen_beside_the_game")); p[i] = shot; if (i == 0) { yield return null; yield return Shoot(null); twice = shot; } }
            Isle.Fast = wasFast; Time.timeScale = heldTime; heldTime = -1; Calm(false); yield return Wait(2); if (p[0] == null || p[1] == null || p[2] == null || twice == null) { noShots = true; notes.Add(place + ": the screen could not be photographed, so the wood was not compared"); yield break; }
            looks.Add(Differ(place, "wood: twice the old lines (by itself)", p[0], twice) ?? ""); looks.Add(Differ(place, "wood: colours in one call, against the old lines", twice, p[1]) ?? ""); looks.Add(Differ(place, "wood: chosen beside the game, against the old lines", twice, p[2]) ?? ""); looks.Add(Differ(place, "wood: chosen beside the game, against colours in one call", p[1], p[2]) ?? "");
        }
        IEnumerator LookPeople(string place)
        {
            if (noShots || !wasOne || !Everything) yield break; Says = place + ": do the people look the same in one piece"; string f = place.Replace(' ', '_').Replace(",", ""); Calm(true); yield return Wait(1.5f); heldTime = Time.timeScale; Time.timeScale = .0001f; for (int i = 0; i < 12; i++) yield return null;
            yield return Shoot(f + "_people_in_one_piece"); var a = shot; yield return null; yield return Shoot(null); var a2 = shot; PeopleFar.One = false; Lean.Trim = false; for (int i = 0; i < 20; i++) yield return null; yield return Wait(.4f); yield return Shoot(f + "_people_in_pieces"); var b = shot;
            PeopleFar.One = wasOne; Lean.Trim = wasTrim; Time.timeScale = heldTime; heldTime = -1; Calm(false); yield return Wait(3); if (a == null || a2 == null || b == null) { noShots = true; notes.Add(place + ": the screen could not be photographed, so the look of the people was not compared"); yield break; }
            looks.Add(Differ(place, "people: twice in one piece (by itself)", a, a2) ?? ""); looks.Add(Differ(place, "people in pieces, against in one piece", a2, b) ?? "");
        }
        // the last thing of the tour (round 6, step 02): the probe of GuiProbe.cs, with a photograph of the screen before and after it, to see that the screen came to no harm
        readonly List<string> probed = new List<string>();
        IEnumerator Probe()
        {
            if (!Everything) yield break; Says = "a probe: can the GUI be drawn into a picture of its own"; yield return Shoot(null); var a = shot; yield return null; yield return Shoot(null); var a2 = shot; int e0 = errors;
            GuiProbe.Begin(); float t = Time.realtimeSinceStartup + 3; while (!GuiProbe.Done && Time.realtimeSinceStartup < t) yield return null; yield return null; yield return null; probed.AddRange(GuiProbe.Lines); if (!GuiProbe.Done) probed.Add("the probe did not get its turn within three seconds"); GuiProbe.End();
            yield return Shoot(null); var b = shot; probed.Add("errors in the console during the probe: " + (errors - e0));
            if (a != null && a2 != null && b != null) { probed.Add("the screen, two pictures before the probe:   " + (Differ("", "", a, a2) ?? "?").Trim(' ', '|')); probed.Add("the screen, before against after the probe: " + (Differ("", "", a2, b) ?? "?").Trim(' ', '|') + "   (dots off | of | largest | where)"); }
        }
        // the test switches as they were
        void Switches()
        {
            Inside.SimpleShade = wasShade; SpireTest.Calm.On = wasCalm; SpireTest.Calm.Piece = wasPiece; HudKeep.On = wasKeep; Lean.Cores = wasCores; Isle.Fast = wasFast; PeopleFar.One = wasOne; Lean.Trim = wasTrim; IsleHeaps.Light = wasLight; Mx.Nines = wasNines; if (Set.Shadow != wasShadow) { Set.Shadow = wasShadow; Gfx.Apply(); } if (heaps && heapsWere) heaps.enabled = true; heapsWere = false; Game.NoHud = false; foreach (var r in hidden) if (r) r.forceRenderingOff = false; hidden.Clear();
        }

        // ---- counting ----
        class Count
        {
            public readonly List<float> ms = new List<float>(); public double main, render, card, draws, tris, passes, garbage; public int timed, n; Unity.Profiling.ProfilerRecorder dc, tr, sp, gc; bool open;
            public IEnumerator Run(float seconds)
            {
                dc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); tr = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); sp = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count"); gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame"); open = true;
                var ft = new FrameTiming[1]; float end = Time.realtimeSinceStartup + seconds; int skip = 5;
                while (Time.realtimeSinceStartup < end && ms.Count < 20000)
                {
                    FrameTimingManager.CaptureFrameTimings(); yield return null; if (skip-- > 0) continue;
                    ms.Add(Time.unscaledDeltaTime * 1000); n++; counted++; if (!Application.isFocused) away++; if (dc.Valid) draws += dc.LastValue; if (tr.Valid) tris += tr.LastValue; if (sp.Valid) passes += sp.LastValue; if (gc.Valid) garbage += gc.LastValue;
                    if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].cpuMainThreadFrameTime > 0) { main += ft[0].cpuMainThreadFrameTime; render += ft[0].cpuRenderThreadFrameTime; card += ft[0].gpuFrameTime; timed++; }
                }
                Free();
            }
            /// Unity's counters are given back, also when the counting is broken off half way
            public void Free() { if (!open) return; open = false; dc.Dispose(); tr.Dispose(); sp.Dispose(); gc.Dispose(); }
            public float Mean { get { double s = 0; foreach (var v in ms) s += v; return ms.Count == 0 ? 0 : (float)(s / ms.Count); } }
            /// the mean of the slowest hundredth of the pictures, and the longest one
            public float Worst(out float longest) { longest = 0; if (ms.Count == 0) return 0; var a = ms.ToArray(); System.Array.Sort(a); longest = a[a.Length - 1]; int k = Mathf.Max(1, a.Length / 100); double s = 0; for (int i = a.Length - k; i < a.Length; i++) s += a[i]; return (float)(s / k); }
        }
        static string F(double v, string form = "0.00") { return v.ToString(form, System.Globalization.CultureInfo.InvariantCulture); }
        const string Head = "place                               | switch turned                                   | pictures | ms a picture | a second | slowest 1% ms | longest ms | main thread ms | render thread ms | graphics card ms | draw calls | set passes | triangles | garbage KB | ms saved | as it is around | they apart | draw calls around";
        void Row(string place, string what, Count c, Count before, Count after)
        {
            float longest, worst = c.Worst(out longest), mean = c.Mean; int n = Mathf.Max(1, c.n); string T(double v) { return c.timed == 0 ? "-" : F(v / c.timed); } bool sw = before != null && after != null; float round = sw ? (before.Mean + after.Mean) / 2 : 0;
            rows.Add(place.PadRight(35) + " | " + what.PadRight(47) + " | " + c.n.ToString().PadLeft(8) + " | " + F(mean).PadLeft(12) + " | " + (mean > 0 ? F(1000 / mean, "0.0") : "-").PadLeft(8) + " | " + F(worst).PadLeft(13) + " | " + F(longest).PadLeft(10) + " | " + T(c.main).PadLeft(14) + " | " + T(c.render).PadLeft(16) + " | " + (c.timed == 0 || c.card <= 0 ? "-" : F(c.card / c.timed)).PadLeft(16) + " | " + F(c.draws / n, "0").PadLeft(10) + " | " + F(c.passes / n, "0").PadLeft(10) + " | " + F(c.tris / n, "0").PadLeft(9) + " | " + F(c.garbage / n / 1024, "0.0").PadLeft(10)
                + " | " + (sw ? F(round - mean) : "").PadLeft(8) + " | " + (sw ? F(round) : "").PadLeft(15) + " | " + (sw ? F(Mathf.Abs(before.Mean - after.Mean)) : "").PadLeft(11) + " | " + (sw ? F((before.draws / Mathf.Max(1, before.n) + after.draws / Mathf.Max(1, after.n)) / 2, "0") : "").PadLeft(17));
        }
        void Write(bool whole)
        {
            var b = new System.Text.StringBuilder(); b.AppendLine("Spire: Floor One, measured " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + (whole ? "" : "   (NOT FINISHED: written while it runs)"));
            b.AppendLine("In the Unity editor (" + Application.unityVersion + "): a finished build is faster, so compare these numbers with each other, not with a build."); b.AppendLine(SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsMemorySize + " MB, " + SystemInfo.graphicsDeviceType + "), " + SystemInfo.processorType + ", picture " + Screen.width + " x " + Screen.height + ", quality " + Gfx.Grade + " (0 light to 3 highest, 4 by hand), render scale " + Gfx.Sharp + ", edges " + Gfx.Samples + "x, shadows " + wasShadow + " (0 off, 1 hard, 2 soft) in " + Gfx.Slices + " slices to " + Gfx.Far + " m, ray tracing " + (Rays.On ? "on" : "off") + ", DLSS " + (Dlss.On ? "on" : "off") + ".");
            b.AppendLine((auto ? "Started from Unity's menu, with " + who + " (in robot mode the game gives him a fresh bag, so he wears the first outfit of his class). " : "Started with the button in the dev menu. ") + "As the player has set it: V-Sync " + wasSync + ", frame limit " + (Set.Limit == 0 ? "none" : Set.Limit.ToString()) + ".");
            b.AppendLine("Unity's window in front when it began: " + (front ? "yes" : "NO") + "; pictures counted while it was not in front: " + away + " of " + counted + "." + (away > 0 || !front ? " Behind other windows Unity may wait between pictures: then trust \"main thread ms\" and \"graphics card ms\" more than \"ms a picture\"." : ""));
            b.AppendLine("V-Sync and the frame limit are off while it measures, and the keeper of the frame rate changes nothing. The weather stands still at noon; other players are not shown. Nothing is saved.");
            b.AppendLine(Everything ? "THE WHOLE RUN (Spire > Measure everything)." : "THE SHORT RUN: what is answered is left out (clouds, simple room shadows, menu frames, people in pieces, their photographs, the probe). Spire > Measure everything runs those too."); b.AppendLine("Each place: wait until the draw calls stand still, then " + Long + " s as it is. Then every switch for " + Short + " s BETWEEN two counts of " + Short + " s as it is, one before and one after: \"as it is around\" is the mean of those two, \"they apart\" how far the two lie from each other (that is the noise and the drift of the place itself), \"ms saved\" is \"as it is around\" minus the time with the switch. Above 0 the switch helps; a saving smaller than \"they apart\" says nothing. The rows \"People in pieces (the old way)\" and \"Wood: the old lines\" turn something OFF that is on: there a number BELOW 0 says how much the new way brings. The wood stood at position " + wasFast + " (0 the old lines, 1 the quicker way).");
            b.AppendLine("main thread, render thread, graphics card: as Unity's FrameTimingManager tells them; \"-\" where it tells nothing. garbage: memory thrown away in a picture. People not drawn: every skinned body hidden (hero, people, beasts); they still move, so this shows what drawing them costs.");
            b.AppendLine("How to read it: where \"graphics card ms\" is near \"ms a picture\", the card is the limit; where \"main thread ms\" is, the processor is."); b.AppendLine();
            b.AppendLine(Head); b.AppendLine(new string('-', Head.Length)); string last = null; foreach (var r in rows) { string p = r.Substring(0, 35); if (last != null && p != last) b.AppendLine(); last = p; b.AppendLine(r); }
            if (looks.Count > 0)
            {
                b.AppendLine(); b.AppendLine("DO THE MENU FRAMES LOOK THE SAME IN ONE PIECE? The game held still and the world not drawn (black behind the screen texts), the screen photographed and compared dot by dot (a dot differs if one of its colours is more than 2 of 255 off). The first line of each place is two pictures as it is: what changes by itself. If the next two lines show no more dots than that, and in the same corner, the frames look the same. The lines that begin with \"people\" are the same test for people drawn in one piece against in pieces, at one moment (time runs ten thousand times slower meanwhile, and DLSS is off for it, or the whole picture trembles). The pictures: " + Shots + ".");
                b.AppendLine("place                  | compared                                     | dots off  | of        | largest | where (from the top left)"); foreach (var s in looks) if (s != "") b.AppendLine(s); if (keepSays != "") b.AppendLine(keepSays);
            }
            if (probed.Count > 0) { b.AppendLine(); b.AppendLine("A PROBE: can Unity's GUI be drawn into a picture of our own, and what do its shaders leave there? (for the cure of the screen texts; Otto reads these numbers)"); foreach (var s in probed) b.AppendLine("  " + s); }
            foreach (var q in jerks) b.AppendLine(q);
            if (parts.Count > 0) { b.AppendLine(); b.AppendLine("The lists below: for " + Split + " s at each place every mark of Unity's profiler is read on the main thread, and the " + Lines + " longest are written, with all of our own (they begin with \"Spire\" and have a star). Marks lie inside one another (PlayerLoop holds nearly everything; a script's Update holds our marks), so the lines do NOT add up. EditorLoop is the Unity editor itself and is not there in a build. Names ending in \"[Invoke]\" are one script's Update, LateUpdate or OnGUI."); foreach (var s in parts) b.AppendLine(s); }
            b.AppendLine(); foreach (var s in notes) b.AppendLine("note: " + s); if (errors > 0) b.AppendLine("note: " + errors + " errors came to the console while it ran, " + heardOrder.Count + " different ones:"); for (int i = 0; i < heardOrder.Count; i++) b.AppendLine("   " + heard[heardOrder[i]] + " times, first at \"" + heardAt[i] + "\": " + heardOrder[i]); if (whole) b.AppendLine("finished.");
            System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllText(File, b.ToString());
        }

        // ---- the end: everything as it was ----
        void End()
        {
            if (done) return; done = true; Says = ""; if (counting != null) counting.Free(); FreeMarks(); HudCost.On = false; GuiProbe.End(); if (heldTime >= 0) { Time.timeScale = heldTime; heldTime = -1; } Dark(false); if (dlssWas >= 0) { Dlss.Mode = dlssWas; dlssWas = -1; Gfx.Apply(); } Application.runInBackground = wasBack;
            if (auto)
            {
                // from Unity's menu: the settings back, the table, and out of Play. Robot mode stays on to the last, so that leaving saves nothing either; the next start of the game switches it off
                if (armed) { Switches(); Game.God = wasGod; Lean.Still = wasStill; Menus.Force = wasForce; Game.NoHud = wasNoHud; Dev.NoText = wasNoText; Dev.Speed = wasSpeed; Gfx.Sync = wasSync; Application.targetFrameRate = wasCap; Cam.Watch = null; Gfx.Apply(); }
                try { Write(!stop && !broke); } catch (System.Exception e) { Debug.LogException(e); }
                Debug.Log("Spire: " + (broke ? "measuring broke off with a fault" : stop ? "measuring was stopped" : "measured") + ". The table is in " + File); UnityEditor.EditorApplication.isPlaying = false; Destroy(gameObject); return;
            }
            Switches(); Game.God = wasGod; Lean.Still = wasStill; Menus.Force = wasForce; Game.NoHud = wasNoHud; Dev.NoText = wasNoText; Dev.Speed = wasSpeed; Gfx.Sync = wasSync; Application.targetFrameRate = wasCap; Cam.Watch = null; Gfx.Apply(); /* also puts V-Sync back */
            try { Write(!stop && !broke); } catch (System.Exception e) { Debug.LogException(e); }
            // hero, bag and quests anew from what is saved, and back to where he stood
            In.Robot = false; var G = Game.I; G.Reload(); Game.Next = null; /* Reload may ask for the roster in the next picture */ G.ToCity(); Menus.Open(Win.None); if (Game.Now == Mode.City && G.hero != null) { var p = wasAt; G.Keep(ref p); G.hero.pos = p; G.hero.a = wasYaw; G.hero.rig.Still(); Cam.Yaw = wasCamYaw; Cam.Pitch = wasCamPitch; if (Isle.I) Isle.I.Jumped = true; Hud.Note(broke ? "Measuring broke off with a fault. What it had is in " + File : stop ? "Measuring stopped. What it had is in " + File : "Measured. The table is in " + File, 6); }
            Destroy(gameObject);
        }
    }
#else
    public static class Measure { public const string File = ""; public const bool On = false, Can = false; public static string Says = ""; public static bool Everything; public static void Go(bool everything = false) { } }
#endif
}
