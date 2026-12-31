// How the leaves of a door hang and swing. By Hugo, for Owen (30 December): "windows clear", "make another agent just for doors".
// The leaves of the city (SpireRooms/cityleaves.bytes) are made from the doors as they are painted on the houses (ready/hugo/1/doors.py), so that nothing changes when one presses E: the same boards, colours and knob, and glass in the same place.
// They turn about the edge of the leaf itself, so that none cuts through its frame. The doors out in the land have no such file and hang as they always did.
using System;
using UnityEngine;

namespace SpireTest
{
    public class DoorLeaf
    {
        static byte[] pack; /// the leaves of one door of the city, packed as a room is; null if there are none
        public static byte[] Of(int i)
        {
            if (pack == null) { var t = Resources.Load<TextAsset>("SpireRooms/cityleaves"); pack = t ? t.bytes : new byte[4]; if (t) Resources.UnloadAsset(t); }
            int n = BitConverter.ToInt32(pack, 0); for (int k = 0; k < n; k++) if (BitConverter.ToInt32(pack, 4 + k * 12) == i) { var b = new byte[BitConverter.ToInt32(pack, 12 + k * 12)]; Buffer.BlockCopy(pack, BitConverter.ToInt32(pack, 8 + k * 12), b, 0, b.Length); return b; } return null;
        }

        // hang: 0 where the opening lies (metres before the middle of the wall), 1 half its width, 2 its height, 3 round above, 4 how far knob and panels stand out, 5 from which height on, 6 how thick a leaf is, 7 and 8 how far it turns into the room and into the street
        readonly RoomD D; readonly Vector3 at; readonly Quaternion R; readonly bool own; readonly float thick, wide; readonly int id; Mesh sheet; Material clear; Texture2D pic; ResourceRequest ask; Vector3[] hinge;
        /// where the plane of the opening lies, half its width and its height
        public readonly float Z; public readonly Vector2 Half; public float Round { get { return own ? D.hang[3] : 0; } }
        public Vector4 Before { get { return own ? new Vector4(D.hang[4], D.hang[5], 0, 0) : Vector4.zero; } }
        public Matrix4x4 Plane { get { return Matrix4x4.TRS(at + R * new Vector3(0, 0, Z), R, Vector3.one).inverse; } }
        /// how far in the shut leaf reaches: here the eye of the room has to stop
        public float Back { get { return own ? Mathf.Min(-.15f, D.zf - thick - .03f) : -.15f; } }
        public bool Pane { get { return own && D.pane != null && D.pane.Length >= 5; } }

        public DoorLeaf(int id, RoomD d, Vector3 at, Vector3 out_, float w, float h)
        {
            D = d; this.id = id; this.at = at; R = Quaternion.LookRotation(out_); own = d.hang != null && d.hang.Length >= 9; Z = own ? d.hang[0] + .004f : .10f; Half = own ? new Vector2(d.hang[1], d.hang[2]) : new Vector2(w / 2, h); thick = own ? d.hang[6] : .07f; int n = d.leaf.Length / 2, real = 0;
            hinge = new Vector3[n]; for (int i = 0; i < n; i++) { hinge[i] = new Vector3(d.leaf[i * 2], 0, d.leaf[i * 2 + 1]); if (Side(i) != 0) real++; } wide = Half.x * 2 / Mathf.Max(1, real);
        }
        // which way a leaf turns; 0: it stands still (the lining of the frame)
        float Side(int i) { return own ? D.leaf[i * 2 + 1] : D.leaf[i * 2 + 1] < 0 ? -1 : 1; }

        /// the leaf where it is when the door is this far open (0 to 1)
        public void Turn(Transform leaf, int i, float open, bool inward)
        {
            float x = D.leaf[i * 2], e = Mathf.SmoothStep(0, 1, open);
            // out in the land the frame on the inside is narrower: the leaf gives way a little, so that it does not cut through it
            if (!own) { float k = inward ? Mathf.Lerp(1, .8f, Mathf.Clamp01(e * 5)) : 1; leaf.localScale = new Vector3(k, 1, 1); leaf.SetPositionAndRotation(at + R * new Vector3(x * k, 0, D.zf), R * Quaternion.Euler(0, e * (inward ? -82 : 88) * D.leaf[i * 2 + 1], 0)); return; }
            // it turns about its edge on the side to which it opens
            var q = Quaternion.Euler(0, e * (inward ? -D.hang[7] : D.hang[8]) * Side(i), 0); var c = new Vector3(0, 0, inward ? -thick : 0); leaf.SetPositionAndRotation(at + R * (new Vector3(x, 0, D.zf) + c - q * c), R * q);
        }
        /// is a place out of the way of a door that falls shut from there?
        public bool Free(Vector3 p, bool inward, float open)
        {
            var q = Quaternion.Inverse(R) * (p - at); float deep = (q.z - D.zf) * (inward ? -1 : 1), now = Mathf.SmoothStep(0, 1, open) * 88; if (deep < -.17f) return true;
            for (int i = 0; i < hinge.Length; i++) { float s = Side(i); if (s == 0) continue; float along = (hinge[i].x - q.x) * s; if (along * along + deep * deep > (wide + .3f) * (wide + .3f)) continue; if (along < -.25f) continue; if (Mathf.Atan2(deep, along) * Mathf.Rad2Deg < now + 14) return false; } return true;
        }
        /// does one see the leaves, or would one if they stood open to the other side?
        public bool Seen(Camera C)
        {
            for (int i = 0; i < hinge.Length; i++) { float s = Side(i); if (s != 0) for (int side = -1; side < 2; side++) for (int k = 0; k < 4; k++) for (int j = 0; j < 4; j++) { float a = wide * k / 3f; var v = C.WorldToViewportPoint(at + R * new Vector3(hinge[i].x - (side == 0 ? a * s : 0), .05f + j * (Half.y - .05f) / 3, D.zf + side * a)); if (v.z > 0 && v.x > -.12f && v.x < 1.12f && v.y > -.12f && v.y < 1.12f) return true; } } return false;
        }
        /// real glass in the opening of the leaf
        public void Glass(GameObject leaf, int i)
        {
            if (!Pane || i > 0) return; if (!clear) { var s = Resources.Load<Shader>("SpireShaders/SpirePane"); if (!s || !s.isSupported) return; clear = new Material(s) { name = "Glass of a door" }; }
            float x = D.leaf[0], z = -thick * .5f; var q = D.pane; sheet = new Mesh { name = "Glass of a door", vertices = new[] { new Vector3(q[0] - x, q[1], z), new Vector3(q[2] - x, q[1], z), new Vector3(q[2] - x, q[3], z), new Vector3(q[0] - x, q[3], z) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; sheet.RecalculateBounds();
            var g = new GameObject("Glass"); g.transform.SetParent(leaf.transform, false); g.AddComponent<MeshFilter>().sharedMesh = sheet; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = clear; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; if (Outlook.Clear) ask = Resources.LoadAsync<TextAsset>("SpireOut/d" + id);
        }
        /// eye: metres of the eye before the opening. In the street the glass glows yellow as on the painted door, and turns clear as one goes in. street: is the street drawn? If not, a picture of it stands behind the glass
        public void Look(bool street, float eye)
        {
            if (!clear) return; clear.SetFloat("_In", Outlook.Clear ? Mathf.SmoothStep(0, 1, -eye / .9f) : 0); clear.SetFloat("_Shut", !street && pic ? 1 : 0); if (ask == null || !ask.isDone) return;
            // the picture of the street: a place, the way out, a box (12 numbers), and a jpg
            var t = ask.asset as TextAsset; ask = null; if (!t) return; var b = t.bytes; Resources.UnloadAsset(t); if (b.Length < 60 || BitConverter.ToInt32(b, 0) != 2) return; Func<int, Vector4> f = k => new Vector4(BitConverter.ToSingle(b, 4 + k * 12), BitConverter.ToSingle(b, 8 + k * 12), BitConverter.ToSingle(b, 12 + k * 12), 0); var j = new byte[b.Length - 52]; Buffer.BlockCopy(b, 52, j, 0, j.Length);
            var p = new Texture2D(2, 2, TextureFormat.RGB24, true, true) { name = "Street behind a door", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; if (!p.LoadImage(j, false)) { UnityEngine.Object.Destroy(p); return; } p.Compress(false); p.Apply(false, true); pic = p;
            clear.SetTexture("_Pic", pic); clear.SetFloat("_Size", pic.width); clear.SetVector("_At", f(0)); clear.SetVector("_Way", f(1)); clear.SetVector("_Lo", f(2)); clear.SetVector("_Hi", f(3));
        }
        public void Drop() { if (sheet) UnityEngine.Object.Destroy(sheet); if (clear) UnityEngine.Object.Destroy(clear); if (pic) UnityEngine.Object.Destroy(pic); sheet = null; clear = null; pic = null; ask = null; }
    }
}
