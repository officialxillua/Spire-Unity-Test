// How the parts of the screen look and when they show: only in a fight, only when something changes in them; the size of their words, their background, their colour, width and height, bars that stand upright, ability boxes in several rows.
// The bars of health, energy and stamina are drawn here for that reason. The window where one sets it all is MenusArrange.cs. By Iris.
using System;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        // ---- when ----
        // the bars at the foot come in a fight only, unless somebody wants them always
        static bool Bars(int k) { return k >= HudPlan.Health && k <= HudPlan.Food && k != HudPlan.Pet || k >= HudPlan.Box0 && k < HudPlan.N; }
        static bool Ever(int k) { return wish[k] != null && wish[k].When == HudWish.Ever; }
        static readonly float[] news = new float[HudPlan.All]; static readonly int[] newsWas = new int[HudPlan.All]; const float Stays = 4; static bool everAny; static int restPet;
        static bool Changes(int k) { switch (k) { case HudPlan.Health: case HudPlan.Energy: case HudPlan.Breath: case HudPlan.Face: case HudPlan.Quest: case HudPlan.Pet: case HudPlan.Food: case HudPlan.Server: return true; } return false; }
        // one number that is another one as soon as there is something new to see
        static int Sum_(int k)
        {
            switch (k)
            {
                case HudPlan.Health: return P.hp < 30 ? Time.frameCount : Mathf.CeilToInt(P.hp); /* badly hurt: always there */ case HudPlan.Energy: return (int)P.energy; case HudPlan.Breath: return (int)P.stamina; case HudPlan.Face: return P.level * 7919 + (int)P.xp * 31 + Bag.Me.m + P.Points * 104729;
                case HudPlan.Food: { var q = Bag.Quick; return q == null ? 0 : q.GetHashCode() + Bag.Count(q); } case HudPlan.Server: return NetPlay.I && NetPlay.I.Room != null ? NetPlay.I.Room.Peers.Count + 1000 * (int)NetPlay.I.Room.State : -1; case HudPlan.Pet: return restPet;
                case HudPlan.Quest: { var q = questNow; if (q == null) return 0; int s = q.id.GetHashCode() + q.on; for (int i = 0; i < q.have.Length; i++) s = s * 31 + q.have[i]; return s; }
            } return 0;
        }
        // once in every picture (Reckon)
        static void Watch() { everAny = false; for (int k = 0; k < HudPlan.All; k++) { var w = wish[k]; if (w == null) continue; if (w.When == HudWish.Ever) everAny = true; else if (w.When == HudWish.OnChange && k < HudPlan.N) { int s = Sum_(k); if (s != newsWas[k]) { newsWas[k] = s; news[k] = Time.unscaledTime; } } } }
        // how clear it is just now because of that: 1 there, 0 gone
        static float Fresh(int k) { var w = wish[k]; if (w == null || w.When == 0 || Floating && Bars(k)) return 1; /* the bars stay while the skill window is open: one drops abilities on them */ if (w.When == HudWish.InFight) return P.peace ? 0 : 1; if (w.When == HudWish.OnChange && Changes(k)) return Mathf.Clamp01((news[k] + Stays - Time.unscaledTime) * 2); return 1; }
        /// not to be seen just now: switched off, or it is not its time
        static bool Gone(PartH p) { if (Floating && (p.k == HudPlan.One || p.k == HudPlan.Two || p.k >= HudPlan.Box0 && p.k < HudPlan.N)) return false; return Hidden(p) || Fresh(p.k) <= .02f || !Floating && P.peace && Bars(p.k) && !Ever(p.k); }

        // ---- words, background, colour ----
        static float WordsOf(int k) { return wish[k] == null ? 1 : wish[k].Words; } static float BackOf(int k) { return wish[k] == null ? 1 : wish[k].Back; } static float WideOf(int k) { return wish[k] == null ? 1 : wish[k].Wide; } static float TallOf(int k) { return wish[k] == null ? 1 : wish[k].Tall; } static bool UpOf(int k) { return wish[k] != null && wish[k].Up; }
        /// the colour somebody has chosen for a part, or the usual one. How clear it is stays as it was
        public static Color Tint(int k, Color usual) { var w = wish[k]; if (w == null || w.Tint < 0) return usual; int c = w.Tint; return new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, usual.a); }
        static float textWas = 1; static bool dressed;
        // from Put, with the brushes already in place
        static void Dress(int k) { var w = wish[k]; if (w == null) return; dressed = true; textWas = Mx.TextSize; Mx.TextSize *= w.Words; Mx.Part_ = w.Words; Mx.Back = Mathf.Min(1, w.Back); if (w.Back > 1.02f && HudPlan.On[k]) Mx.Box(HudPlan.DX[k] - 4, HudPlan.DY[k] - 2, HudPlan.DW[k] + 8, HudPlan.DH[k] + 4, new Color(.04f, .09f, .16f, (w.Back - 1) * .85f), 10); }
        static void Undress() { if (!dressed) return; dressed = false; Mx.TextSize = textWas; Mx.Part_ = Mx.Back = 1; }
        // the width of a line in a part, asked before the part is put on
        static float WideIn(int k, string s, int size) { float t = Mx.TextSize; Mx.TextSize = t * WordsOf(k); float w = Mx.Wide(s, size, Mx.Bold); Mx.TextSize = t; return w; }

        // ---- the three bars ----
        static float HalfBar { get { return 387.5f; } }
        // where a bar is drawn. Health grows to the left, energy to the right, both upwards; upright they turn round the middle of their place
        static Rect BarRect(int k)
        {
            float w, h, x, y; if (k == HudPlan.Breath) { w = 380 * WideOf(k); h = 6 * TallOf(k); x = Cx - w / 2; y = H - 124; } else { w = HalfBar * WideOf(k); h = 22 * TallOf(k); y = H - 134 - h; x = k == HudPlan.Health ? Cx - 12 - w : Cx + 12; }
            if (UpOf(k)) { var m = PartOf(HudPlan.Ids[k]).at().center; return new Rect(m.x - w / 2, m.y - h / 2, w, h); } return new Rect(x, y, w, h);
        }
        static void BarIs(int k) { var r = BarRect(k); float e = k == HudPlan.Breath ? 2 : 3; if (UpOf(k)) { var c = r.center; float t = k == HudPlan.Breath ? 0 : 30; Is(k, c.x - Mathf.Max(r.height / 2 + e, t), c.y - r.width / 2 - e, Mathf.Max(r.height + 2 * e, t * 2), r.width + 2 * e); } else Is(k, r.x - e, r.y - (k == HudPlan.Breath ? 3 : 4), r.width + 2 * e, r.height + (k == HudPlan.Breath ? 6 : 8)); }
        static void Bar3(int k, float v, float lag, Color a, string n)
        {
            if (!Put(HudPlan.Ids[k])) return; var r = BarRect(k); bool up = UpOf(k), right = k == HudPlan.Energy && !up; if (k != HudPlan.Health || P.hp >= 30) a = Tint(k, a); /* badly hurt: the red that beats, whatever colour was chosen */ if (up) Mx.Spin(r.center.x, r.center.y, -90); if (k == HudPlan.Breath) Mx.Bar(r.x, r.y, r.width, r.height, v, a); else Glass(r.x, r.y, r.width, r.height, v, lag, a, right); if (up) Mx.Even();
            if (n != null) { if (up) Mx.Ring(r.center.x - 60, r.center.y + r.width / 2 - 34, 120, 28, n, 19, Color.white, TextAnchor.MiddleCenter); else Mx.Ring(right ? r.xMax - 214 : r.x + 14, r.center.y - 14, 200, 28, n, 19, Color.white, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft); } Off();
        }
        static void ThreeBars(float hp, float lag, bool mana, bool drunk)
        {
            Bar3(HudPlan.Health, hp, lag, P.hp < 30 ? Color.Lerp(new Color(1, .30f, .34f), new Color(1, .62f, .55f), Mx.Pulse(8)) : new Color(.95f, .36f, .44f), HudWords.Num(Mathf.CeilToInt(P.hp * Bag.Bonus("health")))); Bar3(HudPlan.Energy, P.energy / 100, 0, mana ? new Color(.36f, .62f, 1) : drunk ? new Color(1, .66f, .24f) : new Color(.62f, .58f, 1), HudWords.Num((int)(P.energy * P.Pool))); Bar3(HudPlan.Breath, P.stamina / 100, 0, P.winded ? Mx.Rose : Mx.Mint, null);
            if (AsUsual(HudPlan.Health) && AsUsual(HudPlan.Energy)) { float y = H - 156 - HudPlan.Lift[HudPlan.Health]; Mx.Img("disc", Cx - 15, y - 4, 30, 30); Mx.Img("star", Cx - 9, y + 2, 18, 18, Mx.Gold); }
        }
        static bool AsUsual(int k) { return HudPlan.On[k] && !HudPlan.Kept[k] && (wish[k] == null || !wish[k].Up && wish[k].Size == 1 && wish[k].Tall == 1); }

        // ---- the ten boxes, five and five, in as many columns as one likes ----
        static int Columns(int k) { return wish[k] == null || wish[k].Row < 1 || wish[k].Row > 5 ? 5 : wish[k].Row; } static int Rows_(int k) { return (4 + Columns(k)) / Columns(k); }
        // where a box is drawn. The lowest row stays where the row always was, and the end next to the middle too
        static Rect SlotRect(int i) { int k = i < 5 ? HudPlan.One : HudPlan.Two, c = Columns(k), r = Rows_(k), j = i % 5; float x0 = i < 5 ? BarX + (5 - c) * 81 : BarX + 405; return new Rect(x0 + j % c * 81, H - 104 - (r - 1 - j / c) * 81, 70, 70); }
        static void SlotsIs(int k) { int c = Columns(k), r = Rows_(k); var a = SlotRect(k == HudPlan.One ? 0 : 5); Is(k, a.x - 7, a.y, c * 81 - 4, 76 + (r - 1) * 81); }
        /// a rectangle that is drawn in a part, as it lies on the screen now
        static Rect Lies(PartH p, Rect r) { float s, a; var c = Mid(p, out s, out a); var m = p.at().center; return new Rect(c.x + (r.x - m.x) * s, c.y + (r.y - m.y) * s, r.width * s, r.height * s); }
        // several rows, or thicker bars: what stands over them goes up
        static void Lifts()
        {
            float up = 0; foreach (int k in new_) if (HudPlan.On[k] && !lay.ContainsKey(HudPlan.Ids[k])) up = Mathf.Max(up, (Rows_(k) - 1) * 81); float thick = 0; for (int i = 0; i < 2; i++) { int k = i == 0 ? HudPlan.Health : HudPlan.Energy; if (HudPlan.On[k] && !lay.ContainsKey(HudPlan.Ids[k]) && !UpOf(k)) thick = Mathf.Max(thick, HudPlan.DH[k] - 30); }
            HudPlan.Lift[HudPlan.Health] = HudPlan.Lift[HudPlan.Energy] = HudPlan.Lift[HudPlan.Breath] = up; HudPlan.Rise = HudPlan.Lift[HudPlan.Pet] = up + thick; for (int i = HudPlan.Box0; i < HudPlan.N; i++) HudPlan.Lift[i] = up + thick;
        }
        static readonly int[] new_ = { HudPlan.One, HudPlan.Two };
    }
}
