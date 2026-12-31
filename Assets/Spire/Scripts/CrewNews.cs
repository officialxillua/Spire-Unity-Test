// What the helpers of the team are doing right now, for the townspeople who stand for them (CrewFolk). The lead worker keeps one small public file up to date; here it is fetched and made safe.
// Whatever stands in it is only ever shown as short plain text. Nothing about the player goes out: the address is fixed and the request carries nothing.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace SpireTest
{
    public class CrewSay { public string id, name, job, now; public bool working; public long finished; /* the building one works at, -1 none, -2 the file says nothing about it */ public int works = -2; }

    public static class CrewNews
    {
        public const string Address = "https://axtbylhdlmqqomasiidq.supabase.co/storage/v1/object/public/photos/agents.json";
        public const int Most = 12, NameLong = 24, NowLong = 120, Big = 64 * 1024; public const float Every = 180; public const long Old = 12L * 3600 * 1000;
        [Serializable] class AgentD { public string id = "", name = "", job = "", state = "", now = ""; public long finished = 0; public int works = -2; } [Serializable] class FileD { public long at = 0; public AgentD[] agents = null; }

        // ---- reading ----
        /// null when it is no such file. Whether it is too old is asked later (Fresh), because an answer that is kept grows old too
        public static List<CrewSay> Read(string text, out long at)
        {
            at = 0; if (string.IsNullOrEmpty(text) || text.Length > Big) return null; FileD f; try { f = JsonUtility.FromJson<FileD>(text); } catch (Exception) { return null; } if (f == null || f.agents == null || f.at <= 0) return null;
            var o = new List<CrewSay>(); foreach (var a in f.agents)
            {
                if (a == null) continue; string id = Id(a.id); if (id == "" || o.Exists(q => q.id == id)) continue; string n = Plain(a.name, NameLong); if (n == "") n = Plain(id, NameLong);
                o.Add(new CrewSay { id = id, name = n, job = Plain(a.job, 40), now = Plain(a.now, NowLong), working = a.state == "working", finished = a.finished, works = a.works < -2 || a.works > 999 ? -2 : a.works }); if (o.Count == Most) break;
            }
            at = f.at; return o;
        }
        /// 12 hours at most. A time that lies as far ahead is as wrong as one that is long gone
        public static bool Fresh(long at, long now) { return at > 0 && now > 0 && at <= now + Old && at >= now - Old; }
        // an id is only compared, never shown: small letters, digits and dashes
        static string Id(string s) { if (s == null) return ""; var b = new StringBuilder(); for (int i = 0; i < s.Length && b.Length < 32; i++) { char c = s[i]; if (c >= 'A' && c <= 'Z') c = (char)(c + 32); if (c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '_') b.Append(c == '_' ? '-' : c); } return b.ToString(); }
        /// one line of plain text: no tags, no line breaks, nothing invisible, not longer than it may be
        public static string Plain(string s, int most)
        {
            if (string.IsNullOrEmpty(s)) return ""; if (s.Length > 1000) s = s.Substring(0, 1000);
            // a tag may hide in another one: again until none is left
            var b = new StringBuilder(s); for (bool again = true; again;) { again = false; int open = -1; for (int i = 0; i < b.Length; i++) { if (b[i] == '<') open = i; else if (b[i] == '>' && open >= 0) { b.Remove(open, i - open + 1); again = true; break; } } }
            var o = new StringBuilder(); bool gap = false; for (int i = 0; i < b.Length; i++)
            {
                char c = b[i]; if (c == '<' || c == '>') continue; if (char.IsWhiteSpace(c) || char.IsControl(c)) { gap = o.Length > 0; continue; } var k = char.GetUnicodeCategory(c);
                if (k == System.Globalization.UnicodeCategory.Format || k == System.Globalization.UnicodeCategory.Surrogate || k == System.Globalization.UnicodeCategory.PrivateUse || k == System.Globalization.UnicodeCategory.OtherNotAssigned || k == System.Globalization.UnicodeCategory.NonSpacingMark || k == System.Globalization.UnicodeCategory.EnclosingMark) continue;
                if (gap) { o.Append(' '); gap = false; } o.Append(c); if (o.Length >= most) break;
            }
            return (o.Length > most ? o.ToString(0, most) : o.ToString()).Trim();
        }

        // ---- who has finished something ----
        public const long Short = 30L * 60 * 1000; static readonly Dictionary<string, long> seen = new Dictionary<string, long>();
        /// true once for each new moment, when it is not older than half an hour. Remembered as long as the game runs
        public static bool Finished(string id, long ms, long now)
        {
            if (ms <= 0 || now <= 0 || ms > now + Short) return false; long was; if (seen.TryGetValue(id, out was) && ms <= was) return false; if (seen.Count > 200) seen.Clear(); seen[id] = ms; return ms >= now - Short;
        }

        // ---- fetching ----
        static UnityWebRequest ask; static float next; static List<CrewSay> kept; static long keptAt;
        public static int Turn { get; private set; } // goes up with every new answer
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { Drop(); next = 0; kept = null; keptAt = 0; Turn = 0; seen.Clear(); }
        /// the last good answer, or null when there is none or it has grown too old: then everybody rests
        public static List<CrewSay> Now { get { return kept != null && Fresh(keptAt, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) ? kept : null; } }
        /// every picture while the hero is in the city, and only then
        public static void Tick()
        {
            if (ask == null) { if (Time.unscaledTime < next) return; next = Time.unscaledTime + Every; try { ask = UnityWebRequest.Get(Address); ask.timeout = 10; ask.redirectLimit = 0; ask.SendWebRequest(); } catch (Exception) { Drop(); } return; }
            if (ask.downloadedBytes > Big) { ask.Abort(); Drop(); return; } if (!ask.isDone) return;
            try { if (ask.result == UnityWebRequest.Result.Success && ask.responseCode == 200) { long at; var l = Read(ask.downloadHandler.text, out at); if (l != null) { kept = l; keptAt = at; Turn++; } } } catch (Exception) { } Drop();
        }
        public static void Drop() { if (ask != null) ask.Dispose(); ask = null; }
    }
}
