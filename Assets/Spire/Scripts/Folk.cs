// The people in the rooms: whoever keeps the counter, guests who sit, others who look at the wares. They come with the room and go with it. Where they stand is worked out beforehand (SpireRooms/people.txt).
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public partial class Folk // Servers.cs: the two who serve beer in the casino
    {
        class One { public char kind; public Vector2 p; public float a, sit, turn, seed; public string cls; public bool fem; public Look look; public Rig rig; public Garb.Plan garb; public string shop; public Vector2 home, to; public bool walks; public float rest, sp, a0; } readonly List<One> all = new List<One>(); int made; float wait;
        /// free seats of the room, for the hero: place, way to look, height
        public class Seat { public Vector3 p; public float a, h; } public readonly List<Seat> Free = new List<Seat>(); public static Seat Sitting; static readonly Dictionary<int, string> rows = new Dictionary<int, string>();
        static readonly HashSet<string> women = new HashSet<string> { "Sefa", "Maribel", "Yarrow", "Petra", "Hesper", "Linnet", "Imogen", "Asha" };
        /// whether a keeper is a woman
        public static bool Woman(string n) { return women.Contains(n) || Array.IndexOf(new[] { "Gudrun", "Weaver Inga", "Herbalist Runa", "Cidermaker Alda", "Barkeeper Sanna" }, n) >= 0; }
        static ClassD Class(string id) { return Array.Find(DB.Classes, c => c.id == id) ?? DB.Classes[0]; }

        public Folk(int room, ShopD shop, Func<float, float, Vector3> place, float turn)
        {
            if (rows.Count == 0) { var t = Resources.Load<TextAsset>("SpireRooms/people"); if (t) foreach (var l in t.text.Split('\n')) { int k = l.IndexOf('|'); if (k > 0) rows[int.Parse(l.Substring(0, k))] = l.Trim(); } } string s; if (!rows.TryGetValue(room, out s)) return; var R = new System.Random(room * 97 + 13); var q = s.Split('|');
            for (int i = 2; i < q.Length; i++)
            {
                var w = q[i].Split(' '); Func<int, float> f = k => float.Parse(w[k], CultureInfo.InvariantCulture); var at = place(f(1), f(2)); float a = turn - f(3); if (w[0] == "f") { Free.Add(new Seat { p = at, a = a, h = f(4) }); continue; }
                bool deal = w[0] == "d", keep = w[0] == "k", fem = keep && shop != null && shop.keeper != "" ? Woman(shop.keeper) : R.NextDouble() < .5; bool climber = false; string cls = climber ? "dance" : "healer"; if (Array.Find(DB.Classes, c => c.id == cls) == null) cls = DB.Classes[R.Next(DB.Classes.Length)].id;
                var L = Looks.Fresh(cls, fem).Copy(); L.skin = Looks.Hex(Looks.Skins[R.Next(7)]); L.hair = L.tip = Looks.Hex(Looks.Hairs[R.Next(9)]); L.eye = Looks.Hex(Looks.Eyes[R.Next(6)]); int[] st = fem ? new[] { 2, 3, 4, 5, 7, 8, 9, 10, 11, 14, 15, 20, 22, 23 } : new[] { 0, 1, 5, 8, 24, 25, 27, 28, 30, 31, 32, 33, 37, 39, 41 }; L.style = st[R.Next(st.Length)]; if (keep) Arcade.Dress(room, L); L.hat = 0; L.height = (float)R.NextDouble() * 1.2f - .6f; L.fat = (float)R.NextDouble() * .7f; L.eyes = R.Next(4); L.brows = R.Next(4);
                all.Add(new One { kind = deal ? 'k' : w[0][0], p = new Vector2(at.x, at.z), a = a, turn = a, sit = w[0] == "s" ? f(4) : 0, garb = climber ? null : Garb.Pick(R, fem, deal ? "bank" : keep ? shop != null ? shop.k : "" : null), cls = cls, fem = fem, look = L, seed = (float)R.NextDouble() * 9, shop = keep && shop != null ? shop.n : null, home = new Vector2(at.x, at.z), a0 = a, walks = w[0] == "g", rest = 2 + (float)R.NextDouble() * 9 });
            }
            // nobody twice in one room (Owen): whoever is no keeper changes clothes and hair until nobody else has the same (Alikes.cs)
            var R2 = new System.Random(room * 31 + 7); for (int i = 0; i < all.Count; i++) { var o = all[i]; if (o.kind == 'k' || o.garb == null) continue; for (int t = 0; t < 40; t++) { string cut = Rig.Tailor("somebody", o.garb); int hue = Towns.Hue(o.look.hair); bool twin = false; for (int j = 0; j < all.Count && !twin; j++) { var e = all[j]; if (j == i || e.garb == null || e.fem != o.fem || e.kind != 'k' && j > i) continue; bool same = Rig.Tailor("somebody", e.garb) == cut, hair = Alikes.Alike(Towns.Hue(e.look.hair), hue); twin = same && (hair || t < 25) || hair && e.look.style == o.look.style; } if (!twin) break; o.garb = Garb.Pick(R2, o.fem, null); o.look.hair = o.look.tip = Looks.Hex(Looks.Hairs[R2.Next(9)]); } }
            Serving(room, place, turn);
        }
        /// sitting: thighs level, shins down, the hips as high as the seat
        public static float[] Sit(float h, float T, float seed)
        {
            var p = new float[29]; float s = Mathf.Sin(T * .7f + seed), talk = Mathf.Clamp01(Mathf.Sin(T * .23f + seed * 3) * 3 - 1.4f); float th = -1.42f; p[18] = th; p[22] = th + .06f; p[21] = 1.40f; p[25] = 1.30f; p[20] = -.12f; p[24] = .12f; p[4] = .10f + s * .015f; p[7] = -.05f + .03f * s; p[8] = Mathf.Sin(T * .31f + seed) * .3f;
            p[10] = -.62f - talk * (.35f + .15f * Mathf.Sin(T * 3.1f + seed)); p[13] = -1.02f - talk * .35f * Mathf.Sin(T * 2.3f); p[11] = .22f; p[14] = -.60f; p[17] = -1.05f; p[15] = -.22f; p[26] = 1.45f; float leg = (.45f * Mathf.Cos(th) + .45f * Mathf.Cos(th + 1.40f)) * Mathf.Cos(.12f); p[0] = h + .10f - (leg + .05f); return p;
        }
        static float[] Stands(One o, float T, bool near)
        {
            var p = new float[29]; float s = Mathf.Sin(T * 1.6f + o.seed), slow = Mathf.Sin(T * .37f + o.seed), g = Mathf.Clamp01(Mathf.Sin(T * (o.kind == 'k' ? .5f : .29f) + o.seed) * 3 - 1.5f); p[10] = .05f; p[12] = -.14f; p[13] = -.2f; p[14] = .05f; p[16] = .14f; p[17] = -.22f; p[20] = -.05f; p[24] = .05f; p[26] = 1.45f; p[4] = .02f + .02f * s; p[7] = -.015f * s; p[8] = slow * (near ? .08f : .35f); p[0] = -.006f * (1 + s); p[3] = .03f * slow; p[6] = -.03f * slow;
            if (o.kind == 'k') { p[14] = -.45f; p[17] = -.95f; p[15] = -.15f; p[10] = Mathf.Lerp(-.45f, -.85f, g); p[13] = Mathf.Lerp(-.95f, -1.25f - .25f * Mathf.Sin(T * 4), g); p[11] = .15f; p[4] = .06f + .02f * s; }
            // a hand at the chin, or pointing at something on the shelf
            else { p[10] = Mathf.Lerp(p[10], -.75f, g); p[13] = Mathf.Lerp(p[13], -1.9f, g); p[11] = .3f * g; p[7] += .16f; } return p;
        }
        public void Tick(Hero H, float dt, bool seen)
        {
            wait -= Time.unscaledDeltaTime; if (made < all.Count && wait <= 0 && (all[made].garb == null || WearData.Warm(Rig.Tailor("somebody", all[made].garb), all[made].fem))) { wait = .06f; var o = all[made++]; var r = new Rig("somebody", 1, 1, Class(o.cls).stance); if (o.garb != null) r.Planned(o.garb); Uniform(o, r); r.WearSoon(o.cls, o.fem, o.look, o.garb); r.Armed(false); r.cls = o.cls; o.rig = r; if (o.shop != null) Faces.Keepers[o.shop] = r; var p0 = o.kind == 's' ? Sit(o.sit, 0, o.seed) : Stands(o, 0, false); Array.Copy(p0, r.cur, 29); }
            if (seen) Serve(H, dt); float T = Time.time; foreach (var o in all) if (o.rig != null)
                {
                    if (o.rig.Fitting()) { o.rig.root.gameObject.SetActive(false); continue; } if (o.rig.root.gameObject.activeSelf != seen) { o.rig.root.gameObject.SetActive(seen); o.rig.Still(); } if (!seen) continue; if (o.kind == 'b') { Carries(o, T, dt); continue; } var d = H.pos - new Vector3(o.p.x, 0, o.p.y); d.y = 0; bool near = d.magnitude < (o.kind == 'k' ? 4.2f : 2.2f) && o.kind != 's'; if (o.walks) { Stroll(o, d, dt); if (o.sp > .12f) { o.turn += Mathf.DeltaAngle(o.turn * Mathf.Rad2Deg, Mathf.Atan2(o.to.x - o.p.x, o.to.y - o.p.y) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-7 * dt)); o.rig.Free = o.rig.Steps = true; o.rig.Set(new Vector3(o.p.x, Floor, o.p.y), o.turn, o.rig.StrideOwn(Person.Rest, o.sp, dt) /* Otto 4/07 */, 20, dt); o.rig.After(dt); continue; } } float want = near ? Mathf.Atan2(d.x, d.z) : o.a; o.turn += Mathf.DeltaAngle(o.turn * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-2.6f * dt));
                    var pose = o.kind == 's' ? Seated(o, T, dt) : Stands(o, T, near); if (o.kind != 's') { o.rig.Steps = true; o.rig.Free = o.kind != 'k'; } o.rig.Set(new Vector3(o.p.x, Floor, o.p.y), o.turn, pose, 8, dt); Drinks(o, false); o.rig.After(dt); Drinks(o, true);
                }
        }
        // who looks round in a shop walks from one thing to the next, never through a table or a neighbour, and stops for the hero
        void Stroll(One o, Vector3 hero, float dt)
        {
            var d = o.to - o.p; float m = d.magnitude; bool go = o.rest <= 0 && m > .12f; if (go && new Vector2(hero.x, hero.z).magnitude < .85f && Vector2.Dot(new Vector2(hero.x, hero.z).normalized, d / m) > .2f) go = false; if (go && Crossed(o, d / m)) go = false; o.sp = Mathf.Lerp(o.sp, go ? 1.05f : 0, 1 - Mathf.Exp(-6 * dt)); if (go) { o.p += d / m * Mathf.Min(m, o.sp * dt); return; }
            if (o.rest <= 0) { if (m <= .12f) { o.rest = UnityEngine.Random.Range(4f, 13f); o.a = (o.p - o.home).magnitude < .3f ? o.a0 : o.turn + UnityEngine.Random.Range(-1.2f, 1.2f); } return; } o.rest -= dt; if (o.rest > 0) return;
            for (int k = 0; k < 7; k++) { float g = UnityEngine.Random.value * 6.283f, r = UnityEngine.Random.Range(1.3f, 4.5f); var q = k == 0 && (o.p - o.home).magnitude > 1 && UnityEngine.Random.value < .5f ? o.home : o.p + new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * r; bool ok = Inside.Clear(new Vector3(o.p.x, Floor, o.p.y), new Vector3(q.x, Floor, q.y)); if (ok) foreach (var e in all) if (e != o) { var s = q - o.p; float t = Mathf.Clamp01(Vector2.Dot(e.p - o.p, s) / s.sqrMagnitude); if ((o.p + s * t - e.p).magnitude < .62f && (t > .05f)) { ok = false; break; } } if (ok) { o.to = q; return; } } o.to = o.p; o.rest = 3;
        }
        public bool Here { get { if (made < all.Count) return false; foreach (var o in all) if (o.rig == null || !o.rig.Dressed) return false; return true; } }
        public float Floor = .2f;
        public void Drop() { foreach (var o in all) if (o.rig != null) { if (o.shop != null) Faces.Keepers.Remove(o.shop); o.rig.Destroy(); } all.Clear(); Free.Clear(); Sitting = null; }
        /// nobody walks through them
        public Vector3 Push(Vector3 p) { foreach (var o in all) { var d = new Vector2(p.x, p.z) - o.p; float m = d.magnitude; if (m < .5f && m > .001f) { d *= .5f / m; p.x = o.p.x + d.x; p.z = o.p.y + d.y; } } return p; }
    }
}
