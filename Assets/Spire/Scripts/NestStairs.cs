// The stairs of the houses turn before the wall now and come out into the room (Owen, 30 December). What stood where the new steps are goes into the store of the account, once, and the player is told.
// Everything else stays exactly where it was: the landings have no floor number (RoomD.Rooms in Inside.cs), so the numbers in the saves mean the same floors as before.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Nest
    {
        /// called when the furniture of a house has been set up. h.st: the stairs it was furnished for, D.turn: those it has
        static void NewSteps(HouseS h)
        {
            if (D == null || !D.High || h.st >= D.turn) return; h.st = D.turn; var go = new HashSet<Put>(); foreach (var p in All) if (OnSteps(p)) go.Add(p);
            foreach (var p in All) if (p.on != null && go.Contains(p.on)) go.Add(p); /* what lay on a table goes with it */
            int n = go.Count, left = 0; if (n > 0) { var L = new List<string>(); int i = 0; foreach (var s in h.L) { /* All was filled in this order; a piece that this version does not know stays in the list */ if (Home.Read(s) == null) { L.Add(s); continue; } if (!go.Contains(All[i++])) L.Add(s); } h.L = L.ToArray(); foreach (var p in go) { Home.Store(p.k, 1); if (p.g) UnityEngine.Object.Destroy(p.g); All.Remove(p); } }
            // the kept plans: a piece that would stand on the steps is left out. It belongs to the player as before
            if (h.plans != null) for (int i = 0; i < h.plans.Length; i++) { if (string.IsNullOrEmpty(h.plans[i])) continue; var L = new List<string>(); foreach (var s in h.plans[i].Split('|')) { var p = Home.Read(s); if (p != null) p.area = Mathf.Min(p.area, Count - 1); if (p != null && OnSteps(p)) left++; else L.Add(s); } h.plans[i] = string.Join("|", L.ToArray()); }
            Bag.Save(); if (n + left == 0) return; var l = Home.LotOf(h.d); string where = "The stairs of " + (l != null ? l.n : "your house") + " turn now. "; Menus.Say(n > 0 ? where + n + (n == 1 ? " thing that stood in the way waits in your store" : " things that stood in the way wait in your store") : where + left + (left == 1 ? " thing was" : " things were") + " left out of your kept plans");
        }
        /// does a piece stand where the new steps, or the free floor before them, are?
        static bool OnSteps(Put p)
        {
            var o = Home.P[p.k]; var T = D.Rooms[p.area].t; if (T == null || o.k == "r") return false; bool wall = o.k == "w" || o.k == "c", hangs = o.k == "h", low = o.k == "f" || o.k == "t" && p.y < .05f; if (!wall && !hangs && !low) return false;
            for (int i = 0; i + 6 < T.Length; i += 7) { if (wall && p.y >= T[i + 5] || hangs && p.y >= T[i + 6]) continue; if (Cross(p.x, p.z, p.a, o.w, o.d, T[i], T[i + 1], T[i + 2], T[i + 3], T[i + 4])) return true; } return false;
        }
    }
}
