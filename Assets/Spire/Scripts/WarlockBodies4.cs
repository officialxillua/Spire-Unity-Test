// The moves of the two small pets, Whelp and Nettle: how they bite, hang on, leap, shoot their thorns and call them back. By Jimmy.
// As with Cairn, Hush and Grudge a move is begun by its name, w.body.Do("hang"), and the body only shows it: it never moves the pet from its place, and nothing that an ability does waits for it.
// Unlike theirs these begin at the moment of the bite or the shot itself, because the bite does. What comes before it (the crouch, the open mouth) the body shows by itself, out of what Set is told.
using UnityEngine;

namespace SpireTest
{
    public partial class FiendBody
    {
        // name, length, and the moment at which it is strongest
        static readonly MoveOf[] whelp = { new MoveOf("nip", .34f, .05f), new MoveOf("chomp", .55f, .09f), new MoveOf("hang", .52f, .05f), new MoveOf("breathe", .70f, .16f), new MoveOf("slam", .62f, .04f), new MoveOf("glee", 1.0f, .30f), new MoveOf("gobble", .80f, .10f) },
            nettle = { new MoveOf("thorns", .55f, .06f), new MoveOf("volley", .85f, .10f), new MoveOf("spit", .28f, .04f), new MoveOf("line", .70f, .07f), new MoveOf("recall", .80f, .34f), new MoveOf("bristle", 1.0f, .18f), new MoveOf("snap", .34f, .05f), new MoveOf("gobble", .80f, .10f) };
        static MoveOf[] Small(int k) { return k == 0 ? whelp : k == 1 ? nettle : none; }
        /// begins a move, or only snaps the jaws if this body has none of that name
        public virtual void Show(string n, float quick = 1) { if (Do(n, quick) < 0) Snap(); }

        // how the body is held on top of its running: turned (degrees), moved and drawn out (parts of its own size), how far the mouth is, where the feet point, and how far Nettle's thorns stand up
        struct Pose { public float pitch, yaw, roll, ahead, rise, tall, mouth, feet, crest; } Pose p; int kind, side = 1; float air, land, shaken, wasY, spines = .4f; Transform[] thorn; static Mesh spine; static readonly float[] Fan = { 0, -34, 34, -66, 66 };
        void Grow()
        {
            if (!spine) { var c = new Wild.Clay(); c.Turn(new[] { .026f, 0, .020f, .08f, .011f, .18f, .001f, .27f }, 6, Matrix4x4.identity, "#ff6b99", "#ffe2a8"); spine = c.Made("nettle thorn"); }
            thorn = new Transform[5]; for (int i = 0; i < 5; i++) { float g = Fan[i] * Mathf.Deg2Rad; thorn[i] = Put(spine, root, new Vector3(Mathf.Sin(g) * .15f, .50f - .05f * (i + 1) / 2, -.10f - .03f * Mathf.Cos(g))); }
        }
        void BeganSmall(string n) { if (kind > 1) return; side = -side; if (n != "recall" && n != "bristle" && n != "glee") Snap(); if (n == "slam") squash = -.42f; if (n == "thorns" || n == "volley" || n == "line") spines = 1.25f; }

        // the somersault of a leap becomes a pounce for Whelp and a spin about herself for Nettle. tumble as the leap says it: from -60 to 140 on its way
        float Pounce(float tumble) { air = tumble != 0 ? Mathf.Clamp01((tumble + 60) / 200) : -1; return kind == 0 ? tumble != 0 ? -26 + 62 * air : 0 : kind == 1 ? tumble != 0 ? 18 * Mathf.Sin(air * Mathf.PI) : 0 : tumble; }
        // after the body has been set: the move on top. mouth: how far the game holds it open, before a bite
        void Play(Vector3 at, float yaw, float v, float mouth, float tilt, float size, float dt)
        {
            if (kind > 1) return; Acting(dt); var g = new Pose { mouth = -1, crest = .4f }; string n = Doing; float t = actT, T = Fight.T; bool up_ = air >= 0;
            if (n == null && !up_ && mouth > .05f) { g.pitch = -15 * mouth; g.ahead = -.07f * mouth; g.tall = -.10f * mouth; } // draws back before it bites
            if (up_) { g.tall = .16f * Mathf.Sin(air * Mathf.PI); g.feet = kind == 0 ? air < .45f ? 62 : -58 : 48; g.yaw = kind == 1 ? 360 * air : 0; g.crest = 1; }
            switch (n)
            {
                // Whelp
                case "nip": { float k = Phase(n, 0, .05f, .09f, .32f); g.ahead = .26f * k; g.pitch = 17 * k; g.roll = 15 * side * k; g.tall = .10f * k; g.feet = 24 * k; break; }
                case "chomp": { float k = Phase(n, 0, .09f, .16f, .34f), w = Phase(n, .16f, .24f, .34f, .54f); g.ahead = .36f * k + .08f * w; g.pitch = 27 * k - 15 * w; g.tall = .18f * k; g.rise = .10f * k; g.feet = 34 * k; g.yaw = 17 * w * Mathf.Sin(t * 42); break; }
                // the teeth stay in: off the ground, feet against the enemy, and shaking its head
                case "hang": { float k = Phase(n, 0, .06f, .44f, .52f); g.ahead = .22f * k; g.rise = .26f * k; g.pitch = -13 * k; g.feet = -68 * k; g.yaw = 23 * k * Mathf.Sin(T * 27); g.roll = 13 * k * Mathf.Sin(T * 27 + 1.1f); g.mouth = .16f * k; break; }
                case "breathe": { float k = Phase(n, 0, .07f, .10f, .18f), w = Phase(n, .11f, .19f, .48f, .68f); g.tall = .20f * k - .05f * w; g.pitch = -21 * k + 13 * w; g.ahead = -.08f * k + .12f * w; g.mouth = 1.25f * w + .2f * k; g.roll = 2.5f * w * Mathf.Sin(T * 60); break; }
                case "slam": { float k = Phase(n, 0, .04f, .10f, .24f), w = Phase(n, .16f, .27f, .34f, .56f); g.tall = -.34f * k + .24f * w; g.rise = .16f * w; g.pitch = -20 * w; g.mouth = 1.2f * w; g.feet = 30 * k; break; }
                case "glee": { float q = Mathf.Clamp01(t / .9f), k = Phase(n, 0, .1f, .8f, .98f); g.rise = .24f * k * Mathf.Abs(Mathf.Sin(q * Mathf.PI * 3)); g.yaw = 360 * Sm(q); g.roll = 9 * k * Mathf.Sin(q * Mathf.PI * 6); g.mouth = .5f * k; break; }
                case "gobble": { float k = Phase(n, 0, .06f, .60f, .78f); g.pitch = -19 * k; g.mouth = k * (.30f + .30f * Mathf.Cos(t * 30)); g.tall = .07f * k * Mathf.Sin(t * 30); g.crest = .4f + .5f * k; break; }
                // Nettle: head down, back up, the thorns leave from there
                case "thorns": { float k = Phase(n, 0, .05f, .20f, .46f); g.pitch = 40 * k; g.rise = .07f * k; g.ahead = -.12f * Phase(n, .05f, .11f, .20f, .46f); g.roll = 5 * k * side; g.tall = .06f * k; g.crest = Shed(t, .05f, .24f, .50f); break; }
                case "volley": { float q = Mathf.Clamp01(t / .50f), k = Phase(n, 0, .08f, .48f, .74f); g.pitch = 30 * k; g.yaw = 720 * q; g.rise = .20f * k; g.tall = .12f * k; g.feet = 40 * k; g.crest = Shed(t, .10f, .46f, .80f); break; }
                case "spit": { float k = Phase(n, 0, .04f, .06f, .26f); g.pitch = -17 * k; g.ahead = -.13f * k; g.tall = -.07f * k; g.roll = 9 * side * k; g.crest = .9f; break; }
                case "line": { float k = Phase(n, 0, .06f, .30f, .62f); g.pitch = 47 * k; g.ahead = .16f * k; g.tall = .20f * k; g.feet = 42 * k; g.crest = Shed(t, .04f, .16f, .60f); break; }
                // stretches for them, bare; at the moment they are back, and shake her
                case "recall": { float k = Phase(n, 0, .10f, .30f, .36f), w = Phase(n, .33f, .37f, .46f, .78f); g.pitch = -23 * k + 25 * w; g.tall = .20f * k - .16f * w; g.ahead = .09f * k - .16f * w; g.roll = 3 * k * Mathf.Sin(T * 70) + 11 * w * Mathf.Sin(T * 34); g.mouth = .7f * k; g.crest = t < .33f ? 0 : .4f + 1.0f * w; break; }
                case "bristle": { float k = Phase(n, 0, .16f, .70f, .98f); g.tall = -.10f * k; g.pitch = 15 * k; g.roll = 4 * k * Mathf.Sin(T * 48); g.crest = .4f + 1.0f * k; g.mouth = .35f * k; break; }
                case "snap": { float k = Phase(n, 0, .05f, .09f, .32f); g.ahead = .24f * k; g.pitch = 21 * k; g.roll = -9 * side * k; g.tall = .10f * k; g.crest = .8f; break; }
            }
            // on the feet again after a leap: it gives, once
            if (up_) land = 1; else if (land > 0) { if (land == 1 && n == null) squash = Mathf.Min(squash, -.20f); land = 0; }
            float r = dt > 0 ? 1 - Mathf.Exp(-46 * dt) : 0; p.pitch += (g.pitch - p.pitch) * r; p.roll += (g.roll - p.roll) * r; p.ahead += (g.ahead - p.ahead) * r; p.rise += (g.rise - p.rise) * r; p.tall += (g.tall - p.tall) * r; p.feet += (g.feet - p.feet) * r; if (Mathf.Abs(g.yaw - p.yaw) > 180) p.yaw += 360 * Mathf.Round((g.yaw - p.yaw) / 360); p.yaw += (g.yaw - p.yaw) * r;
            float big = s * size; var turn = Quaternion.Euler(tilt + p.pitch, yaw * Mathf.Rad2Deg + p.yaw, p.roll); // turned about the middle of the body and not about its feet, so that it does not dive into the ground
            var mid = new Vector3(0, .30f * big, 0); root.position += Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * new Vector3(0, 0, p.ahead * big) + mid - turn * mid + Vector3.up * p.rise * big; root.rotation = turn;
            var z = root.localScale; root.localScale = new Vector3(z.x * (1 - p.tall * .45f), z.y * (1 + p.tall), z.z * (1 - p.tall * .45f)); if (g.mouth >= 0) { up.localRotation = Quaternion.Euler(-34 * g.mouth, 0, 0); low.localRotation = Quaternion.Euler(27 * g.mouth, 0, 0); open = g.mouth; }
            if (Mathf.Abs(p.feet) > .5f) { l.localRotation = Quaternion.Euler(p.feet, 0, 0); this.r.localRotation = Quaternion.Euler(p.feet * .82f, 0, 0); }
            if (thorn == null) return; spines += (g.crest - spines) * (dt > 0 ? 1 - Mathf.Exp(-(g.crest < spines ? 60 : 24) * dt) : 0);
            for (int i = 0; i < thorn.Length; i++) { float k = Mathf.Max(.001f, spines); thorn[i].localScale = new Vector3(.6f + .4f * Mathf.Min(1, k), k, .6f + .4f * Mathf.Min(1, k)); thorn[i].localRotation = Quaternion.Euler(-62 + 34 * Mathf.Clamp01(spines), 0, -Fan[i] * .75f); }
        }
        static float Sm(float x) { return x * x * (3 - 2 * x); }
        // they stand up, are gone while the shots last (from a to b), and have grown again at c
        static float Shed(float t, float a, float b, float c) { return t < a ? 1.3f : t < b ? 0 : .4f * Mathf.Clamp01((t - b) / (c - b)); }
    }
}
