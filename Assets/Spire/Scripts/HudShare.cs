// An arrangement of the screen as a short text, to give to a friend. What comes in is somebody else's writing: every number in it is read, brought within its limits and written anew, so nothing of the text itself goes any further.
// Health and the sign of the key E always stay to be seen in what comes in. Plain sums, nothing of Unity. By Iris.
using System;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    public static class HudShare
    {
        public const string Head = "SPIREHUD1"; public const int Most = 6000; static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string Sum(string s) { uint h = 2166136261; foreach (char c in s) h = unchecked((h ^ c) * 16777619); return h.ToString("x8"); }
        /// places: "0|face:0,0,215,77,1,1;..." (MenusLay.cs), wishes: see HudWish.cs
        public static string Make(string places, string wishes) { string b = places + "#" + wishes; return Head + " " + b + " " + Sum(b); }
        static int Number(string id) { return Array.IndexOf(HudPlan.Ids, id); }
        static float In(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
        /// false: this is no arrangement, and why says so. dear: the parts that are never hidden by it, dearCats: their categories, one bit for each
        public static bool Read(string text, int looks, int cats, int[] dear, int dearCats, out string places, out string wishes, out string why)
        {
            places = wishes = ""; why = "This is no arrangement of the screen"; if (text == null) return false; if (text.Length > Most * 2) { why = "This text is too long for an arrangement"; return false; } text = text.Trim(); if (!text.StartsWith(Head + " ", StringComparison.Ordinal)) return false; if (text.Length > Most) { why = "This text is too long for an arrangement"; return false; }
            var q = text.Split(' '); if (q.Length != 3 || Sum(q[1]) != q[2]) { why = "Something of this text is missing. Copy all of it"; return false; } var half = q[1].Split('#'); if (half.Length != 2) return false;
            // the places
            var h = half[0].Split('|'); int look; if (h.Length != 2 || !int.TryParse(h[0], NumberStyles.None, Inv, out look)) return false; var b = new StringBuilder(); b.Append((int)In(look, 0, looks - 1)).Append('|'); var had = new bool[HudPlan.N]; foreach (var r in h[1].Split(';'))
            {
                int c = r.IndexOf(':'); if (c < 1) continue; int k = Number(r.Substring(0, c)); if (k < 0 || k >= HudPlan.N || had[k]) continue; var t = r.Substring(c + 1).Split(','); if (t.Length != 6) continue; var v = new float[6]; bool ok = true; for (int i = 0; i < 6; i++) ok &= float.TryParse(t[i], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, Inv, out v[i]) && !float.IsNaN(v[i]) && !float.IsInfinity(v[i]); if (!ok) continue; had[k] = true;
                b.Append(string.Format(Inv, "{0}:{1:0.#},{2:0.#},{3:0.#},{4:0.#},{5:0.##},{6:0.##};", HudPlan.Ids[k], In(v[0], 0, 1), In(v[1], 0, 1), In(v[2], -4000, 4000), In(v[3], -4000, 4000), In(v[4], .5f, 2), In(v[5], Array.IndexOf(dear, k) >= 0 ? .15f : 0, 1)));
            }
            // the wishes
            var w = new HudWish[HudPlan.All]; int off; HudWish.Read(half[1], w, Number, cats, out off); foreach (int k in dear) if (w[k] != null) { if (w[k].When == HudWish.Never) w[k].When = 0; w[k].Clear = Math.Max(.15f, w[k].Clear); }
            places = b.ToString(); wishes = HudWish.Write(w, i => HudPlan.Ids[i], off & ~dearCats); why = ""; return true;
        }
    }
}
