// In and out of the Gilded Lute as at every other house (Owen, 30 December: "The tavern needs to be just like the other buildings"). By Hugo.
// The same prompt, the same way through the middle of the door, the same eye behind the hero, the same door that swings into the room before him and into the street on the way out, and shuts behind him.
// The room itself is not loaded: it stands in the city (Inn.cs) and is only drawn while somebody can see it. While one is in it with the door shut, the city outside is not drawn either.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Inn
    {
        const float Leafw = 4.965f, High = 3.08f; // where the leaves hang in the wall, and how high they are
        static readonly List<Vector3> way = new List<Vector3>(); static bool goingIn, inward, closing, stood, cityOff, inHouse; static float autoT, shut, rest; static Vector3 eye, look; static DoorLeaf reach; static Renderer[] street;
        /// he is led through the door
        public static bool Auto { get { return way.Count > 0; } }
        /// the eye is under the roof of the tavern
        public static bool EyeIn { get { return built && inHouse; } }
        static Vector3 Mid { get { return World(0, Leafw); } } static Vector3 Outward { get { return new Vector3(-S8, 0, -C8); } }

        static void Pass(bool inTo)
        {
            var P = Fight.P; if (Auto || P == null || inTo == me_ || leaf[0] == null) return; Steed.Off(); goingIn = inTo; DoorSeen.Went(DoorSeen.Tavern, inTo); /* NET-DOOR 1 */ autoT = 0; rest = 1; closing = false; if (open < .03f) inward = inTo; eye = Cam.C.transform.position; look = Cam.Look; Fight.Lock = null; Street(true); foreach (float w in inTo ? new[] { Leafw + 1.35f, Leafw + .05f, 2.65f } : new[] { 3.8f, Leafw - .05f, Leafw + 2.3f }) way.Add(World(0, w));
        }
        /// the way he is led; nothing when he walks by himself
        public static Vector3? Lead(Vector3 p)
        {
            if (!Auto) return null; var d = way[0] - p; d.y = 0; float s = Vector3.Dot(p - Mid, Outward); bool wait = goingIn ? way.Count > 1 && s < 1.5f && open < .55f : way.Count == 2 && s < -.7f && open < .5f; if (wait) return d.normalized * .04f; return d.magnitude < .02f ? Vector3.zero : d.normalized * .40f;
        }
        // the door: opens for whoever is led through it, and shuts when neither he nor the eye stands where the leaves pass; out of sight, or after four seconds, it changes sides rather than wait longer
        static void Doors(Hero P, float dt)
        {
            if (!leaf[0]) return; if (Auto && (Game.Now != Mode.City || (P.pos - Mid).sqrMagnitude > 100)) /* taken elsewhere on the way */ { way.Clear(); closing = true; } if (Auto)
            {
                autoT += dt; var d = way[0] - P.pos; d.y = 0; if (autoT > 9) { P.pos = way[way.Count - 1]; Local(P.pos, out pu, out pw); me_ = goingIn; level = 0; way.Clear(); } else if (d.magnitude < .16f) way.RemoveAt(0);
                if (way.Count == 0) { closing = true; shut = Time.time + .4f; if (goingIn) Hud.Note("The Gilded Lute", 1.8f); if (!FirstEye.On) { Cam.Yaw = Mathf.Atan2(look.x, look.z); Cam.Pitch = -Mathf.Asin(Mathf.Clamp(look.y, -.5f, .5f)); } Inside.Hand(); }
            }
            // the same sums as at the other doors (DoorLeaf): two leaves, each half as wide as the opening
            if (reach == null) reach = new DoorLeaf(-1, new RoomD { leaf = new[] { 1.13f, 1f, -1.13f, -1f }, zf = 0, hang = new[] { 0, 1.13f, High, 1f, 0, 0, .09f, 84, 102 } }, Mid, Outward, 2.26f, High);
            bool want = Auto, clear = true; if (!Auto && open > 0)
            {
                var c = Cam.C ? Cam.C.transform.position : P.pos; clear = reach.Free(P.pos, inward, open) && reach.Free(c, inward, open); if (closing) { if (clear && Time.time > shut) closing = false; else if (Time.time > shut + .6f && (Time.time > shut + 4 || !Cam.C || !reach.Seen(Cam.C)) && reach.Free(P.pos, !inward, open) && reach.Free(c, !inward, open)) { inward = !inward; closing = false; clear = true; } }
            }
            DoorSeen.Sway(DoorSeen.Tavern, Mid, Outward, 1.13f, Auto || closing, reach, open, ref want, ref inward, ref clear); // NET-DOOR 2: others on their way through hold it open
            float was = open; if (want || !closing && clear) open = Mathf.MoveTowards(open, want ? 1 : 0, dt / (inward ? .8f : .65f)); var at = Mid + Vector3.up; if (open > was && !stood) { stood = true; Sfx.Play("door_o", .45f, 1, at); } if (stood && !want && open < .06f) { stood = false; Sfx.Play("door_c", .40f, 1, at); }
            float a = Mathf.SmoothStep(0, 1, open); for (int s = 0; s < 2; s++) { int k = s == 0 ? -1 : 1; leaf[s].localPosition = new Vector3(k * (1.135f - (inward ? .05f * a : 0)), Fy, 26.04f); leaf[s].localRotation = Quaternion.Euler(0, -k * a * (inward ? -84 : 102), 0); }
        }
        // what lies before one at the door, as in every shop
        static bool Prompt(Hero P, float u, float w)
        {
            if (Auto || leaf[0] == null || P.down || Folk.Sitting != null) return Auto; if (!me_ && new Vector2(u, w - Leafw - 1.2f).magnitude < 1.7f) { Wild.Here = new Spot { p = P.pos, r = 2, quiet = true, say = "Enter The Gilded Lute", go = () => Pass(true) }; return true; }
            if (me_ && level == 0 && new Vector2(u, w - 3.95f).magnitude < 1.0f) { Wild.Here = new Spot { p = P.pos, r = 2, quiet = true, say = "Go out", go = () => Pass(false) }; return true; } return false;
        }
        // the city outside while one is in with the door shut: not drawn. The walls, the room and the doors of the tavern stay
        static void Street(bool on)
        {
            if (cityOff == !on) return; cityOff = !on; if (street == null && !on) { var L = new List<Renderer>(); Transform city = up ? up.parent : null; if (city) foreach (var r in city.GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(up) && !inner.Contains(r) && r != shellR) L.Add(r); street = L.ToArray(); }
            if (street != null) foreach (var r in street) if (r) r.forceRenderingOff = !on; Isle.Off = on ? 0 : 7;
        }
        // after everything has moved: where the eye is, and what is drawn
        static void Drawn()
        {
            inHouse = false; if (Cam.C) { var e = Cam.C.transform.position; float u, w; Local(e, out u, out w); inHouse = e.y < 6.3f && On(In0, u, w, .1f); } Street(!(me_ && inHouse && !Auto && open <= 0 && leaf[0] != null && Game.Now == Mode.City && !Inside.On && !Cave.On && !Duel.On));
        }
        /// the eye while he is led: on a line through the middle of the door, the same as in Inside.Look
        public static bool Eye(Camera C, float dt)
        {
            if (!Auto || !built) return false; var P = Game.I.hero; var f = goingIn ? -Outward : Outward; var mid = Mid; float s = Vector3.Dot(P.pos - mid, f), behind = goingIn ? Mathf.Lerp(3.0f, 2.0f, Mathf.SmoothStep(0, 1, (s + 1.5f) / 3f)) : 3.0f; var axis = mid + f * (s - behind); var body = P.pos - f * behind; float k = Mathf.Clamp01(autoT * 1.4f);
            var e = Vector3.Lerp(body, axis, k); e.y = Mathf.Min(P.pos.y + 1.72f, High - .34f); var l = (P.pos + Vector3.up * 1.25f + f * 1.5f - e).normalized; float q = 1 - Mathf.Exp(-(3 + autoT * 5) * dt); eye = Vector3.Lerp(eye, e, q); look = Vector3.Slerp(look, l, q); if (autoT > 1.2f && Mathf.Abs(Vector3.Dot(eye - mid, f)) < 1) { var x = Vector3.Cross(Vector3.up, f); float side = Vector3.Dot(eye - mid, x); eye -= x * (side - Mathf.Clamp(side, -.8f, .8f)); eye.y = Mathf.Min(eye.y, High - .3f); }
            C.fieldOfView = Mathf.Lerp(C.fieldOfView, 62, 1 - Mathf.Exp(-4 * dt)); C.transform.position = eye; C.transform.rotation = Quaternion.LookRotation(look); Cam.Eye = eye; Cam.Look = look; if (!FirstEye.On) { Cam.Yaw = Mathf.Atan2(look.x, look.z); return true; }
            var m = Hud.Open ? Vector2.zero : SpireTest.In.Look * Cam.Sens * .052f; m.y *= .7f; rest = m.sqrMagnitude > 1e-9f ? 0 : rest + dt; Cam.Yaw += m.x; Cam.Pitch = Mathf.Clamp(Cam.Pitch - (Set.Invert ? -m.y : m.y), FirstEye.Lo(-.5f), FirstEye.Hi(1.0f)); if (rest > .8f) { float g = 1 - Mathf.Exp(-3.5f * dt); Cam.Yaw += Mathf.DeltaAngle(Cam.Yaw * Mathf.Rad2Deg, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * g; Cam.Pitch = Mathf.Lerp(Cam.Pitch, .05f, g); }
            FirstEye.Eye(C, dt); look = Cam.Look; return true;
        }
    }
}
