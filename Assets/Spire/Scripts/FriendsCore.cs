// Friends, the part without Unity (Felix, 30 December): who they are, how a friend is recognised, and the words two games say about it.
// A friend is NOT recognised by his name. Each account makes a pair of keys once (RSA, 1024 bits): the secret one stays in its own save, the open one
// is what friends keep of each other. Whoever claims to be a friend is asked a riddle only the holder of the secret key can answer (he signs a fresh
// random word together with his own number and the asker's number in the room, so the answer is of no use to a third player who passes it on).
// Words (private 'D' words, all under 600 letters):  fr|i|mark  I am here (mark: 16 letters reckoned from the open key)
//   fr|a|key  be my friend?   fr|y|key  yes   fr|n  no   fr|c|riddle  prove it   fr|p|riddle|answer   fr|x  I take the friendship back (only heeded from a proven friend)
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace SpireTest
{
    public class Friend { public string key = "", name = ""; public long since; public string Mark { get { return FriendBook.MarkOf(key); } } }

    /// the list, and one's own keys. Saved as text (Write, Read): with the account
    public class FriendBook
    {
        public const int Most = 40; public readonly List<Friend> List = new List<Friend>(); string secret = ""; public string Key { get; private set; } = ""; public string Mark { get { return MarkOf(Key); } } public bool Ready { get { return secret != "" && Key != ""; } }
        static string B(byte[] b) { return Convert.ToBase64String(b ?? new byte[0]).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
        static byte[] U(string s) { s = s.Replace('-', '+').Replace('_', '/'); while (s.Length % 4 != 0) s += "="; return Convert.FromBase64String(s); }
        static bool Clean(string s, int most) { if (string.IsNullOrEmpty(s) || s.Length > most) return false; foreach (char c in s) if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_' || c == '.')) return false; return true; }
        /// an open key as it is said: modulus.exponent. true if it could be one
        public static bool GoodKey(string k) { if (!Clean(k, 260) || k.Length < 150) return false; var q = k.Split('.'); if (q.Length != 2) return false; try { return U(q[0]).Length == 128 && U(q[1]).Length >= 1 && U(q[1]).Length <= 4; } catch (FormatException) { return false; } }
        public static string MarkOf(string key) { if (string.IsNullOrEmpty(key)) return ""; using (var h = SHA256.Create()) { var d = h.ComputeHash(Encoding.ASCII.GetBytes(key)); var b = new StringBuilder(); for (int i = 0; i < 8; i++) b.Append(d[i].ToString("x2")); return b.ToString(); } }
        /// once for an account; takes a moment, so not on the game's own thread
        public void MakeKeys() { using (var r = new RSACryptoServiceProvider(1024)) { var p = r.ExportParameters(true); secret = string.Join(".", new[] { B(p.Modulus), B(p.Exponent), B(p.D), B(p.P), B(p.Q), B(p.DP), B(p.DQ), B(p.InverseQ) }); Key = B(p.Modulus) + "." + B(p.Exponent); } }
        RSA Mine() { var q = secret.Split('.'); var r = RSA.Create(); r.ImportParameters(new RSAParameters { Modulus = U(q[0]), Exponent = U(q[1]), D = U(q[2]), P = U(q[3]), Q = U(q[4]), DP = U(q[5]), DQ = U(q[6]), InverseQ = U(q[7]) }); return r; }
        static byte[] Text(string riddle, int prover, int asker) { return Encoding.ASCII.GetBytes("spire-friend|" + riddle + "|" + prover + "|" + asker); }
        public static bool GoodRiddle(string s) { return Clean(s, 32) && s.Length >= 16 && s.IndexOf('.') < 0; }
        public static string Riddle() { var b = new byte[15]; using (var g = RandomNumberGenerator.Create()) g.GetBytes(b); return B(b); }
        /// the answer to a riddle, for the one with this number who asked this game (which has that number)
        public string Answer(string riddle, int me, int asker) { if (!Ready || !GoodRiddle(riddle)) return ""; using (var r = Mine()) return B(r.SignData(Text(riddle, me, asker), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)); }
        /// did the holder of this open key answer this riddle, as that number, to me?
        public static bool Check(string key, string riddle, string answer, int prover, int asker)
        {
            if (!GoodKey(key) || !GoodRiddle(riddle) || !Clean(answer, 180)) return false; try { var q = key.Split('.'); using (var r = RSA.Create()) { r.ImportParameters(new RSAParameters { Modulus = U(q[0]), Exponent = U(q[1]) }); return r.VerifyData(Text(riddle, prover, asker), U(answer), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); } } catch (FormatException) { return false; } catch (CryptographicException) { return false; }
        }
        public Friend Of(string key) { foreach (var f in List) if (f.key == key) return f; return null; } public Friend ByMark(string mark) { foreach (var f in List) if (f.Mark == mark) return f; return null; }
        public static string Name(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") if (b.Length < 18 && (char.IsLetterOrDigit(c) || c == ' ' || c == '\'' || c == '.' || c == '-' || c == '_')) b.Append(c); return b.ToString().Trim(); }
        public bool Add(string key, string name, long now) { if (!GoodKey(key) || key == Key) return false; var f = Of(key); if (f != null) { f.name = Name(name); return true; } if (List.Count >= Most) return false; List.Add(new Friend { key = key, name = Name(name), since = now }); return true; }
        public bool Remove(string key) { return List.RemoveAll(f => f.key == key) > 0; }
        /// as text: first line one's own keys, then a friend a line
        public string Write() { var b = new StringBuilder("friends1\n").Append(secret).Append('\n'); foreach (var f in List) b.Append(f.key).Append('|').Append(f.since).Append('|').Append(f.name).Append('\n'); return b.ToString(); }
        /// read with care: a line that is not right is left out, keys that are not right mean none
        public static FriendBook Read(string s)
        {
            var o = new FriendBook(); if (string.IsNullOrEmpty(s) || s.Length > 40000) return o; var L = s.Split('\n'); if (L.Length < 2 || L[0] != "friends1") return o;
            var q = L[1].Split('.'); if (q.Length == 8 && Clean(L[1], 2000)) { try { if (U(q[0]).Length == 128) { o.secret = L[1]; o.Key = q[0] + "." + q[1]; using (o.Mine()) { } } } catch (Exception e) when (e is FormatException || e is CryptographicException) { o.secret = ""; o.Key = ""; } }
            for (int i = 2; i < L.Length && o.List.Count < Most; i++) { var p = L[i].Split(new[] { '|' }, 3); long t; if (p.Length == 3 && GoodKey(p[0]) && long.TryParse(p[1], out t) && o.Of(p[0]) == null && p[0] != o.Key) o.List.Add(new Friend { key = p[0], since = t, name = Name(p[2]) }); } return o;
        }
    }

    /// what two games say to each other about it, in one room. Times in seconds. For one thread
    public class FriendTalk
    {
        class Peer { public string mark = "", key = "", riddle = "", name = ""; public bool proven, asked, asks; public double riddleAt = -99, askedAt = -99, heardAsk = -99, answered = -99; }
        readonly FriendBook book; readonly Action<int, string> tell; readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>(); public int Me; public long Clock; /* seconds since 1970, for "since" */ double spent, spentAt;
        /// somebody asks to be a friend (number, name): the player is to answer with Answer. Changed: the list or who is here changed (save, redraw)
        public event Action<int, string> Asked; public event Action Changed;
        public FriendTalk(FriendBook book, Action<int, string> tell) { this.book = book; this.tell = tell; }
        Peer Of(int id) { Peer p; if (!peers.TryGetValue(id, out p)) { if (peers.Count > 64) return null; peers[id] = p = new Peer(); } return p; }
        public void Came(int id, string name) { var p = Of(id); if (p == null) return; p.name = name; if (book.Ready) tell(id, "fr|i|" + book.Mark); }
        public void Left(int id) { if (peers.Remove(id)) Changed?.Invoke(); }
        public void Clear() { peers.Clear(); }
        /// this player in the room is a friend, and has proved it
        public bool Is(int id) { Peer p; return peers.TryGetValue(id, out p) && p.proven && book.Of(p.key) != null; }
        public bool Waits(int id) { Peer p; return peers.TryGetValue(id, out p) && p.asked; } public bool Wants(int id) { Peer p; return peers.TryGetValue(id, out p) && p.asks; }
        public int Here(Friend f) { foreach (var e in peers) if (e.Value.proven && e.Value.key == f.key) return e.Key; return 0; }
        /// ask this player to be a friend
        public bool Ask(int id, double now) { var p = Of(id); if (p == null || !book.Ready || book.List.Count >= FriendBook.Most || now - p.askedAt < 20 || Is(id)) return false; p.asked = true; p.askedAt = now; tell(id, "fr|a|" + book.Key); return true; }
        /// the player's answer to somebody who asked
        public void Answer(int id, bool yes, double now) { Peer p; if (!peers.TryGetValue(id, out p) || !p.asks) return; p.asks = false; if (!yes || !book.Ready) { tell(id, "fr|n"); return; } if (!book.Add(p.key, p.name, Clock)) { tell(id, "fr|n"); return; } tell(id, "fr|y|" + book.Key); p.proven = false; Riddle(id, p, now); Changed?.Invoke(); }
        /// take the friendship back; he is told if he is here
        public void Drop(Friend f) { int id = Here(f); if (book.Remove(f.key)) { if (id != 0) { tell(id, "fr|x"); peers[id].proven = false; } Changed?.Invoke(); } }
        void Riddle(int id, Peer p, double now) { if (now - p.riddleAt < 8) return; p.riddleAt = now; p.riddle = FriendBook.Riddle(); tell(id, "fr|c|" + p.riddle); }
        // signing costs a little: not more than a few a second, whoever asks
        bool Can(double now) { spent = Math.Max(0, spent - (now - spentAt) * 2); spentAt = now; if (spent > 6) return false; spent += 1; return true; }
        /// a private word of another game that begins with fr|
        public void Heard(int id, string name, string m, double now)
        {
            if (m == null || m.Length < 4 || m.Length > 420 || !m.StartsWith("fr|")) return; var p = Of(id); if (p == null) return; p.name = FriendBook.Name(name); var q = m.Split('|');
            switch (m[3])
            {
                case 'i': if (q.Length != 3 || q[2].Length != 16) return; p.mark = q[2]; { var f = book.ByMark(p.mark); if (f != null && !p.proven) { p.key = f.key; Riddle(id, p, now); } } if (book.Ready && now - p.answered > 30) { p.answered = now; tell(id, "fr|i|" + book.Mark); } break; // he says who he is; if that is a friend he is asked to prove it. And he is told who I am, once
                case 'a': if (q.Length != 3 || !FriendBook.GoodKey(q[2]) || q[2] == book.Key || now - p.heardAsk < 20) return; p.heardAsk = now; if (book.Of(q[2]) != null) { p.key = q[2]; tell(id, "fr|y|" + book.Key); Riddle(id, p, now); return; } /* a friend already: yes, and prove it */ if (book.List.Count >= FriendBook.Most) { tell(id, "fr|n"); return; } p.key = q[2]; p.asks = true; Asked?.Invoke(id, p.name); break;
                case 'y': if (q.Length != 3 || !p.asked || !FriendBook.GoodKey(q[2])) return; p.asked = false; if (book.Add(q[2], p.name, Clock)) { p.key = q[2]; p.proven = false; Riddle(id, p, now); Changed?.Invoke(); } break; // only who was asked can say yes
                case 'n': if (p.asked) { p.asked = false; Changed?.Invoke(); } break;
                case 'c': if (q.Length != 3 || !FriendBook.GoodRiddle(q[2]) || !book.Ready || !Can(now)) return; tell(id, "fr|p|" + q[2] + "|" + book.Answer(q[2], Me, id)); break;
                case 'p': if (q.Length != 4 || p.riddle == "" || q[2] != p.riddle) return; p.riddle = ""; { var f = book.Of(p.key); if (f != null && FriendBook.Check(p.key, q[2], q[3], id, Me)) { p.proven = true; if (p.name != "") f.name = p.name; Changed?.Invoke(); } } break; // each riddle counts once
                case 'x': if (p.proven && book.Remove(p.key)) { p.proven = false; Changed?.Invoke(); } break;
            }
        }
    }
}
