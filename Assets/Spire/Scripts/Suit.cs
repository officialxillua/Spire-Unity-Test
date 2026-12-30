// What a figure wears. Every outfit of the game, cut to the new bodies piece by piece (Resources/SpireSuits, made by suit/make.py). A body and its pieces become one skin,
// so the sliders of the creator, the springs under the skin and the cloth work on them as on anything else.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace SpireTest
{
    public static class Suit
    {
        [Serializable] class SetC { public string id; public string[] t; } [Serializable] class SuitFile { public SetC[] sets, coms; public int[] kinds; }
        class Net { public int bone, kind, C, R; public Vector3[] home, off, nrm; public Vector2[] uv; public byte[] col; public ushort[] I; }
        class Piece { public Color32[] pal; public byte[] mat; public Vector3[] P, N; public byte[] col, paint; public int[] bind; public ushort[] I; public Net[] nets; }
        static SuitFile file; static readonly Dictionary<string, byte[]> packs = new Dictionary<string, byte[]>(); static readonly List<string> order = new List<string>(), madeOrder = new List<string>(); static readonly Dictionary<string, Geo.Skin> made = new Dictionary<string, Geo.Skin>();
        public static void Reset() { packs.Clear(); order.Clear(); made.Clear(); madeOrder.Clear(); file = null; }
        static byte[] Pack(string n) { byte[] d; if (packs.TryGetValue(n, out d)) return d; var t = Resources.Load<TextAsset>("SpireSuits/" + n); d = t ? t.bytes : null; if (t) Resources.UnloadAsset(t); packs[n] = d; order.Add(n); if (order.Count > 5) { packs.Remove(order[0]); order.RemoveAt(0); } return d; }
        static int Own(int kind) { return kind > 63 ? (kind - 64) / 5 : kind; } static readonly string[] CaveDye = { "#c98a2c", "#2f7a78", "#4f6f94" }; static bool Common(int kind) { return kind > 19; }
        static bool Find(byte[] d, int slot, int kind, bool fem, out int at, out int len) { at = len = 0; if (d == null) return false; int n = BitConverter.ToInt32(d, 0); for (int i = 0, o = 4; i < n; i++, o += 11) if (d[o] == slot && d[o + 1] == kind && d[o + 2] == (fem ? 1 : 0)) { at = BitConverter.ToInt32(d, o + 3); len = BitConverter.ToInt32(d, o + 7); return true; } return false; }
        public static bool Has(string cls, int slot, int kind) { kind = Own(kind); int a, l; return Find(Pack(Common(kind) ? "com" : cls), slot, kind, true, out a, out l); }

        static Piece Read(string cls, int slot, int kind, bool fem, int body)
        {
            int at, len; var d = Pack(Common(kind) ? "com" : cls); if (!Find(d, slot, kind, fem, out at, out len)) return null; byte[] b; using (var o = new MemoryStream()) { using (var z = new DeflateStream(new MemoryStream(d, at, len), CompressionMode.Decompress)) z.CopyTo(o); b = o.ToArray(); }
            int p = 0; var r = new Piece(); int np = b[p++]; r.pal = new Color32[np]; r.mat = new byte[np]; for (int i = 0; i < np; i++, p += 5) { r.pal[i] = new Color32(b[p], b[p + 1], b[p + 2], b[p + 4]); r.mat[i] = b[p + 3]; }
            int nv = BitConverter.ToUInt16(b, p), ni = BitConverter.ToInt32(b, p + 2); p += 6; r.P = new Vector3[nv]; r.N = new Vector3[nv]; for (int k = 0; k < 3; k++) for (int i = 0; i < nv; i++, p += 2) r.P[i][k] = BitConverter.ToInt16(b, p) / 16000f; for (int k = 0; k < 3; k++) for (int i = 0; i < nv; i++) r.N[i][k] = (sbyte)b[p++] / 127f;
            r.col = new byte[nv]; Buffer.BlockCopy(b, p, r.col, 0, nv); p += nv; r.bind = new int[nv]; for (int i = 0; i < nv; i++) r.bind[i] = b[p + i] | b[p + nv + i] << 8 | b[p + 2 * nv + i] << 16; p += 3 * nv; r.I = new ushort[ni]; Buffer.BlockCopy(b, p, r.I, 0, ni * 2); p += ni * 2;
            r.nets = new Net[b[p++]]; for (int g = 0; g < r.nets.Length; g++)
            {
                var n = r.nets[g] = new Net { bone = b[p], kind = b[p + 1], C = b[p + 2], R = b[p + 3] }; int v = BitConverter.ToUInt16(b, p + 4); p += 10; Func<float> F = () => { p += 4; return BitConverter.ToSingle(b, p - 4); }; n.home = new Vector3[n.C * n.R]; for (int i = 0; i < n.home.Length; i++) n.home[i] = new Vector3(F(), F(), F()); int m = BitConverter.ToInt32(b, p); p += 4;
                n.uv = new Vector2[v]; n.off = new Vector3[v]; n.nrm = new Vector3[v]; for (int i = 0; i < v; i++) n.uv[i] = new Vector2(F(), F()); for (int i = 0; i < v; i++, p += 6) n.off[i] = new Vector3(BitConverter.ToInt16(b, p), BitConverter.ToInt16(b, p + 2), BitConverter.ToInt16(b, p + 4)) / 16000f; for (int i = 0; i < v; i++, p += 3) n.nrm[i] = new Vector3((sbyte)b[p], (sbyte)b[p + 1], (sbyte)b[p + 2]).normalized; n.col = new byte[v]; Buffer.BlockCopy(b, p, n.col, 0, v); p += v; n.I = new ushort[m]; Buffer.BlockCopy(b, p, n.I, 0, m * 2); p += m * 2;
            }
            r.paint = new byte[body]; if (p + body <= b.Length) Buffer.BlockCopy(b, p, r.paint, 0, body); return r;
        }
        // the colour a piece can be dyed in, and its darker partner
        static Color32 HexOf(string s) { return Looks.Hex(s); }
        static void Dye(Piece q, string cls, int kind, int dye)
        {
            if (file == null) file = JsonUtility.FromJson<SuitFile>(Resources.Load<TextAsset>("SpireSuits/suits").text); string from = null, to = null; if (kind > 44 && kind < 48) from = to = CaveDye[kind - 45]; else if (Common(kind)) { int k = Array.IndexOf(file.kinds, kind); from = Array.Find(file.coms, s => s.id == "shield").t[k]; to = Array.Find(file.coms, s => s.id == cls).t[k]; } else { var S = Array.Find(file.sets, s => s.id == cls); if (kind < S.t.Length) from = to = S.t[kind]; }
            if (dye > 0 && dye < 11) to = MD.F.dyes[dye - 1]; if (from == null || from == to) return; Color a = HexOf(from), b = HexOf(to); for (int i = 0; i < q.pal.Length; i++) { Color c = q.pal[i]; float g = c.a; Func<float, bool> near = k => Mathf.Abs(c.r - a.r * k) + Mathf.Abs(c.g - a.g * k) + Mathf.Abs(c.b - a.b * k) < .016f; if (near(1)) c = b; else if (near(.62f)) c = b * .62f; else continue; c.a = g; q.pal[i] = c; }
        }

        /// the codes (Gear.Code) of what this class starts in
        public static int[] Class(string cls) { return Set(cls, 0); }
        public static int[] Set(string cls, int set, int dye = 0) { var o = new int[6]; for (int s = 0; s < 6; s++) if (Gear.Has(cls, set, s)) o[s] = Gear.Code(s, set, dye); return o; }
        /// what the player's own figure wears now; Try is what he only holds up before the mirror
        public static int[] Try; public static bool Bare;
        public static int[] Mine(string cls) { if (Bare || Hud.Now == Panel.Pick && Hud.Tab == 1) return new int[6]; if (Try != null && Menus.On) return Try; if (!Menus.On || Bag.Class != cls) return Class(cls); var w = Bag.Me.w; var o = new int[6]; for (int i = 0; i < 6; i++) o[i] = (Bag.Me.hd >> i & 1) == 1 ? 0 : w[i]; if (w[0] != 0 && Masks.Has(cls, w[0], Game.I == null || Game.I.female)) { bool hood = o[0] != 0, mask = Bag.Me.mk == 0; if (hood != mask) o[0] = w[0] | (hood ? Masks.NoMask : Masks.Only); } return Dyes.With(cls, o); }
        public static string Sign(int[] w) { return w == null ? "" : string.Join(".", w); }

        /// one skin out of a body and what is worn on it. A place with nothing on it stays bare
        public static Geo.Skin Make(Geo.Skin body, string cls, bool fem, int[] worn)
        {
            string key = cls + fem + Sign(worn); Geo.Skin o; if (made.TryGetValue(key, out o)) return o; int nb = body.P.Length; var C = new List<Color32>(body.C); var U = new List<Vector4>(body.U); var P = new List<Vector3>(body.P); var N = new List<Vector3>(body.N); var W = new List<BoneWeight>(body.W); var I = new List<int>(body.I.Length + 60000); bool boots = false, any = false;
            var cuts = new List<Drape.Cut>(); var grid = new List<byte>(); var mat = new List<byte>(); var uv = new List<Vector2>(); var off = new List<Vector3>(); var nrm = new List<Vector3>(); var cc = new List<Color32>(); var ci = new List<int>(); var flat = new List<Vector3>();
            // legs first, then what goes over them
            foreach (int s in new[] { 3, 4, 1, 2, 5, 0 })
            {
                int code = s < worn.Length ? worn[s] : 0; if (code == 0) continue; int kind = Own(Gear.Kind(code)); Piece q = null; try { q = Read(cls, s, kind, fem, nb); } catch (Exception e) { Debug.LogException(e); } if (q == null) continue; any = true; Dye(q, cls, kind, Gear.Dye(code)); if (s == 4) boots = true;
                for (int i = 0; i < nb; i++) if (q.paint[i] != 0) { int k = q.paint[i] - 1; C[i] = q.pal[k]; U[i] = new Vector4(q.mat[k], 0, 0, 0); }
                int from = P.Count; for (int i = 0; i < q.P.Length; i++)
                {
                    int k = q.col[i], b = q.bind[i]; P.Add(q.P[i]); N.Add(q.N[i].normalized); C.Add(q.pal[k]); U.Add(new Vector4(q.mat[k], 0, 0, 0)); BoneWeight w; if (b >= 0xffff00) w = new BoneWeight { boneIndex0 = b & 255, weight0 = 1 }; else { w = body.W[Mathf.Min(b, nb - 1)]; if (q.mat[k] == 3) { if (w.boneIndex0 > 12) w.boneIndex0 = body.up[w.boneIndex0]; if (w.boneIndex1 > 12) w.boneIndex1 = body.up[w.boneIndex1]; if (w.boneIndex2 > 12) w.boneIndex2 = body.up[w.boneIndex2]; if (w.boneIndex3 > 12) w.boneIndex3 = body.up[w.boneIndex3]; } } W.Add(w);
                }
                foreach (var i in q.I) I.Add(from + i);
                foreach (var n in q.nets) { int g = cuts.Count, v0 = uv.Count; if (g > 250) break; cuts.Add(new Drape.Cut { bone = n.bone, kind = n.kind, C = n.C, R = n.R, home = n.home }); for (int i = 0; i < n.uv.Length; i++) { grid.Add((byte)g); mat.Add(q.mat[n.col[i]]); uv.Add(n.uv[i]); off.Add(n.off[i]); nrm.Add(n.nrm[i]); cc.Add(q.pal[n.col[i]]); flat.Add(new Vector3(n.uv[i].x * .07f + n.off[i].x + g * 9, -n.uv[i].y * .07f + n.off[i].y, n.off[i].z)); } foreach (var i in n.I) ci.Add(v0 + i); }
            }
            if (!any) { made[key] = body; return body; }
            for (int t = 0; t < body.I.Length; t += 3) { int a = body.I[t], b = body.I[t + 1], c = body.I[t + 2]; if (boots && (body.P[a].y < .075f || body.P[b].y < .075f || body.P[c].y < .075f)) continue; I.Add(a); I.Add(b); I.Add(c); }
            o = new Geo.Skin { J = body.J, up = body.up, kind = body.kind, P = P.ToArray(), N = N.ToArray(), C = C.ToArray(), U = U.ToArray(), W = W.ToArray(), I = I.ToArray(), T = new Vector4[P.Count] }; Array.Copy(body.T, o.T, nb); { int m = P.Count - nb; var p = new Vector3[m]; var n = new Vector3[m]; Array.Copy(o.P, nb, p, 0, m); Array.Copy(o.N, nb, n, 0, m); if (m > 0) Array.Copy(Geo.Round(p, n), 0, o.T, nb, m); }
            if (cuts.Count > 0) { var r = new Drape.Raw { cuts = cuts.ToArray(), grid = grid.ToArray(), mat = mat.ToArray(), uv = uv.ToArray(), off = off.ToArray(), nrm = nrm.ToArray(), C = cc.ToArray(), I = ci.ToArray() }; var T = Geo.Round(flat.ToArray(), r.nrm); r.tan = new Vector3[T.Length]; for (int i = 0; i < T.Length; i++) r.tan[i] = T[i]; o.cloth = r; }
            made[key] = o; madeOrder.Add(key); if (madeOrder.Count > 10) { made.Remove(madeOrder[0]); madeOrder.RemoveAt(0); } return o;
        }
    }
}
