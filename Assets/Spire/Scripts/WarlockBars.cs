// The health of the Warlock's pets, to be seen: a bar over each of them, and one on the screen above the hero's own. The part can be moved like the others (U). By Jerry Jr.
// Each pet has its own health, and keeps it while another one is out (WarlockPets.cs). Here it is only shown.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        /// one pet to be shown. state 0: well, 1: worn out and resting, 2: in pieces for a moment (Cairn). wait: seconds until it is back
        public struct PetBar { public string name; public float hp, max, wait, part; public int state; public bool main; public Vector3 top; }
        // how high the bar hangs over each: Whelp, Nettle, Grudge, Cairn, Hush. Whoever gives a pet another body changes his here
        public static readonly float[] BarOver = { 1.25f, 1.35f, 2.85f, 2.6f, 2.35f }; const float UncleOver = 3.4f;
        static readonly List<PetBar> bars = new List<PetBar>();
        /// everybody who is out, the one at his side first. The list is used again at the next call
        public static List<PetBar> Bars()
        {
            bars.Clear(); var p = Fight.P; if (p == null || p.c.id != Cls) return bars; var m = Main;
            if (m != null) bars.Add(BarOf(m, true)); else if (wish >= 0 && wish < Pets.Length && PetOk(wish) && PetRests(wish) > 0) { float r = PetRests(wish); bars.Add(new PetBar { name = Pets[wish].name, max = Pets[wish].hp, state = 1, wait = r, part = Mathf.Clamp01(1 - r / Rest), main = true }); }
            foreach (var w in fiends) if (w != m) bars.Add(BarOf(w, false)); return bars;
        }
        static PetBar BarOf(Fiend w, bool main)
        {
            bool down = w.rise > 0; float hp = Mathf.Clamp(w.hp, 0, w.max), left = Mathf.Max(0, w.rise - Fight.T);
            return new PetBar { name = w.uncle ? "Gullet" : Pets[w.kind].name, hp = down ? 0 : hp, max = w.max, state = down ? 2 : 0, wait = left, part = down ? Mathf.Clamp01(1 - left / Lies) : hp / Mathf.Max(1, w.max), main = main, top = w.p + Vector3.up * (w.y + (w.uncle ? UncleOver : BarOver[w.kind])) };
        }
    }

    public static partial class Menus
    {
        const float PetW = 388, PetH = 38; static float petLag = 1; static string petWas = "";
        static Rect PetPlace() { return new Rect(BarX, H - 208, PetW, PetH); }
        public static Color PetColor(float v) { return v > .5f ? Mx.Mint : v > .25f ? Mx.Gold : Color.Lerp(new Color(1, .36f, .40f), new Color(1, .66f, .58f), Mx.Pulse(8)); }
        // name and numbers over the bar; those who are here for a moment only stand above it, smaller
        static void PetHud()
        {
            var L = WarlockWays.Bars(); if (L.Count == 0 && Arranging && P.c.id == WarlockWays.Cls) L.Add(new WarlockWays.PetBar { name = "Your pet", hp = 90, max = 120, part = .75f, main = true }); if (L.Count == 0 || Angler.On && !Arranging || !Put("pet")) return; var r = PetPlace(); float up = r.y - 22;
            foreach (var b in L)
            {
                if (!b.main) { Mx.Ring(r.x + 14, up - 4, 110, 22, b.name, 15, Mx.Cream, TextAnchor.MiddleLeft); Mx.Bar(r.x + 126, up + 3, 150, 8, b.part, PetColor(b.part)); up -= 22; continue; }
                if (petWas != b.name) { petWas = b.name; petLag = b.part; } petLag = b.state > 0 || petLag < b.part ? b.part : Mathf.MoveTowards(petLag, b.part, Time.unscaledDeltaTime * .35f);
                string say = b.state == 0 ? HudWords.Of(Mathf.CeilToInt(b.hp), Mathf.RoundToInt(b.max)) /* HUD-LAY */ : (b.state == 1 ? "rests, " : "in pieces, ") + Mathf.CeilToInt(b.wait) + " s"; Mx.Sign("paw", r.x + 2, r.y, 18, Mx.Cream); Mx.Ring(r.x + 26, r.y - 3, 200, 24, b.name, 18, Mx.Cream, TextAnchor.MiddleLeft); Mx.Ring(r.x + r.width - 172, r.y - 3, 166, 24, say, 17, b.state > 0 ? Mx.Soft : Color.white, TextAnchor.MiddleRight);
                Glass(r.x, r.y + 23, r.width, 13, b.part, petLag, b.state > 0 ? new Color(.50f, .58f, .70f) : b.part > .25f ? Tint(HudPlan.Pet, PetColor(b.part)) : PetColor(b.part)); // HUD-LAY
            }
            Off();
        }
    }

    public static partial class Hud
    {
        // over each pet: in a fight always, in peace only while it is not well
        static void PetsAt(bool peace)
        {
            if (Cam.C == null) return; foreach (var b in WarlockWays.Bars())
            {
                if (b.state == 1 || peace && b.part > .995f) continue; var s = Cam.C.WorldToScreenPoint(b.top); if (s.z < .5f || s.z > 45 || !OnView(s, 200)) continue; /* HUD-LAY */ float z_ = Menus.WSize(HudPlan.WPets), w = (b.main ? 84 : 60) * z_, x = s.x / scale - w / 2, y = H - s.y / scale; Mx.A = Menus.WClear(HudPlan.WPets); Mx.Bar(x, y, w, (b.main ? 8 : 6) * z_, b.part, b.state > 0 ? Mx.Faint : Menus.PetColor(b.part)); Mx.A = 1; // HUD-LAY
            }
        }
    }
}
