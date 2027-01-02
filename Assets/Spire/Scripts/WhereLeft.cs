// Who comes back stands where he left (Owen, 1 January). Once a second it is noted where the hero stands out in the open, and the next time he enters the world he begins there.
// From a house, a cave, the Spire or a duel he comes back to the last place outside: before the door. Kept for each hero on this computer, in "spire.unity.<class>.spot": x|z|yaw in hundredths.
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class WhereLeft
    {
        static string Key { get { return Who.P + "spire.unity." + (Wield.On ? Wield.Man : DB.Classes[Game.I.classI].id) + ".spot"; } }
        static string wrote = "";
        static bool Open { get { var P = Game.I != null ? Game.I.hero : null; return P != null && !In.Robot && !Heroes.Free && !Who.Between && Game.Now == Mode.City && !Loading.On && !P.down && !Inside.On && !Inside.Auto && !Inn.In && !Cave.On && !Afloat.On && Dev.Fly == 0; } }
        static void Note() { if (!Open || !Heroes.Has(DB.Classes[Game.I.classI].id)) return; var P = Game.I.hero; string s = Mathf.RoundToInt(P.pos.x * 100) + "|" + Mathf.RoundToInt(P.pos.z * 100) + "|" + Mathf.RoundToInt(Mathf.Repeat(P.a, Mathf.PI * 2) * 100), k = Key; if (k + s == wrote) return; wrote = k + s; PlayerPrefs.SetString(k, s); }
        /// where he left. false: never been here, or one cannot stand there any more
        public static bool Take(ref Vector3 at, ref float yaw)
        {
            if (In.Robot || Heroes.Free || !Isle.I) return false; var q = PlayerPrefs.GetString(Key, "").Split('|'); int x, z, a; if (q.Length != 3 || !Num(q[0], out x) || !Num(q[1], out z) || !Num(q[2], out a)) return false;
            var p = new Vector3(x / 100f, 0, z / 100f); if (Isle.Outside(p)) p.y = Isle.I.Floor(p.x, p.z); var to = p; Game.I.Keep(ref to); float dx = to.x - p.x, dz = to.z - p.z; if (!(dx * dx + dz * dz < 36)) return false; at = to; yaw = a / 100f; return true;
        }
        static bool Num(string s, out int v) { return int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) && v > -1000000 && v < 1000000; }

        [DefaultExecutionOrder(230)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { wrote = ""; if (Application.isBatchMode) return; var g = new GameObject("Where he left"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            float next; void LateUpdate() { if ((next -= Time.unscaledDeltaTime) > 0) return; next = 1; Note(); } void OnApplicationQuit() { Note(); }
        }
    }
}
