// The skeleton of heroes and creatures: 29 numbers make a pose, and every joint is drawn to it on a damped spring.
// 0-3 hips (lift, turn x y z), 4-6 chest, 7-9 head, 10-12 right arm, 13 elbow, 14-16 left arm, 17 elbow,
// 18-20 right leg, 21 knee, 22-24 left leg, 25 knee, 26-28 weapon
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public partial class Rig
    {
        public readonly Transform root; public readonly Transform[] b = new Transform[17];
        public readonly float[] cur = new float[29]; readonly float[] vel = new float[29];
        readonly List<Renderer> looks = new List<Renderer>(); readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public float scale = 1, phase; float thigh = .44f, shin = .45f, rate = 14; public bool twin, freeLeft; public float squashAdd;
        Transform[] hb; readonly List<Renderer> arms = new List<Renderer>(), worn = new List<Renderer>(); Look look; bool fem, armed = true; public Way way; public string cls; Fit fit; public bool Air, Busy; public float legs = 1, thighK = 1, hipK = 1;
        // what a blow or a change of pace does to a body: springs for the lean, the chest, the head and the pressing together
        readonly float[] sp = new float[10], sv = new float[10]; Vector3 lastAt, lastV; bool placed;
        const float Deg = Mathf.Rad2Deg;

        public Rig(string name, float scale, float wide, float[] start)
        {
            this.scale = scale; root = new GameObject(name).transform; root.localScale = Vector3.one * scale;
            for (int i = 0; i < 17; i++) b[i] = new GameObject("bone" + i).transform;
            Link(0, -1, new Vector3(0, .94f, 0)); Link(1, 0, new Vector3(0, .1f, 0)); Link(2, 1, new Vector3(0, .58f, .01f));
            Link(3, 1, new Vector3(.2f * wide, .42f, 0)); Link(4, 3, new Vector3(0, -.28f, 0)); Link(5, 1, new Vector3(-.2f * wide, .42f, 0)); Link(6, 5, new Vector3(0, -.28f, 0));
            Link(7, 0, new Vector3(.095f * wide, -.03f, 0)); Link(8, 7, new Vector3(0, -.44f, 0)); Link(9, 0, new Vector3(-.095f * wide, -.03f, 0)); Link(10, 9, new Vector3(0, -.44f, 0));
            Link(11, 4, new Vector3(0, -.31f, 0)); Link(12, 0, new Vector3(0, .06f, -.13f)); Link(13, 0, new Vector3(.1f, .06f, 0)); Link(14, 0, new Vector3(-.1f, .06f, 0)); Link(15, 6, new Vector3(0, -.31f, 0)); Link(16, 0, new Vector3(0, .06f, .12f));
            for (int i = 0; i < 29; i++) cur[i] = start[i];
        }
        /// a sculpted lord in place of the old body; false when there is none for this floor
        /// a sculpted body in another colour
        static readonly Dictionary<string, Material> coats = new Dictionary<string, Material>(); public void Coat(Color c, float k) { var r = beast.skin; if (!r || !r.sharedMaterial) return; string n = r.sharedMaterial.name + ColorUtility.ToHtmlStringRGB(c) + k; Material m; if (!coats.TryGetValue(n, out m) || !m) { coats[n] = m = new Material(r.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave }; m.SetVector("_Coat", new Vector4(c.r, c.g, c.b, k)); } r.sharedMaterial = m; }
        public Beast beast; public bool WearBeast(string theme) { beast = Beast.Make(theme, this); if (beast == null) return false; looks.Add(beast.skin); return true; }
        void Link(int i, int up, Vector3 at) { b[i].SetParent(up < 0 ? root : b[up], false); b[i].localPosition = at; }

        public void Wear(List<Part> parts)
        {
            foreach (var p in parts) { var g = Geo.Put(p.mesh, b[Mathf.Clamp(p.bone, 0, 16)], p.at); g.transform.localRotation = p.turn; g.transform.localScale = p.size; looks.Add(g.GetComponent<Renderer>()); }
        }
        // ---- somebody: a hero, a guest, one of the townspeople, another player. The body, the hair and the outfit are those of People; this skeleton only says how they hold themselves ----
        /// without the outfit, while a body is being shaped
        public static bool Plain; /// what it wears, six codes (Gear.Code); null: the outfit its class begins with
        public int[] Outfit; /// the outfit by its name (Resources/SpireWear), if it does not come out of a bag
        public string Gown; /// who it is; without this somebody is thought up from the short look
        public System.Func<PersonLook> Who; public Figure man;
        /// moving without a blow, a ride or a gesture: then the recorded steps of People are used for all of the body (Free) or only for the legs (Steps), while the pose carries the weapon
        public bool Free, Steps, Side; public float Up, UpV; /// the move that is being struck, and how far it is (seconds): then its recording (Resources/SpirePeople/fights) leads the whole body. Said anew before every Set
        public string Blow; public float BlowT; /// armed and standing, nothing else to do: the stance of the recordings instead of the old one
        public bool Ready; /// how far the recording carries the body forward in this picture (metres)
        public float Ahead { get { return fighter != null && fighter.On ? fighter.Ahead : 0; } } Fighter fighter; float struck, held; string blowWas; bool flung; float upper_; Quaternion[] mine; public bool Striking { get { return fighter != null && fighter.On; } } float free, steps; static readonly int[] Over = { -1, 0, 1, 1, 3, 1, 5, 0, 7, 0, 9, 8, 10 };
        int hips, spine, chest, upper, neck, head; readonly int[] cla = new int[2], arm = new int[2], fore = new int[2], hand = new int[2], leg = new int[2], calf = new int[2], foot = new int[2], toes = new int[2], mid = new int[2]; readonly Quaternion[] qa = new Quaternion[2], qf = new Quaternion[2], qh = new Quaternion[2], ql = new Quaternion[2], qc = new Quaternion[2]; readonly Vector3[] palm = new Vector3[2], grip = new Vector3[2]; Vector3 hipAt; Quaternion[] nr; Vector3 nHip; Quaternion rootWas; Vector3 atWas; bool drawn; float clock;
        public static float Soft = 1;
        // ---- a dodge: the game says when it begins and which way it goes (0: where the figure looks); the recording does the rest and runs out by itself, unless a blow or a wound cuts it short ----
        Quaternion[] shape, begun; Vector3 shapeHip, begunHip; float shapeYaw, begunYaw, begunFor = 1, inHand; bool hops; float? asked; readonly Quaternion[] kept = new Quaternion[4], keep = new Quaternion[4]; bool wasDash; Vector3 dashAt;
        public void Dodge(float rel) { asked = rel; } public void Halt() { asked = null; if (man != null && man.walk != null) man.walk.Halt(); } public bool Rolling { get { return asked.HasValue || man != null && man.walk != null && man.walk.Rolling; } }
        /// the same for somebody whose game only says that he is dodging: which way, his steps tell. face: where he looks while he does
        public void Dashing(bool on, Vector3 at, float face) { if (on && !wasDash) { var d = at - dashAt; d.y = 0; if (d.magnitude > .03f) { wasDash = true; Dodge(Mathf.Atan2(d.x, d.z) - face); } } else if (!on) wasDash = false; dashAt = at; }
        /// whether a pose that came from elsewhere is only the stance of the class, and not a guard or a gesture
        /// does this figure of another player stand at ease, or does it sit, bow or play an emote?
        public bool Eases(float[] p) { if (way == null || !way.ok) return false; if (calm == null || calmOf != way) { calm = new float[46][]; for (int k = 0; k < calm.Length; k++) calm[k] = way.Ease(k / 3f); calmOf = way; } for (int k = 0; k < calm.Length; k++) { bool same = true; for (int i = 3; i < 28 && same; i++) same = Mathf.Abs(p[i] - calm[k][i]) < .28f; if (same) return true; } return false; } float[][] calm; Way calmOf;
        public bool Rests(float[] p) { if (way == null || !way.ok) return false; for (int i = 10; i < 18; i++) if (Mathf.Abs(p[i] - way.ready[i]) > .42f) return false; return true; }
        void Roll(float dt)
        {
            var f = man; float yaw = root.eulerAngles.y * Mathf.Deg2Rad; if (Blow != null) Halt(); if (asked.HasValue) { if (shape != null && shape.Length == f.rot.Length) { if (begun == null || begun.Length != shape.Length) begun = new Quaternion[shape.Length]; System.Array.Copy(shape, begun, shape.Length); begunHip = shapeHip; begunYaw = Mathf.DeltaAngle(yaw * Deg, shapeYaw * Deg) * Mathf.Deg2Rad; begunFor = 0; for (int i = 0; i < 4; i++) keep[i] = kept[i]; } inHand = 1; hops = Mathf.Cos(asked.Value) <= .5f; if (fighter != null) { if (fighter.On) fighter.End(); struck = held = 0; } f.walk.Tumble(asked.Value); asked = null; }
            if (f.walk.Rolling) { Free = Steps = true; free = steps = 1; Ready = false; }
        }
        // out of the pose in which it stood, and what it holds stays in the hand as it lay there
        void Rolled(float dt)
        {
            var f = man; float S = f.size; if (begunFor < 1) { begunFor += dt / .10f; if (begunFor < 1) { float k = 1 - Smooth(0, 1, begunFor); var y = Quaternion.Euler(0, begunYaw * k * Deg, 0); f.at[hips] = y * Vector3.Lerp(f.at[hips], begunHip, k); for (int i = 0; i < f.rot.Length; i++) f.rot[i] = y * Quaternion.Slerp(f.rot[i], begun[i], k); for (int i = 1; i < f.rot.Length; i++) f.Chain(i); } }
            if (inHand <= 0) return; if (!f.walk.Rolling) { inHand -= dt / .20f; if (inHand <= 0) { inHand = 0; return; } } float g = Smooth(0, 1, inHand);
            // springing away, the arms keep the guard they had
            if (hops && begun != null && begun.Length == f.rot.Length) for (int s = 0; s < 2; s++) { var q = f.rot[upper] * Quaternion.Inverse(begun[upper]); foreach (int i in new[] { cla[s], arm[s], fore[s], hand[s] }) { f.rot[i] = Quaternion.Slerp(f.rot[i], q * begun[i], .72f * g); f.Chain(i); } for (int i = 1; i < f.rot.Length; i++) if (f.walk.IsFinger(i)) { f.rot[i] = f.rot[f.body.up[i]] * f.walk.Bend(i); f.Chain(i); } }
            // nothing goes through the floor
            float low = 0, floor = -Mathf.Max(0, Up) / S; for (int s = 0; s < 2; s++) { low = Mathf.Max(low, floor + f.J[foot[s]].y * .55f - f.at[foot[s]].y); low = Mathf.Max(low, floor + f.J[toes[s]].y - f.at[toes[s]].y); low = Mathf.Max(low, floor + .03f - f.at[hand[s]].y); } low = Mathf.Max(low, Mathf.Max(floor + .10f - f.at[hips].y, floor + .07f - f.at[head].y)); if (low > 0) for (int i = 0; i < f.at.Length; i++) f.at[i].y += low * g;
            if (!armed) return; float ground = root.position.y - Mathf.Max(0, Up), far = cls == "blade" || cls == "necro" ? 1.5f : cls == "archer" ? .75f : cls == "brawl" || cls == "ironfist" ? .3f : 1.05f;
            for (int s = 0; s < 2; s++) { var e = b[s == 0 ? 4 : 6]; var w = b[s == 0 ? 11 : 15]; var wr = w.rotation; e.SetPositionAndRotation(root.TransformPoint(f.at[fore[s]] * S), Quaternion.Slerp(e.rotation, root.rotation * f.rot[fore[s]] * keep[2 + s], g)); var wp = root.TransformPoint((f.at[hand[s]] + f.rot[hand[s]] * palm[s]) * S); wr = Quaternion.Slerp(wr, root.rotation * f.rot[hand[s]] * keep[s], g);
                // nor does the blade: it turns in the fist until it lies along the ground
                var d = wr * Vector3.forward; float y = Mathf.Clamp((ground + .05f - wp.y) / far, -1, .9f); if (d.y < y) { var flat = new Vector3(d.x, 0, d.z); if (flat.sqrMagnitude < 1e-5f) flat = root.rotation * Vector3.back; flat = flat.normalized * Mathf.Sqrt(1 - y * y); wr = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(d, new Vector3(flat.x, y, flat.z)), g) * wr; } w.SetPositionAndRotation(wp, wr); }
        }
        void Shape() { var f = man; if (shape == null || shape.Length != f.rot.Length) shape = new Quaternion[f.rot.Length]; System.Array.Copy(f.rot, shape, shape.Length); shapeHip = f.at[hips]; shapeYaw = root.eulerAngles.y * Mathf.Deg2Rad; if (inHand <= 0) for (int s = 0; s < 2; s++) { kept[s] = Quaternion.Inverse(root.rotation * f.rot[hand[s]]) * b[s == 0 ? 11 : 15].rotation; kept[2 + s] = Quaternion.Inverse(root.rotation * f.rot[fore[s]]) * b[s == 0 ? 4 : 6].rotation; } }
        public bool WearHero(string cls, bool fem, Look l)
        {
            if (distant != null) distant.Apart(); /* KIT-ONE */
            if (stage > 0) { if (man != null && man.wear != null) man.wear.Shape(); stage = 0; root.gameObject.SetActive(true); }
            Lean.Lap(""); this.cls = cls; this.fem = fem; look = l; if (way == null) way = new Way(cls, fem); var who = Who != null ? Who() : People.From(l, fem); Lean.Lap("look"); string gown = Plain ? "" : !string.IsNullOrEmpty(Gown) ? Gown : Gowns.Of(cls, Outfit);
            try { if (man == null) man = new Figure(who, root); else man.Wear(who); Lean.Lap(""); man.Dress(gown); Dyes.On(man, Outfit); man.held = man.walk != null; } catch (System.IO.FileNotFoundException e) { Debug.LogException(e); man = null; return false; }
            Ends(); return true;
        }
        void Ends() { Lean.Lap("helmet"); foreach (var r in worn) looks.Remove(r); worn.Clear(); worn.AddRange(man.Renderers); looks.AddRange(worn); if (lit) foreach (var r in worn) r.SetPropertyBlock(block); Measure(); Lean.Lap("measure"); drawn = false; belt = null; if (!armed && tome != null) tome.skin.enabled = true; }
        /// the same, but in small steps, one of them for each picture, so that the game never stops for it. Until then nobody is to be seen: Fitting says so and does the next step
        int stage; PersonLook soonWho; string soonGown; Garb.Plan soonDye; static int soonAt = -1;
        public void WearSoon(string cls, bool fem, Look l, Garb.Plan dye = null)
        {
            this.cls = cls; this.fem = fem; look = l; if (way == null) way = new Way(cls, fem); soonWho = Who != null ? Who() : People.From(l, fem); soonGown = Plain ? "" : !string.IsNullOrEmpty(Gown) ? Gown : Gowns.Of(cls, Outfit); soonDye = dye; stage = 1; root.gameObject.SetActive(false);
        }
        void Next()
        {
            if (Calm.Busy && !Loading.Room) return; // Juno: no step of dressing in the picture after a long one (Calm.cs)
            if (Calm.On ? !Calm.Left() : soonAt == Time.frameCount && !Loading.Room) return; soonAt = Time.frameCount; Lean.Lap(""); // Juno: by the clock, about 2 ms of dressing a picture for everybody together; with the switch off one step a picture as before
            long until = Calm.Until(); var mark_ = stageMark[Mathf.Clamp(stage, 1, 5) - 1]; mark_.Begin();
            try
            {
                // Juno: the body in parts (People.cs, Figure.More); the look goes on it when it is through. Switch off: in one go as before
                if (stage == 1 && Calm.On) { if (making == null) making = new Figure(fem, root); if (making.More(until)) return; string h = soonWho.hair; soonWho.hair = ""; try { making.Wear(soonWho); } finally { soonWho.hair = h; } man = making; making = null; }
                else if (stage == 1) { string h = soonWho.hair; soonWho.hair = ""; try { man = new Figure(soonWho, root); } finally { soonWho.hair = h; } } else if (stage == 2) man.Wear(soonWho); else if (stage == 3) { int bar = soonGown.IndexOf('|'); if (!WearData.Warm(bar < 0 ? soonGown : soonGown.Substring(0, bar), fem)) return; man.Dress(soonGown, true); Dyes.On(man, Outfit); } else if (stage == 4) { if (man.wear != null) man.wear.Shape(); man.held = man.walk != null; }
                else { Ends(); if (soonDye != null) Dye(soonDye); stage = 0; return; } stage++;
            }
            catch (System.IO.FileNotFoundException e) { Debug.LogException(e); man = null; stage = 0; WearPlain(new Color(.45f, .35f, .5f), look.skin); }
            finally { mark_.End(); Calm.Done(); /* Juno: what this step took counts against the picture's 2 ms */ }
        }
        /// takes on the look and the outfit once more, after either has changed
        public void Again() { WearHero(cls, fem, look); }
        // the skeleton is given the measures of the body, so that a pose means the same to both
        void Measure()
        {
            var f = man; var J = f.J; float S = f.size; System.Func<string, int> B = f.body.Bone; hips = B("Hips"); spine = B("Spine"); chest = B("Chest"); upper = B("UpperChest"); neck = B("Neck"); head = B("Head"); var down = Vector3.down;
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "Right" : "Left"; cla[i] = B(s + "Shoulder"); arm[i] = B(s + "UpperArm"); fore[i] = B(s + "LowerArm"); hand[i] = B(s + "Hand"); mid[i] = B(s + "MiddleProximal"); leg[i] = B(s + "UpperLeg"); calf[i] = B(s + "LowerLeg"); foot[i] = B(s + "Foot"); toes[i] = B(s + "Toes");
                qa[i] = Quaternion.FromToRotation(J[fore[i]] - J[arm[i]], down); qf[i] = Quaternion.FromToRotation(J[hand[i]] - J[fore[i]], down); qh[i] = Quaternion.FromToRotation(J[mid[i]] - J[hand[i]], down); ql[i] = Quaternion.FromToRotation(J[calf[i]] - J[leg[i]], down); qc[i] = Quaternion.FromToRotation(J[foot[i]] - J[calf[i]], down); palm[i] = (J[mid[i]] - J[hand[i]]) * .80f + new Vector3(0, -.024f / S, .004f);
            }
            float L1 = (J[calf[0]] - J[leg[0]]).magnitude * S, L2 = (J[foot[0]] - J[calf[0]]).magnitude * S, an = J[foot[0]].y * S, top = L1 + L2 + an + .03f, F = (J[hand[0]] - J[fore[0]]).magnitude * S, U = (J[fore[0]] - J[arm[0]]).magnitude * S; thigh = L1; shin = L2 + an - .03f; var m = (J[leg[0]] + J[leg[1]]) / 2; var o = new Vector3(0, top - .03f, 0) - m * S; hipAt = (J[hips] - m) + new Vector3(0, -.03f / S, 0);
            if (hb == null) { hb = new Transform[13]; for (int i = 0; i < 13; i++) hb[i] = i < 11 ? b[i] : new GameObject("foot" + i).transform; hb[11].SetParent(b[8], false); hb[12].SetParent(b[10], false); } var c = new Vector3(0, top + .1f, 0);
            b[0].localPosition = new Vector3(0, top, 0); b[1].localPosition = new Vector3(0, .1f, 0); b[2].localPosition = J[head] * S + o - c; b[2].localScale = Vector3.one; for (int i = 0; i < 2; i++) { int s = i == 0 ? 3 : 5, g = i == 0 ? 7 : 9; b[s].localPosition = J[arm[i]] * S + o - c; b[s + 1].localPosition = new Vector3(0, -U, 0); upper_ = U; b[i == 0 ? 11 : 15].localPosition = grip[i] = new Vector3(0, -F - (palm[i].magnitude) * S * .98f, 0); b[g].localPosition = new Vector3((J[leg[i]].x - m.x) * S, -.03f, 0); b[g + 1].localPosition = new Vector3(0, -L1, 0); hb[11 + i].localPosition = new Vector3(0, -L2, 0); hb[11 + i].localRotation = Quaternion.identity; }
            legs = (L1 + L2 + an) / 1.02f; Around(o, top);
        }
        // how thick this body is in this outfit, for arms at rest and feet on the ground (Fit)
        void Around(Vector3 o, float top)
        {
            var f = man; float S = f.size; int nb = f.J.Length; var to = new int[nb]; for (int i = 0; i < nb; i++) { string n = f.body.names[i]; bool R = n.StartsWith("Right"); to[i] = n == "Hips" || n == "Spine" ? 0 : n == "Chest" || n == "UpperChest" || n.EndsWith("Shoulder") ? 1 : n == "Neck" || n == "Head" ? 2 : n.EndsWith("UpperLeg") ? R ? 7 : 9 : n.EndsWith("LowerLeg") ? R ? 8 : 10 : n.EndsWith("Foot") || n.EndsWith("Toes") ? R ? 11 : 12 : R ? 3 : 5; }
            var P = new List<Vector3>(30000); var W = new List<BoneWeight>(30000); var J = new Vector3[13]; J[0] = new Vector3(0, top, 0); J[1] = J[0] + new Vector3(0, .1f, 0); for (int i = 2; i < 13; i++) J[i] = J[Over[i]] + hb[i].localPosition; System.Action<Vector3, int> add = (p, bone) => { int t = to[bone]; if (t == 3 || t == 5 || t == 2) return; P.Add(t > 10 ? J[t] + (p - f.J[bone == toes[0] ? foot[0] : bone == toes[1] ? foot[1] : bone]) * S : p * S + o); W.Add(new BoneWeight { boneIndex0 = t, weight0 = 1 }); };
            var v = f.Places; var w = f.wear; for (int i = 0; i < v.Length; i += 6) if (w == null || !w.d.hid[i]) add(v[i], f.body.W[i].boneIndex0); if (w != null) for (int i = 0; i < w.d.nw; i += 4) add(w.at[i], w.d.W[w.d.rep[i]].boneIndex0); fit = new Fit(P.ToArray(), W.ToArray(), Over, J, new List<Vector3[]>());
        }
        /// lays the body over the skeleton: called at the end of every picture
        public void Drive(float dt)
        {
            var f = man; if (f == null || !root) return; WaltzIn(dt); UmbraIn(dt); GraceIn(dt); TroupeIn(dt); var J = f.J; var at = f.at; var rot = f.rot; float S = f.size; int n = J.Length; var back = Quaternion.Inverse(root.rotation); clock += dt; f.over = Mathf.Max(0, Up); Roll(dt); float k = dt > 0 ? 1 - Mathf.Exp(-11 * dt) : 1; free += ((Free ? 1 : 0) - free) * k; steps += ((Free || Steps ? 1 : 0) - steps) * k; if (free < .004f) free = 0; if (steps < .004f) steps = 0; if (free > .996f) free = 1; if (steps > .996f) steps = 1;
            // the recorded steps, if they have a say
            bool walks = steps > 0 || Free || Steps; if (walks) { if (nr == null || nr.Length != n) nr = new Quaternion[n]; float yaw = root.eulerAngles.y * Mathf.Deg2Rad; Lean.Steps.Begin(); f.walk.Tall = armed && cls == "warlock" && !Fighter.Old ? 1 : 0; f.walk.Follow(root.position - new Vector3(0, Up, 0), yaw, Up, UpV, Side, dt); Lean.Steps.End(); if (dt > 0 || !drawn) { System.Array.Copy(rot, nr, n); nHip = at[hips]; nHip.y -= Up / S; } }
            /* Otto 4/03: two small helpers of this method. They were made anew as objects for every person in every picture; written like this they cost nothing */ Quaternion T(int i) { return back * b[i].rotation; } Vector3 I(Vector3 p) { return root.InverseTransformPoint(p) / S; } Quaternion R0 = T(0), R1 = T(1), R2 = T(2); Vector3 H = I(b[0].position) + R0 * hipAt;
            rot[hips] = walks ? Quaternion.Slerp(R0, nr[hips], steps) : R0; at[hips] = walks ? Vector3.Lerp(H, nHip, steps) : H; rot[spine] = Quaternion.Slerp(R0, R1, .30f); rot[chest] = Quaternion.Slerp(R0, R1, .65f); rot[upper] = R1; rot[neck] = Quaternion.Slerp(R1, R2, .5f); rot[head] = R2; if (free > 0) for (int e = 0; e < 5; e++) { int i = e == 0 ? spine : e == 1 ? chest : e == 2 ? upper : e == 3 ? neck : head; rot[i] = Quaternion.Slerp(rot[i], nr[i], free); }
            f.Chain(spine); f.Chain(chest); f.Chain(upper); f.Chain(neck); f.Chain(head);
            for (int i = 0; i < 2; i++)
            {
                int g = i == 0 ? 7 : 9; rot[leg[i]] = T(g) * ql[i]; rot[calf[i]] = T(g + 1) * qc[i]; var Rf = back * hb[11 + i].rotation; rot[foot[i]] = Rf; var fw = Rf * Vector3.forward; float bend = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(-fw.y, -1, 1)), 0, .8f) * (Air ? .3f : .85f); rot[toes[i]] = Rf * Quaternion.Euler(-bend * Deg, 0, 0); if (steps > 0) { int q = leg[i]; rot[q] = Quaternion.Slerp(rot[q], nr[q], steps); q = calf[i]; rot[q] = Quaternion.Slerp(rot[q], nr[q], steps); q = foot[i]; rot[q] = Quaternion.Slerp(rot[q], nr[q], steps); q = toes[i]; rot[q] = Quaternion.Slerp(rot[q], nr[q], steps); } f.Chain(leg[i]); f.Chain(calf[i]); f.Chain(foot[i]); f.Chain(toes[i]);
                // the arm: the wrist goes where the skeleton has it, the elbow to the side where the skeleton has it
                int s = i == 0 ? 3 : 5, w = i == 0 ? 11 : 15; Quaternion Ru = T(s), Rl = T(s + 1); Vector3 shoulder = I(b[s].position), elbow = I(b[s + 1].position), wrist = elbow + Rl * new Vector3(0, -(J[hand[i]] - J[fore[i]]).magnitude, 0); var up = Vector3.Dot((elbow - shoulder).normalized, R1 * Vector3.up); rot[cla[i]] = rot[upper] * Quaternion.Euler(0, 0, (i == 0 ? 1 : -1) * 20 * Smooth(-.15f, 1, up)); f.Chain(cla[i]); f.Chain(arm[i]); var c = at[arm[i]]; var off = (c - shoulder) * steps; wrist += off; elbow += off;
                rot[arm[i]] = Ru * qa[i]; rot[fore[i]] = Rl * qf[i]; float a1 = (J[fore[i]] - J[arm[i]]).magnitude, a2 = (J[hand[i]] - J[fore[i]]).magnitude; var d = wrist - c; float D = Mathf.Clamp(d.magnitude, Mathf.Abs(a1 - a2) + .01f, (a1 + a2) * .9985f); if (d.sqrMagnitude > 1e-6f) { d.Normalize(); float x = (a1 * a1 - a2 * a2 + D * D) / (2 * D), y = Mathf.Sqrt(Mathf.Max(0, a1 * a1 - x * x)); var q = elbow - c; q -= d * Vector3.Dot(q, d); if (q.sqrMagnitude < 1e-7f) { q = Ru * Vector3.back; q -= d * Vector3.Dot(q, d); } var e = c + d * x + q.normalized * y; rot[arm[i]] = Quaternion.FromToRotation(rot[arm[i]] * (J[fore[i]] - J[arm[i]]), e - c) * rot[arm[i]]; rot[fore[i]] = Quaternion.FromToRotation(rot[fore[i]] * (J[hand[i]] - J[fore[i]]), c + d * D - e) * rot[fore[i]]; }
                // the wrist follows the weapon a little; the rest of the way the handle turns in the fist
                var turn = Quaternion.identity; if (armed && arms.Count > 0) { turn = Quaternion.Inverse(Rl) * T(w); float an = Quaternion.Angle(Quaternion.identity, turn); if (an > 26) turn = Quaternion.Slerp(Quaternion.identity, turn, 26 / an); } rot[hand[i]] = rot[fore[i]] * Quaternion.Inverse(qf[i]) * turn * qh[i];
                if (free > 0) { int q = cla[i]; rot[q] = Quaternion.Slerp(rot[q], nr[q], free); q = arm[i]; rot[q] = Quaternion.Slerp(rot[q], nr[q], free); q = fore[i]; rot[q] = Quaternion.Slerp(rot[q], nr[q], free); q = hand[i]; rot[q] = Quaternion.Slerp(rot[q], nr[q], free); } f.Chain(arm[i]); f.Chain(fore[i]); f.Chain(hand[i]); b[w].position = root.TransformPoint((at[hand[i]] + rot[hand[i]] * palm[i]) * S); f.walk.Hold(1 - i, armed && arms.Count > 0 ? i == 0 || !freeLeft ? 1 : .85f : Air ? .5f : .38f, dt);
            }
            for (int i = 1; i < n; i++) if (f.walk.IsFinger(i)) { rot[i] = rot[f.body.up[i]] * f.walk.Bend(i); f.Chain(i); }
            Rolled(dt); SaddleIn(); Strike(dt); WaltzOut(dt); GraceOut(dt); TroupeOut(dt); float um = UmbraOut(dt); SaddleOut(); /* TWO: RigSaddle.cs, only for somebody who strikes from a horse */ /* her own recordings (Umbra.cs) bring the book along; without them it is held and read from as before */ if (tome != null && um < 1) Hang(dt); Shape(); if (tome != null && um < 1) Read(dt);
            if (tome != null && um < 1) Leaf(dt); UmbraBook(um, dt);
            // hair keeps its own place in the world while the body moves on
            if (f.hair != null) { var v = atWas - root.position; if (!drawn || v.magnitude > 1.2f) f.hair.fresh = true; else f.hair.Carry(back * rootWas, back * v / S); } drawn = true; atWas = root.position; rootWas = root.rotation; f.Pose(dt, clock); Free = Steps = Side = false; Up = UpV = 0; Blow = null;
        }
        // a blow: its recording takes over the body from one picture to the next, and gives it back when it is over
        // how the weapons lay in the hands in the last picture: a new move takes them over from there
        readonly Vector3[] layAt = new Vector3[2], fromAt = new Vector3[2]; readonly Quaternion[] lay = new Quaternion[2], from = new Quaternion[2]; bool taken;
        void Laid(bool begin) { for (int s = 0; s < 2; s++) { if (begin) { fromAt[s] = layAt[s]; from[s] = lay[s]; } else { var w = b[s == 0 ? 11 : 15]; var q = Quaternion.Inverse(man.rot[hand[s]]); lay[s] = q * (Quaternion.Inverse(root.rotation) * w.rotation); layAt[s] = q * (root.InverseTransformPoint(w.position) / man.size - man.at[hand[s]]); taken = true; } } }
        void Strike(float dt)
        {
            var f = man; int n = f.J.Length; var mv = Blow != null ? Blows.Find(cls, Blow) : Ready && armed ? Blows.Ready(cls) : null; Ready = false; if (mv != null) if (mv.stands) { Blow = mv.id; BlowT = fighter != null && fighter.On && blowWas == Blow ? fighter.T + dt : 0; } if (mv != null) { if (fighter == null || mine != f.rot) { fighter = new Fighter(f); mine = f.rot; struck = held = 0; } float yaw = root.eulerAngles.y * Mathf.Deg2Rad; if (!fighter.On || blowWas != Blow || BlowT < fighter.T - 1e-4f) { held = struck > .999f && held >= 1 ? 1 : 0; if (taken) Laid(true); fighter.Begin(cls, mv, yaw, struck > .999f); blowWas = Blow; } fighter.Step(root.position - new Vector3(0, Up, 0), yaw, BlowT, Up, dt); struck = 1; held = Mathf.Min(1, held + dt / (mv.stands ? .22f : .10f)); }
            else if (fighter != null) { if (fighter.On) fighter.End(); fighter.Rest(dt); struck = Mathf.Max(0, struck - dt / (steps > .3f || free > .3f ? .16f : .24f)); if (struck <= 0) { held = 0; } }
            bool away = fighter != null && fighter.Thrown; if (away != flung) { flung = away; foreach (var r in arms) if (r && (cls != "shield" || r.transform.parent == b[6])) r.enabled = armed && !away; }
            if (fighter == null || mine != f.rot) return; if (struck <= 0) { fighter.Seen(); Laid(false); return; } float k = struck * struck * (3 - 2 * struck), S = f.size; if (k >= .999f) for (int i = 0; i < n; i++) { f.rot[i] = fighter.rot[i]; f.at[i] = fighter.at[i]; } else { f.at[hips] = Vector3.Lerp(f.at[hips], fighter.at[hips], k); for (int i = 0; i < n; i++) f.rot[i] = Quaternion.Slerp(f.rot[i], fighter.rot[i], k); for (int i = 1; i < n; i++) f.Chain(i); }
            fighter.Seen();
            // the weapon goes with the hand, the shield and the iron with the forearm
            float h = k * held * held * (3 - 2 * held); for (int s = 0; s < 2; s++) { var e = b[s == 0 ? 4 : 6]; var w = b[s == 0 ? 11 : 15]; Vector3 wp = w.position; var wr = w.rotation; if (struck >= 1 && held < 1 && taken) { wp = root.TransformPoint((f.at[hand[s]] + f.rot[hand[s]] * fromAt[s]) * S); wr = root.rotation * f.rot[hand[s]] * from[s]; } if (k > 0) { var g = fighter.hold[2 + s]; e.SetPositionAndRotation(root.TransformPoint(f.at[fore[s]] * S), Quaternion.Slerp(e.rotation, root.rotation * g, h)); } w.SetPositionAndRotation(Vector3.Lerp(wp, root.TransformPoint((f.at[hand[s]] + f.rot[hand[s]] * Quaternion.Inverse(fighter.rot[hand[s]]) * (fighter.holdAt[s] - fighter.at[hand[s]])) * S), h), Quaternion.Slerp(wr, root.rotation * f.rot[hand[s]] * Quaternion.Inverse(fighter.rot[hand[s]]) * fighter.hold[s], h)); } Laid(false); if (cls == "archer") Level(mv, k, dt);
        }
        // a bow stands upright and looks at the target while it is drawn: along the longest side of its model the limbs, the string on the side of the archer
        float level, levelTo; Quaternion bowQ; bool bowKnown;
        void Level(Blows.Move mv, float k, float dt)
        {
            float to = 0; if (mv != null && mv.parts != null) { int i = 0; while (i < mv.parts.Length - 1 && BlowT >= mv.parts[i].t1) i++; string n = mv.parts[i].c.name; to = n.Contains("Draw_and") ? 1.15f : n.Contains("Archery") ? 1.5f : 0; } if (to > 0) levelTo = to; level += ((to > 0 ? 1 : 0) - level) * (1 - Mathf.Exp(-14 * dt)); if (level < .01f) return; var w = b[15];
            if (!bowKnown) { float most = 0; foreach (var r in arms) { if (!r || !r.transform.IsChildOf(w)) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var B = mf.sharedMesh.bounds; var e = B.size; float m = Mathf.Max(e.x, Mathf.Max(e.y, e.z)); if (m <= most) continue; most = m; int l = m == e.x ? 0 : m == e.y ? 1 : 2, o = (l + 1) % 3, q = (l + 2) % 3; if (e[q] > e[o]) o = q; Vector3 L = Vector3.zero, F = Vector3.zero; L[l] = 1; F[o] = B.center[o] > 0 ? 1 : -1; var to0 = Quaternion.Inverse(w.rotation) * r.transform.rotation; bowQ = to0 * Quaternion.LookRotation(F, L); bowKnown = true; } if (!bowKnown) return; }
            var d = Quaternion.Euler(0, -levelTo * Mathf.Rad2Deg, 0) * root.forward; d.y = 0; var up = Vector3.Dot(w.rotation * bowQ * Vector3.up, Vector3.up) < 0 ? Vector3.down : Vector3.up; var want = Quaternion.LookRotation(d, up) * Quaternion.Inverse(bowQ); w.rotation = Quaternion.Slerp(w.rotation, want, level * k);
        }
        // clothes for townspeople (Garb says in which colours)
        public bool Dressed { get { return stage == 0; } } public void Clothe(Garb.Plan p) { if (man == null) return; Planned(p); Again(); Dye(p); }
        /// what a townsman wears, by his name and the plan of his clothes. Said before WearHero he is dressed at once, and not first as somebody else
        public static string Tailor(string who, Garb.Plan p) { return Alikes.Wear(who) /* nobody twice in one place (Alikes.cs) */ ?? Chance(who, p); }
        public static string Chance(string who, Garb.Plan p) { int h = 7; foreach (char c in who) h = h * 31 + c; return Gowns.Folk(new System.Random(h ^ p.shirt.r << 16 ^ p.shirt.g << 8 ^ p.legs.b)); }
        public void Planned(Garb.Plan p) { Gown = Tailor(root.name, p); }
        public void Dye(Garb.Plan p) { if ((Gown == "tunic" || Gown == "robe") && man != null && man.wear != null) { Color k = p.shirt; float m = Mathf.Max(k.r, Mathf.Max(k.g, k.b)); if (m > .01f) k *= 1 / m; man.wear.Tint(new Color(k.r, k.g, k.b, .75f)); } }
        public bool Fitting() { if (stage > 0) Next(); return stage > 0; }
        public Look Wearing { get { return look; } }
        // in town the weapon is put away
        public void Armed(bool on) { if (on == armed) return; armed = on; foreach (var r in arms) if (r) r.enabled = Seen(r); }
        /// what he carries: the codes of the weapon and of the other hand in the bag (0: the plain one of his class). Arms.cs has the models
        int blade, off; List<Part> plain; Arms.Tome tome;
        public void WearArms(List<Part> parts)
        {
            plain = parts; foreach (var r in arms) { looks.Remove(r); if (r) Object.Destroy(r.gameObject); } arms.Clear(); tome = null; flung = false; int n = looks.Count, rank = 0, second = 0; if (blade == 0 && root.name == "duelist") blade = Gear.Code(7, 1 + Random.Range(0, 7)); var set = cls == null ? null : Arms.Find(Arms.Model(cls, blade, out rank)); if (rank > 0) Arms.Model(cls, off == 0 ? blade : off, out second);
            if (set == null) Wear(parts); else foreach (var p in set.bits) { var look = Arms.Look(set.paint, p.bone == 6 && cls == "shield" || p.bone == 15 && cls == "cleric" ? second : rank); if (p.soft) { tome = new Arms.Tome(p, root, look); looks.Add(tome.skin); continue; } var g = Geo.Put(p.mesh, b[p.bone], Vector3.zero); var q = g.GetComponent<Renderer>(); q.sharedMaterial = look; looks.Add(q); }
            for (int i = n; i < looks.Count; i++) { arms.Add(looks[i]); looks[i].enabled = Seen(looks[i]); if (lit) looks[i].SetPropertyBlock(block); }
        }
        public void Rearm(int weapon, int other) { if (plain == null || weapon == blade && other == off) return; blade = weapon; off = other; bowKnown = false; WearArms(plain); }
        // drawn, the book lies open in the hand and is read from (PeopleBook.cs); without that switch Leaf does as before
        Reading read; void Read(float dt)
        {
            if (belt == null) return; if (read == null || read.f != man || read.of != belt) { read = new Reading(man) { of = belt }; var v = man.Places; var w = man.wear; for (int i = 0; i < v.Length; i += 5) if (w == null || !w.d.hid[i]) read.Near(v[i], man.body.W[i]); if (w != null) for (int i = 0; i < w.d.nw; i++) read.Near(w.at[i], w.d.W[w.d.rep[i]]); } var d = root.position - atWas; d.y = 0; bool casts = fighter != null && fighter.Strikes, rolls = man.walk.Rolling || asked.HasValue;
            read.Step(new Reading.Doing { armed = armed, casts = casts, ready = fighter != null && fighter.Stands, spell = casts ? fighter.Doing : null, t = casts ? fighter.T : 0, hit = casts ? fighter.Hit : 0, length = casts ? fighter.Long : 0, tuck = rolls, hurt = Busy && !casts && !rolls, guard = cur[10] < -1 && cur[14] < -1 && cur[26] > 1 && !Busy, air = Air, speed = drawn && dt > 0 && !casts ? d.magnitude / dt : 0 }, belt.Hip, belt.HipTurn, belt.On, tome, dt);
        }
        void Leaf(float dt) { if (read != null && read.Weight > 0) { tome.Put(read.at, read.rot, man.size); return; } var f = man; int h = hand[1]; float open = fighter != null ? fighter.Book : 0; tome.Tick(f.J[h], f.J[mid[1]], f.J[f.body.Bone("LeftIndexProximal")], f.J[f.body.Bone("LeftLittleProximal")], open, fighter != null && fighter.On && open > .3f, dt); if (belt != null && belt.On > 0) tome.Put(belt.at, belt.rot, f.size); else tome.Lay(f.at[h], f.rot[h], f.size); }
        // put away, the book of the Warlock hangs at the hip (PeopleBelt.cs): it is never out of sight, as other weapons are
        Belt belt; bool Seen(Renderer r) { return !none && (armed || tome != null && man != null && r == tome.skin || waltz != null && shownW || grace != null && shownG || troupe != null && shownT); }
        /// nothing in his hands and nothing at his hip, whatever he does: for the page of the creator that shows the body without armour
        bool none; public bool Unarmed { set { if (none == value) return; none = value; foreach (var r in arms) if (r) r.enabled = Seen(r); } }
        void Hang(float dt)
        {
            var f = man; int h = hand[1]; if (belt == null) { belt = new Belt(f); var v = f.Places; var w = f.wear; for (int i = 0; i < v.Length; i += 3) if (w == null || !w.d.hid[i]) belt.Near(v[i], f.body.W[i]); if (w != null) for (int i = 0; i < w.d.nw; i++) belt.Near(w.at[i], w.d.W[w.d.rep[i]]); belt.Fitted(); }
            var d = root.position - atWas; d.y = 0; bool idle = !armed && drawn && !Air && Up <= .02f && !f.walk.Rolling && d.magnitude < 2.2f * dt && (Free || !Busy && Eased()); Vector3 p; Quaternion q; tome.Grip(f.J[h], f.J[mid[1]], f.J[f.body.Bone("LeftIndexProximal")], f.J[f.body.Bone("LeftLittleProximal")]); tome.Held(f.at[h], f.rot[h], out p, out q); belt.Step(armed, idle, p, q, dt); if (fighter != null && struck <= 0) fighter.Seen();
        }
        // does the pose only say that somebody stands at ease? Other players' figures know it no other way
        bool Eased() { if (way == null || !way.ok) return false; var e = way.Ease(clock); for (int i = 10; i < 26; i++) if (Mathf.Abs(cur[i] - e[i]) > .42f) return false; return true; }
        // where the weapon begins and ends, for the light it leaves behind
        public void Edge(int which, out Vector3 a, out Vector3 z)
        {
            switch (cls) { case "brawl": a = b[4].TransformPoint(0, -.05f, 0); z = b[4].TransformPoint(0, -.52f, 0); return; case "ironfist": { var t = which == 0 ? b[4] : b[6]; a = t.TransformPoint(0, .02f, 0); z = t.TransformPoint(0, -.50f, 0); return; } case "necro": a = b[11].TransformPoint(0, -.25f, 1.0f); z = b[11].TransformPoint(0, -.80f, .95f); return; }
            var w = which == 0 ? b[11] : b[15]; float l = cls == "blade" ? 1.6f : cls == "shield" || cls == "dance" ? 1.12f : cls == "druid" ? 1.15f : cls == "cleric" ? .75f : .85f; a = w.TransformPoint(0, 0, l * .30f); z = w.TransformPoint(0, 0, l);
        }
        /// a blow bends the whole body away from it and lets it swing back
        public void Shove(float yaw, float s) { if (root == null) return; float f = Mathf.Cos(yaw - root.eulerAngles.y * Mathf.Deg2Rad), l = Mathf.Sin(yaw - root.eulerAngles.y * Mathf.Deg2Rad); sv[0] += Mathf.Sin(yaw) * 1.85f * s; sv[1] += Mathf.Cos(yaw) * 1.85f * s; sv[2] -= .75f * s; sv[3] += f * 4.4f * s; sv[4] += l * 3.5f * s; sv[5] += l * 2.8f * s; sv[6] -= f * 3f * s; sv[7] -= l * 2.2f * s; }
        public void Gust(Vector3 v) { }
        public void Press(float s) { sv[2] += s; }
        static readonly float[] W0 = { 27, 27, 34, 17, 17, 15, 12.5f, 12.5f, 9, 9 }, Z0 = { .34f, .34f, .36f, .42f, .42f, .5f, .38f, .38f, .45f, .45f };
        void Springs(Vector3 at, float yaw, float dt)
        {
            if (!placed) { placed = true; lastAt = at; } var v = (at - lastAt) / Mathf.Max(dt, 1e-4f); if ((at - lastAt).magnitude > 1.2f) { v = Vector3.zero; lastV = v; Loose(); } lastAt = at; v.y = 0; var s0 = Vector3.Lerp(lastV, v, 1 - Mathf.Exp(-9 * dt)); var acc = v - s0; lastV = s0;
            float S = Mathf.Sin(yaw), C = Mathf.Cos(yaw), f = Mathf.Clamp(acc.x * S + acc.z * C, -6, 6), l = Mathf.Clamp(acc.x * C - acc.z * S, -6, 6); float[] to = { 0, 0, 0, -f * .040f, l * .030f, 0, f * .034f, -l * .026f, f * .07f, 0 };
            for (int i = 0; i < 10; i++) { float x = sp[i] - to[i], w = W0[i], z = Z0[i], e = Mathf.Exp(-z * w * dt), d = w * Mathf.Sqrt(1 - z * z), c = Mathf.Cos(d * dt), s = Mathf.Sin(d * dt), A = (sv[i] + z * w * x) / d; float nx = e * (x * c + A * s); sv[i] = e * (sv[i] * c - (z * sv[i] + w * x) / Mathf.Sqrt(1 - z * z) * s); sp[i] = nx + to[i]; }
        }
        // the end of a frame: cloth, hair, lids
        public void After(float dt, bool alive = true)
        {
            if (!due) { Free = Steps = Side = Ready = false; Up = UpV = 0; Blow = null; return; } Lean.Body.Begin(); Drive(set_ && dt > 0 ? stepT : dt); set_ = false; Lean.Body.End();
        }
        public void Squint(float s) { }
        public void Still() { Loose(); placed = false; } void Loose() { drawn = false; if (man != null) man.Still(); }
        // a picture of the body as it stands now
        public Mesh Shot(out Matrix4x4 m) { m = Matrix4x4.identity; if (man == null) return null; FigureWear.FinishAll(); /* KIT-CORES: hair and cloth of this picture */ var s = man.wear != null ? man.wear.skin : man.Skin; var q = new Mesh(); s.BakeMesh(q, true); m = s.transform.localToWorldMatrix; return q; }
        // and of its cloth
        public Mesh Veil(out Matrix4x4 m) { m = Matrix4x4.identity; if (man == null || man.wear == null || !man.wear.hang || !man.wear.hang.enabled) return null; m = man.wear.hang.transform.localToWorldMatrix; return Object.Instantiate(man.wear.Cloth); }
        // a plain figure, for a class whose model is not there yet
        public void WearPlain(Color cloth, Color skin)
        {
            Color dark = cloth * .55f; dark.a = 1;
            System.Action<int, Mesh, Vector3> P = (i, m, at) => looks.Add(Geo.Put(m, b[i], at).GetComponent<Renderer>());
            System.Func<float, float, float, Color, Mesh> limb = (r0, r1, l, c) => Geo.Lathe(new[] { new Vector2(0, -l - r1), new Vector2(r1 * .8f, -l - r1 * .5f), new Vector2(r1, -l), new Vector2(r0, 0), new Vector2(r0 * .7f, r0 * .7f), new Vector2(0, r0) }, 12, c);
            P(0, Geo.Lathe(new[] { new Vector2(0, -.12f), new Vector2(.15f, -.08f), new Vector2(.16f, .02f), new Vector2(.13f, .14f), new Vector2(0, .15f) }, 14, dark), Vector3.zero);
            P(1, Geo.Lathe(new[] { new Vector2(0, 0), new Vector2(.14f, .02f), new Vector2(.13f, .14f), new Vector2(.19f, .34f), new Vector2(.15f, .47f), new Vector2(.06f, .53f), new Vector2(0, .58f) }, 16, cloth), Vector3.zero);
            P(2, Geo.Ball(.115f, skin, 0, 1.15f), new Vector3(0, .12f, .01f)); P(2, Geo.Ball(.125f, dark, 0, 1.05f), new Vector3(0, .16f, -.025f));
            foreach (int s in new[] { -1, 1 }) P(2, Geo.Ball(.016f, new Color(.1f, .12f, .2f)), new Vector3(s * .042f, .12f, .115f));
            foreach (int i in new[] { 3, 5 }) { P(i, limb(.066f, .05f, .27f, cloth), Vector3.zero); P(i + 1, limb(.05f, .042f, .27f, skin), Vector3.zero); }
            foreach (int i in new[] { 7, 9 }) { P(i, limb(.09f, .065f, .43f, dark), Vector3.zero); P(i + 1, limb(.066f, .05f, .41f, dark), Vector3.zero); }
        }

        // Otto, step 10: when the flash is over its block is taken off again (it was left on with strength 0, which looks the same, but a renderer with a block of its own is drawn the slow way for ever after)
        public void Flash(Color c, float a) { if (a <= 0 && !lit) return; lit = a > 0; if (!lit) { foreach (var r in looks) if (r) r.SetPropertyBlock(null); return; } block.SetColor(Mats.Flash, new Color(c.r, c.g, c.b, a)); foreach (var r in looks) if (r) r.SetPropertyBlock(block); }
        bool lit; public void Show(bool on) { foreach (var r in looks) if (r) r.enabled = on && (Seen(r) || !arms.Contains(r)); }
        Figure making; /* Juno: the body that is being made in parts */ static readonly Unity.Profiling.ProfilerMarker[] stageMark = { new Unity.Profiling.ProfilerMarker("Spire dress 1: body"), new Unity.Profiling.ProfilerMarker("Spire dress 2: look and hair"), new Unity.Profiling.ProfilerMarker("Spire dress 3: outfit put on"), new Unity.Profiling.ProfilerMarker("Spire dress 4: outfit shaped"), new Unity.Profiling.ProfilerMarker("Spire dress 5: weapons and measures") };
        public void Destroy() { if (making != null) { making.Destroy(); making = null; } if (distant != null) distant.Free(); distant = null; if (man != null) man.Destroy(); man = null; if (root) Object.Destroy(root.gameObject); }

        float Leg(int i) { return ((thigh + .01f) * Mathf.Cos(cur[i]) + shin * Mathf.Cos(cur[i] + cur[i + 3])) * Mathf.Cos(cur[i + 2]); }
        void Turn(int i, float x, float y, float z) { b[i].localRotation = Quaternion.Euler(x * Deg, -y * Deg, -z * Deg); }

        /// a hand taken to a place in the world, after Set: 0 the right one, 1 the left. bow: where the elbow points, seen from the body
        public void Reach(int side, Vector3 to, Vector3 bow)
        {
            Transform A = b[side == 0 ? 3 : 5], E = b[side == 0 ? 4 : 6], H = b[side == 0 ? 11 : 15]; Vector3 s = A.position, e = E.position; float u = (e - s).magnitude, l = (H.position - e).magnitude; var v = to - s; float d = Mathf.Clamp(v.magnitude, Mathf.Abs(u - l) + .02f, (u + l) * .995f); if (v.sqrMagnitude < 1e-6f) return; v.Normalize(); to = s + v * d; float x = (u * u - l * l + d * d) / (2 * d), y = Mathf.Sqrt(Mathf.Max(0, u * u - x * x)); var o = root.TransformDirection(bow); o -= v * Vector3.Dot(o, v); if (o.sqrMagnitude < 1e-6f) o = Vector3.down; var k = s + v * x + o.normalized * y;
            A.rotation = Quaternion.FromToRotation(e - s, k - s) * A.rotation; E.rotation = Quaternion.FromToRotation(H.position - E.position, to - E.position) * E.rotation;
        }
        // how much of this one is worked out just now (Lean): owed is the time that has gone by since the last time
        float owed, stepT; bool due = true, set_, plainWas, shadeWas = true; int shadeN; bool Mine { get { return Game.I != null && Game.I.hero != null && Game.I.hero.rig == this; } }
        PeopleFar distant; // the simpler bodies for when one stands further off (PeopleFar.cs)
        void Weigh(Vector3 at, float dt)
        {
            if (man != null && stage == 0) { if (distant == null) distant = new PeopleFar(); man.later = Lean.Cores && (Lean.Hero || !Mine); /* KIT-CORES */ distant.Tend(man, at, Mine, !armed && !lit && cls != "dance"); /* KIT-ONE: may he be one piece? The Bladedancer's sheaths ask for his skin */ } bool plain, shade; due = Lean.Due(!drawn && man != null || Mine, at, dt, ref owed, out plain, out shade); owed += dt; if (!due) return; stepT = owed; owed = 0; set_ = true;
            if (man != null && plain != plainWas) { plainWas = plain; man.plain = plain; if (!plain) { man.soft.Still(); if (man.wear != null) man.wear.Still(); } }
            if (shade != shadeWas || --shadeN < 0 && !shade) { shadeWas = shade; shadeN = 40; var m = shade ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; foreach (var r in looks) if (r) r.shadowCastingMode = m; if (man != null) foreach (var r in man.Renderers) if (r) r.shadowCastingMode = m; } if (distant != null) distant.Shade(shade); /* KIT-ONE */
        }
        public void Set(Vector3 at, float yaw, float[] tgt, float speed, float dt)
        {
            Weigh(at, dt);
            if (dt > 0)
            {
                for (int i = 1; i < 4; i++) { while (cur[i] - tgt[i] > 3.5f) cur[i] -= Mathf.PI * 2; while (cur[i] - tgt[i] < -3.5f) cur[i] += Mathf.PI * 2; } Springs(at, yaw, dt);
                rate = Mathf.Lerp(rate, speed, 1 - Mathf.Exp(-(speed > rate ? 34 : 14) * dt)); float w = rate * 2, e = Mathf.Exp(-w * dt);
                for (int i = 0; i < 29; i++) { float X = cur[i] - tgt[i], q = (vel[i] + w * X) * dt; vel[i] = (vel[i] - w * q) * e; cur[i] = tgt[i] + (X + q) * e; }
            }
            float ux = (float)System.Math.Tanh(sp[0] * 5) / 5, uz = (float)System.Math.Tanh(sp[1] * 5) / 5, q2 = Mathf.Clamp(sp[2], -.11f, .10f); root.position = at; root.rotation = Quaternion.AngleAxis(Mathf.Sqrt(ux * ux + uz * uz) * Deg, new Vector3(uz, 0, -ux).normalized + new Vector3(1e-5f, 0, 0)) * Quaternion.Euler(0, yaw * Deg, 0); root.localScale = new Vector3(1 - q2 * .42f, 1 + q2, 1 - q2 * .42f) * scale; if (!due) return; if (man != null) { b[11].localPosition = grip[0]; b[15].localPosition = grip[1]; b[4].localPosition = b[6].localPosition = new Vector3(0, -upper_, 0); }
            if (beast != null) { beast.Set(cur, sp, dt > 0 ? stepT : dt); return; }
            b[0].localPosition = new Vector3(b[0].localPosition.x, Mathf.Max(Leg(18), Leg(22)) + .05f + cur[0], b[0].localPosition.z);
            Turn(0, cur[1], cur[2], cur[3]); Turn(1, cur[4] + Mathf.Clamp(sp[3] * .55f, -.5f, .5f), cur[5] + Mathf.Clamp(sp[5] * .1f, -.4f, .4f), cur[6] - Mathf.Clamp(sp[4] * .55f, -.4f, .4f)); Turn(2, cur[7] + Mathf.Clamp(sp[6] * .5f, -.4f, .4f), cur[8], cur[9] - Mathf.Clamp(sp[7] * .5f, -.35f, .35f));
            Turn(3, cur[10], cur[11], cur[12]); Turn(4, cur[13], 0, 0); Turn(5, cur[14], cur[15], cur[16]); Turn(6, cur[17], 0, 0);
            Turn(7, cur[18], cur[19], cur[20]); Turn(8, cur[21], 0, 0); Turn(9, cur[22], cur[23], cur[24]); Turn(10, cur[25], 0, 0);
            Turn(11, cur[26], cur[27], cur[28]); if (!freeLeft) Turn(15, cur[26], -cur[27], -cur[28]);
            if (hb != null && hb.Length > 12) for (int i = 0; i < 2; i++) { int k = i == 0 ? 18 : 22; float pitch = cur[k] + cur[k + 3], air = Mathf.Clamp01((cur[k + 3] - .7f) * 1.4f); hb[11 + i].localRotation = Quaternion.Euler(Mathf.Clamp(Mathf.Lerp(-pitch * .85f, .35f, air), -.75f, .85f) * Deg, 0, 0); }
            if (hb != null && fit != null) fit.Work(root, hb, Air, Busy, dt);
            // what hangs from the hips follows the legs a little
            float back = Mathf.Max(0, Mathf.Max(cur[18], cur[22])) * .7f, front = Mathf.Min(0, Mathf.Min(cur[18], cur[22])) * .7f, sway = Mathf.Sin(phase * 2) * .05f;
            Turn(12, back + .08f + sway, 0, 0); Turn(13, cur[18] * .4f, 0, -.12f); Turn(14, cur[22] * .4f, 0, .12f); Turn(16, front - sway, 0, 0);
        }
        /// the top of the head
        public Vector3 Crown { get { return man != null && root ? root.TransformPoint(man.at[head] * man.size) + (root.rotation * man.rot[head]) * Vector3.up * .20f * man.size : root.position + Vector3.up * 1.8f; } }
        public Vector3 Hand(float along = .5f) { return b[11].TransformPoint(new Vector3(0, 0, along)); }

        // ---- poses ----
        public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        public static float[] Mix(float[] a, float[] b, float t) { var o = new float[29]; for (int i = 0; i < 29; i++) o[i] = a[i] + (b[i] - a[i]) * t; return o; }
        // along the keys of a move: e says how hard it is pulled into a key
        public static float[] Along(KeyD[] K, float t, float[] from)
        {
            if (K.Length == 0) return from;
            float t0 = 0; var p = from ?? K[0].p;
            for (int i = 0; i < K.Length; i++)
            {
                if (t < K[i].t)
                {
                    float u = Mathf.Clamp01((t - t0) / Mathf.Max(1e-4f, K[i].t - t0));
                    u = K[i].e > 1.3f ? Mathf.Pow(u, K[i].e) * .5f + u * .5f : u * u * (3 - 2 * u); return Mix(p, K[i].p, u);
                }
                t0 = K[i].t; p = K[i].p;
            }
            return p;
        }
        // walking and running: legs and arms swing against each other, the body rises twice a step
        // Otto 4/07: a sheet of 29 numbers that this figure keeps, for callers that hand a pose straight to Set and keep nothing of it (Set only reads it). It is written over the next time, so whoever keeps a pose must go on using Stride and Clone
        float[] own, lend;
        /// a copy of a pose on the figure's own sheet
        public float[] Own(float[] p) { if (p.Length != 29) return (float[])p.Clone(); if (own == null) own = new float[29]; System.Array.Copy(p, own, 29); return own; }
        /// Stride, written on the figure's own sheet
        public float[] StrideOwn(float[] stand, float speed, float dt) { if (stand.Length == 29) lend = Own(stand); return Stride(stand, speed, dt); }
        public float[] Stride(float[] stand, float speed, float dt, float[] armA = null, float[] armB = null)
        {
            float run = Smooth(2.4f, 5.5f, speed), k = Mathf.Clamp01(speed / 1.6f), len = Mathf.Lerp(1.05f, 2.5f, Mathf.Clamp01(speed / 7));
            phase += speed / Mathf.Max(.4f, len * scale * (beast != null ? beast.legK : 1)) * Mathf.PI * dt; var o = lend ?? (float[])stand.Clone(); lend = null; /* Otto 4/07 */ float s = Mathf.Sin(phase), c = Mathf.Cos(phase), A = Mathf.Lerp(.42f, .92f, run) * k;
            o[18] = Mathf.Lerp(stand[18], -.12f * run - A * s, k); o[22] = Mathf.Lerp(stand[22], -.12f * run + A * s, k);
            o[21] = Mathf.Lerp(stand[21], .16f + Mathf.Max(0, c) * Mathf.Lerp(.75f, 1.75f, run), k); o[25] = Mathf.Lerp(stand[25], .16f + Mathf.Max(0, -c) * Mathf.Lerp(.75f, 1.75f, run), k);
            o[19] = o[23] = 0; o[20] = -.04f; o[24] = .04f; o[2] = Mathf.Lerp(stand[2], .16f * s, k); o[5] = Mathf.Lerp(stand[5], -.26f * s, k); o[8] = Mathf.Lerp(stand[8], .1f * s, k); o[1] = .05f + .06f * run;
            o[4] = stand[4] * .5f + .1f + .16f * run; o[0] = stand[0] - .03f * k + .05f * run * Mathf.Abs(c);
            if (armA != null && armA.Length >= 29) { float u = s; for (int i = 10; i < 18; i++) o[i] = armA[i] + (armB[i] - armA[i]) * u; for (int i = 26; i < 29; i++) o[i] = armA[i] + (armB[i] - armA[i]) * u; for (int i = 10; i < 18; i++) o[i] = Mathf.Lerp(stand[i], o[i], k); for (int i = 26; i < 29; i++) o[i] = Mathf.Lerp(stand[i], o[i], k); }
            else { o[10] += .35f * s * k; o[14] -= .35f * s * k; }
            return o;
        }
    }
}
