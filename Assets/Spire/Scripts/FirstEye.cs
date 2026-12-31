// The view out of the hero's own eyes: for trying out, in the Unity editor only (Dev mode, page Move, or F6). By Jerry Jr, for Owen.
// The eye sits a little before the face and goes along with the head, softened. Hair and helmet are not drawn while one looks out from under them, but they still throw their shadow.
// Three places ask for it at the end of their own camera: Cam.Tick (Game.cs), Cave.Eye and Inside.Look. A film, the creator or an open menu that shows the figure keep their own view.
using UnityEngine;

namespace SpireTest
{
    public static class FirstEye
    {
        const float Before = .145f, Above = .075f, Wide = 72, Near = .04f, Soft = 26; // metres before the middle of the head and over its joint, how wide one sees, what is nearer is not drawn, how closely it follows the head
        static bool on; static Vector3 off; static bool fresh = true; static Renderer hair, helm; static float nearWas = -1;
        public static bool On { get { return Dev.Allowed && on; } }
        public static void Set(bool b) { if (!Dev.Allowed || on == b) return; on = b; fresh = true; Hud.Note(on ? "First person. F6 goes back" : "Behind the hero again", 1.8f); }
        // how far one can look up and down
        public static float Lo(float v) { return On ? -1.35f : v; } public static float Hi(float v) { return On ? 1.35f : v; }

        /// at the head of every picture: everything as it was, and the key
        public static void Begin(Camera C)
        {
            if (!Dev.Allowed) return; if (hair) hair.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; if (helm) helm.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; hair = helm = null; if (nearWas > 0) { C.nearClipPlane = nearWas; nearWas = -1; }
            if (Key_ && !In.Chat && !In.Robot && Game.Now != Mode.Pick) Set(!on);
        }
        /// the camera of the game is where it belongs: from here it goes into the head
        public static void Eye(Camera C, float dt)
        {
            Inside.Ease(C, dt); if (!On || Cam.Watch != null) return; var P = Game.I.hero; if (P == null) return; var f = P.rig.man; var rot = Quaternion.Euler(Cam.Pitch * Mathf.Rad2Deg, Cam.Yaw * Mathf.Rad2Deg, 0); var ahead = new Vector3(Mathf.Sin(Cam.Yaw), 0, Mathf.Cos(Cam.Yaw));
            bool there = f != null && f.bones != null && f.Head >= 0 && f.Head < f.bones.Length && f.bones[f.Head] && f.root.gameObject.activeInHierarchy; float s = there ? f.size : 1; var h = there ? f.bones[f.Head].position - P.pos : Vector3.up * (1.55f + P.height);
            if (fresh || (h - off).sqrMagnitude > 1) { off = h; fresh = false; } else off = Vector3.Lerp(off, h, 1 - Mathf.Exp(-Soft * dt));
            var e = P.pos + off + (Vector3.up * Above + ahead * Before) * s; float k = Fight.trauma * Fight.trauma * .08f * SpireTest.Set.Shake / 100; e += rot * new Vector3(Mathf.PerlinNoise(Time.unscaledTime * 25, 0) - .5f, Mathf.PerlinNoise(0, Time.unscaledTime * 25) - .5f, 0) * k;
            if (there) { hair = f.hair != null ? f.hair.Skin : null; helm = f.helm != null ? f.helm.skin : null; if (hair) hair.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; if (helm) helm.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; }
            nearWas = C.nearClipPlane; C.nearClipPlane = Near; C.fieldOfView = Wide * SpireTest.Set.Fov / 100; C.transform.SetPositionAndRotation(e, rot); Cam.Eye = e; Cam.Look = rot * Vector3.forward;
        }
#if ENABLE_INPUT_SYSTEM
        static bool Key_ { get { var k = UnityEngine.InputSystem.Keyboard.current; return k != null && k.f6Key.wasPressedThisFrame; } }
#else
        static bool Key_ { get { return Input.GetKeyDown(KeyCode.F6); } }
#endif
    }
}
