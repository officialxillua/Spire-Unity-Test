// The skeleton of heroes and creatures: 29 numbers make a pose, and every joint is drawn to it on a damped spring.
// 0-3 hips (lift, turn x y z), 4-6 chest, 7-9 head, 10-12 right arm, 13 elbow, 14-16 left arm, 17 elbow,
// 18-20 right leg, 21 knee, 22-24 left leg, 25 knee, 26-28 weapon
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Rig
    {
        public readonly Transform root; public readonly Transform[] b = new Transform[17];
        public readonly float[] cur = new float[29]; readonly float[] vel = new float[29];
        readonly List<Renderer> looks = new List<Renderer>(); readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public float scale = 1, phase; float thigh = .44f, shin = .45f, rate = 14; public bool twin, freeLeft; public float squashAdd;
        Transform[] hb; Swing swing; readonly List<Renderer> arms = new List<Renderer>(); Material own; SkinnedMeshRenderer skin, hair; Look look; bool fem, armed = true; float blink = 2, lid, lidTo, tall = 1; public Way way; public string cls; Fit fit; public bool Air, Busy; public float legs = 1, thighK = 1, hipK = 1;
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
        void Link(int i, int up, Vector3 at) { b[i].SetParent(up < 0 ? root : b[up], false); b[i].localPosition = at; }

        public void Wear(List<Part> parts)
        {
            foreach (var p in parts) { var g = Geo.Put(p.mesh, b[Mathf.Clamp(p.bone, 0, 16)], p.at); g.transform.localRotation = p.turn; g.transform.localScale = p.size; looks.Add(g.GetComponent<Renderer>()); }
        }
        // a hero: the skin, the joints of coat, sash and hair, the face
        /// the plain figure without armour, while the new bodies are being shaped
        public static bool Plain;
        public bool WearHero(string cls, bool fem, Look l)
        {
            var raw = Plain ? Geo.Raw("hero_base" + (fem ? "_f" : "_m")) : null; bool bare = raw != null; if (raw == null) raw = Geo.Raw("hero_" + cls + (fem ? "_f" : "_m")); if (raw == null) { raw = Geo.Raw("hero_base" + (fem ? "_f" : "_m")); bare = true; } if (raw == null) return false; this.cls = cls; this.fem = fem; look = l; if (way == null) way = new Way(cls, fem); Vector3[] J; var mesh = Looks.Build(raw, l, "hero " + cls, out J, fem); tall = Looks.Height(l);
            int nb = J.Length; if (hb == null) { hb = new Transform[nb]; for (int i = 0; i < nb; i++) hb[i] = i < 11 ? b[i] : new GameObject("joint" + i).transform; } for (int i = 0; i < nb; i++) { if (i > 10) hb[i].SetParent(hb[raw.up[i]], false); hb[i].localRotation = Quaternion.identity; hb[i].localPosition = i == 0 ? J[0] : J[i] - J[raw.up[i]]; }
            thigh = (J[7] - J[8]).magnitude; shin = Mathf.Max(.3f, J[8].y - .03f); b[2].localScale = Vector3.one * Looks.HeadSize(l);
            if (own == null) own = new Material(Mats.Actor); Looks.Dress(own, l, fem); if (skin == null) { skin = Skinned("skin"); looks.Add(skin); } if (skin.sharedMesh) Object.Destroy(skin.sharedMesh); skin.bones = hb; skin.rootBone = b[0]; skin.sharedMesh = mesh; skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 3.4f);
            { var nets = new List<Vector3[]>(); if (raw.cloth != null) foreach (var c in raw.cloth.cuts) nets.Add(Looks.Shape(raw, l, c.home)); fit = new Fit(mesh.vertices, raw.W, raw.up, J, nets); legs = tall * J[7].y / raw.J[7].y; thighK = 1 + .26f * l.thighs + .22f * Mathf.Max(0, l.fat) + .18f * l.muscle + .12f * l.curve; hipK = 1 + .21f * l.hips + .20f * Mathf.Max(0, l.fat) + .16f * l.curve; float sd = Mathf.Sign(J[3].x); b[11].localPosition = new Vector3(-sd * .013f, fem ? -.313f : -.339f, 0); b[15].localPosition = new Vector3(sd * .013f, fem ? -.313f : -.339f, 0); }
            Yield(raw, J, l); softOn = false; swing?.Drop(); drape = null; swing = new Swing(this, fem ? .93f : 1.04f); Hang(raw, l, J, fem);
            var hr = Geo.Raw("hair_" + Looks.Styles[l.style] + (fem ? "_f" : "_m") + (bare ? 0 : l.hat)); if (hair != null) { foreach (var t in hair.bones) if (t && t != b[2]) { t.SetParent(null); Object.Destroy(t.gameObject); } looks.Remove(hair); Object.Destroy(hair.sharedMesh); Object.Destroy(hair.gameObject); hair = null; }
            if (hr != null)
            {
                int n = hr.J.Length; var H = new Transform[n]; H[0] = b[2]; for (int i = 1; i < n; i++) { H[i] = new GameObject("strand" + i).transform; H[i].SetParent(H[hr.up[i]], false); H[i].localPosition = hr.J[i] - hr.J[hr.up[i]]; }
                hair = Skinned("hair"); hair.bones = H; hair.rootBone = b[2]; hair.sharedMesh = Looks.Hair(hr, l, "hair"); hair.localBounds = new Bounds(Vector3.zero, Vector3.one * 2); looks.Add(hair); swing.Take(H, hr.up, hr.kind, hr.J);
            }
            Face(0); return true;
        }
        // what gives way on a body: each place hangs on a spring and follows a moment later. 5 chest, 6 seat, 7 belly
        class Give { public Transform t, up; public Vector3 rest, x, v, was, wasV; public float w, z, max; public Quaternion turn; public int side; } readonly List<Give> gives = new List<Give>(); public static float Soft = 1;
        void Yield(Geo.Skin raw, Vector3[] J, Look l)
        {
            gives.Clear(); for (int i = 11; i < J.Length; i++) { int k = raw.kind[i]; if (k < 5 || k > 7) continue; float more = k == 5 ? 1 + .35f * l.chest + .15f * l.fat - .15f * l.muscle : k == 6 ? 1 + .25f * l.hips + .25f * l.fat - .20f * l.muscle : 1 + .8f * l.fat - .4f * l.muscle; gives.Add(new Give { t = hb[i], up = hb[raw.up[i]], rest = J[i] - J[raw.up[i]], w = (k == 5 ? fem ? 21 : 34 : k == 6 ? 27 : 25) / Mathf.Sqrt(Mathf.Max(.5f, more)), z = k == 5 ? .30f : .42f, max = (k == 5 ? fem ? .024f : .008f : k == 6 ? .015f : .011f) * Mathf.Max(.4f, more), side = J[i].x > 0 ? 1 : -1 }); }
        }
        void Quiver(float dt)
        {
            if (dt <= 0 || gives.Count == 0) return; float S = root.lossyScale.y; foreach (var g in gives)
            {
                var T = g.up.TransformPoint(g.rest); if (!softOn || (T - g.was).magnitude > 1.2f || dt > .2f) { g.x = T; g.v = Vector3.zero; g.was = T; g.wasV = Vector3.zero; g.t.localPosition = g.rest; g.t.localRotation = Quaternion.identity; continue; }
                var V = (T - g.was) / dt; int n = Mathf.Clamp(Mathf.CeilToInt(dt * 240), 1, 16); float h = dt / n; for (int i = 0; i < n; i++) { float u = (i + 1f) / n; var to = Vector3.Lerp(g.was, T, u); var tv = Vector3.Lerp(g.wasV, V, u); g.v += ((to - g.x) * (g.w * g.w) + (tv - g.v) * (2 * g.z * g.w)) * h; g.x += g.v * h; }
                g.was = T; g.wasV = V; var o = g.up.InverseTransformVector(g.x - T) * Soft; float m = o.magnitude, lim = g.max * Mathf.Max(.01f, Soft); if (m > 1e-5f) o *= lim * (float)System.Math.Tanh(m / lim) / m; if (m > lim * 2.5f) { g.x = T + (g.x - T) * (lim * 2.5f / m); }
                g.t.localPosition = g.rest + o; g.t.localRotation = Quaternion.Euler(-o.y * 520 + o.z * 60, 0, -o.x * 260);
            }
            softOn = true;
        }
        bool softOn;
        MeshRenderer cloth; Drape drape;
        // coat, cape, skirt and sashes: a mesh of its own, laid anew in every picture
        void Hang(Geo.Skin raw, Look l, Vector3[] J, bool fem)
        {
            if (raw.cloth == null) { if (cloth) cloth.enabled = false; return; } var cuts = raw.cloth.cuts; var nets = new Sheet[cuts.Length]; for (int i = 0; i < cuts.Length; i++) { var c = cuts[i]; var home = Looks.Shape(raw, l, c.home); nets[i] = new Sheet(c.C, c.R, home, c.kind, J[c.bone]) { joint = b[c.bone], seat = J[c.bone] }; swing.Take(nets[i]); }
            drape = new Drape(raw.cloth, nets, raw.cloth.C); swing.drape = drape; if (!cloth) { var g = new GameObject("cloth"); g.transform.SetParent(null, false); g.AddComponent<MeshFilter>(); cloth = g.AddComponent<MeshRenderer>(); cloth.sharedMaterial = own; looks.Add(cloth); } cloth.enabled = true; cloth.GetComponent<MeshFilter>().sharedMesh = drape.mesh;
        }
        SkinnedMeshRenderer Skinned(string n) { var g = new GameObject(n); g.transform.SetParent(root, false); var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMaterial = own; s.updateWhenOffscreen = true; return s; }
        void Face(int row) { if (own) own.SetVector("_Face", new Vector4((fem ? 4 : 0) + look.eyes, row, (fem ? 4 : 0) + look.brows, fem ? 4 : 0)); }
        public Look Wearing { get { return look; } }
        // in town the weapon is put away
        public void Armed(bool on) { if (on == armed) return; armed = on; foreach (var r in arms) if (r) r.enabled = on; }
        public void WearArms(List<Part> parts) { int n = looks.Count; Wear(parts); for (int i = n; i < looks.Count; i++) arms.Add(looks[i]); }
        // where the weapon begins and ends, for the light it leaves behind
        public void Edge(int which, out Vector3 a, out Vector3 z)
        {
            switch (cls) { case "brawl": a = b[4].TransformPoint(0, -.05f, 0); z = b[4].TransformPoint(0, -.52f, 0); return; case "ironfist": { var t = which == 0 ? b[4] : b[6]; a = t.TransformPoint(0, .02f, 0); z = t.TransformPoint(0, -.50f, 0); return; } case "necro": a = b[11].TransformPoint(0, -.25f, 1.0f); z = b[11].TransformPoint(0, -.80f, .95f); return; }
            var w = which == 0 ? b[11] : b[15]; float l = cls == "blade" ? 1.6f : cls == "shield" || cls == "dance" ? 1.12f : cls == "druid" ? 1.15f : cls == "cleric" ? .75f : .85f; a = w.TransformPoint(0, 0, l * .30f); z = w.TransformPoint(0, 0, l);
        }
        /// a blow bends the whole body away from it and lets it swing back
        public void Shove(float yaw, float s) { if (root == null) return; float f = Mathf.Cos(yaw - root.eulerAngles.y * Mathf.Deg2Rad), l = Mathf.Sin(yaw - root.eulerAngles.y * Mathf.Deg2Rad); sv[0] += Mathf.Sin(yaw) * 1.85f * s; sv[1] += Mathf.Cos(yaw) * 1.85f * s; sv[2] -= .75f * s; sv[3] += f * 4.4f * s; sv[4] += l * 3.5f * s; sv[5] += l * 2.8f * s; sv[6] -= f * 3f * s; sv[7] -= l * 2.2f * s; swing?.Kick(new Vector3(Mathf.Sin(yaw), .25f, Mathf.Cos(yaw)) * 2.4f * s); foreach (var g in gives) g.v += new Vector3(Mathf.Sin(yaw), .3f, Mathf.Cos(yaw)) * (.35f * s); }
        public void Gust(Vector3 v) { swing?.Kick(v); }
        public void Press(float s) { sv[2] += s; }
        static readonly float[] W0 = { 27, 27, 34, 17, 17, 15, 12.5f, 12.5f, 9, 9 }, Z0 = { .34f, .34f, .36f, .42f, .42f, .5f, .38f, .38f, .45f, .45f };
        void Springs(Vector3 at, float yaw, float dt)
        {
            if (!placed) { placed = true; lastAt = at; } var v = (at - lastAt) / Mathf.Max(dt, 1e-4f); if ((at - lastAt).magnitude > 1.2f) { v = Vector3.zero; lastV = v; swing?.Still(); } lastAt = at; v.y = 0; var s0 = Vector3.Lerp(lastV, v, 1 - Mathf.Exp(-9 * dt)); var acc = v - s0; lastV = s0;
            float S = Mathf.Sin(yaw), C = Mathf.Cos(yaw), f = Mathf.Clamp(acc.x * S + acc.z * C, -6, 6), l = Mathf.Clamp(acc.x * C - acc.z * S, -6, 6); float[] to = { 0, 0, 0, -f * .040f, l * .030f, 0, f * .034f, -l * .026f, f * .07f, 0 };
            for (int i = 0; i < 10; i++) { float x = sp[i] - to[i], w = W0[i], z = Z0[i], e = Mathf.Exp(-z * w * dt), d = w * Mathf.Sqrt(1 - z * z), c = Mathf.Cos(d * dt), s = Mathf.Sin(d * dt), A = (sv[i] + z * w * x) / d; float nx = e * (x * c + A * s); sv[i] = e * (sv[i] * c - (z * sv[i] + w * x) / Mathf.Sqrt(1 - z * z) * s); sp[i] = nx + to[i]; }
        }
        // the end of a frame: cloth, hair, lids
        public void After(float dt, bool alive = true)
        {
            Quiver(dt); swing?.Tick(dt); if (cloth) cloth.transform.position = root.position; if (own == null) return; blink -= dt; if (blink < 0) { blink = Random.Range(1.8f, 5f); lid = .16f; } lid -= dt; Face(!alive || lid > .035f && lid < .115f ? 2 : lid > 0 || lidTo > 0 ? 1 : 0); lidTo -= dt;
        }
        public void Squint(float s) { lidTo = Mathf.Max(lidTo, s); }
        public void Still() { swing?.Still(); placed = false; softOn = false; }
        // a picture of the body as it stands now
        public Mesh Shot(out Matrix4x4 m) { m = Matrix4x4.identity; if (!skin) return null; var q = new Mesh(); skin.BakeMesh(q, true); m = skin.transform.localToWorldMatrix; return q; }
        // and of its cloth
        public Mesh Veil(out Matrix4x4 m) { m = Matrix4x4.identity; if (drape == null || !cloth || !cloth.enabled) return null; m = cloth.transform.localToWorldMatrix; return Object.Instantiate(drape.mesh); }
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

        public void Flash(Color c, float a) { if (a <= 0 && !lit) return; lit = a > 0; block.SetColor(Mats.Flash, new Color(c.r, c.g, c.b, a)); foreach (var r in looks) if (r) r.SetPropertyBlock(block); }
        bool lit; public void Show(bool on) { foreach (var r in looks) if (r) r.enabled = on && (armed || !arms.Contains(r)); }
        public void Destroy() { if (skin) Object.Destroy(skin.sharedMesh); if (hair) Object.Destroy(hair.sharedMesh); if (cloth) Object.Destroy(cloth.gameObject); swing?.Drop(); swing = null; drape = null; if (own) Object.Destroy(own); if (root) Object.Destroy(root.gameObject); }

        float Leg(int i) { return ((thigh + .01f) * Mathf.Cos(cur[i]) + shin * Mathf.Cos(cur[i] + cur[i + 3])) * Mathf.Cos(cur[i + 2]); }
        void Turn(int i, float x, float y, float z) { b[i].localRotation = Quaternion.Euler(x * Deg, -y * Deg, -z * Deg); }

        public void Set(Vector3 at, float yaw, float[] tgt, float speed, float dt)
        {
            if (dt > 0)
            {
                for (int i = 1; i < 4; i++) { while (cur[i] - tgt[i] > 3.5f) cur[i] -= Mathf.PI * 2; while (cur[i] - tgt[i] < -3.5f) cur[i] += Mathf.PI * 2; } Springs(at, yaw, dt);
                rate = Mathf.Lerp(rate, speed, 1 - Mathf.Exp(-(speed > rate ? 34 : 14) * dt)); float w = rate * 2, e = Mathf.Exp(-w * dt);
                for (int i = 0; i < 29; i++) { float X = cur[i] - tgt[i], q = (vel[i] + w * X) * dt; vel[i] = (vel[i] - w * q) * e; cur[i] = tgt[i] + (X + q) * e; }
            }
            float ux = (float)System.Math.Tanh(sp[0] * 5) / 5, uz = (float)System.Math.Tanh(sp[1] * 5) / 5, q2 = Mathf.Clamp(sp[2], -.11f, .10f); root.position = at; root.rotation = Quaternion.AngleAxis(Mathf.Sqrt(ux * ux + uz * uz) * Deg, new Vector3(uz, 0, -ux).normalized + new Vector3(1e-5f, 0, 0)) * Quaternion.Euler(0, yaw * Deg, 0); root.localScale = new Vector3(1 - q2 * .42f, 1 + q2, 1 - q2 * .42f) * scale * tall;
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
        public float[] Stride(float[] stand, float speed, float dt, float[] armA = null, float[] armB = null)
        {
            float run = Smooth(2.4f, 5.5f, speed), k = Mathf.Clamp01(speed / 1.6f), len = Mathf.Lerp(1.05f, 2.5f, Mathf.Clamp01(speed / 7));
            phase += speed / Mathf.Max(.4f, len * scale) * Mathf.PI * dt; var o = (float[])stand.Clone(); float s = Mathf.Sin(phase), c = Mathf.Cos(phase), A = Mathf.Lerp(.42f, .92f, run) * k;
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
