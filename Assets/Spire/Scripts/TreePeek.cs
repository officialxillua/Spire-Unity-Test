// The big tree: what stands in it for a class (TreeBook), and looking at the tree of another class from the skill page (TreePeek). By Abel.
// Whoever looks changes nothing: the tree that is shown is built anew from the save, belongs to nobody, and is thrown away with its pictures when the page closes, the hero changes or he takes another weapon. Nothing in here writes.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    /// the abilities of a class: its three ways, and two that came later. What is switched off in SpireData (the files that begin with abel) or has no movement is not in here, and the page says "Not made yet"
    public class TreeBook
    {
        /// own: every picture is cut for this book alone, and goes with it
        public TreeBook(bool own = false) { this.own = own; } readonly bool own;
        string cls = ""; ClassD plain; readonly Dictionary<string, SkillD> all = new Dictionary<string, SkillD>(); readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>(); bool sheetRead; public string Cls { get { return cls; } } public ClassD Plain { get { return plain; } }
        public void Load(string c)
        {
            if (cls == c && plain != null) return; Forget(); cls = c; plain = Array.Find(DB.Classes, q => q.id == c); if (plain == null) return; foreach (var s in plain.skills) all[s.move] = s;
            if (c == WarlockWays.Cls) { WarlockWays.Known(); for (int w = 1; w < 3; w++) { var S = WarlockWays.Skills_(w); if (S != null) foreach (var s in S) if (WarlockWays.Allowed(s.move)) all[s.move] = s; } }
            if (c == PaladinCall.Cls && PaladinCall.Allowed) { PaladinCall.Known(); all[PaladinCall.Move] = PaladinCall.Skill; } if (c == LittleFox.Cls && LittleFox.Allowed) { LittleFox.Known(); all[LittleFox.Move] = LittleFox.Skill; }
            for (int w = 1; w < 3; w++) { var W = Ways.Ready(c, w) ? Ways.Of(c, w) : null; if (W != null) foreach (var s in W.skills) if (!all.ContainsKey(s.move) && DB.Moves.ContainsKey(s.move)) all[s.move] = s; }
        }
        public SkillD Skill(string move) { if (OneTree.IsStat(move)) return OneTree.StatSkill(move); SkillD s; return move != null && all.TryGetValue(move, out s) ? s : null; }
        /// nothing of it is left, no picture either
        public void Forget() { foreach (var t in pics.Values) if (t) UnityEngine.Object.Destroy(t); pics.Clear(); all.Clear(); sheetRead = false; cls = ""; plain = null; }

        // ---- pictures, by the move ----
        public Texture2D Pic(string move)
        {
            if (move == null || plain == null) return Texture2D.whiteTexture; var t = WarlockWays.PetPic(move) ?? LittleFox.Picture(move) ?? PaladinCall.Picture(move); if (t) return t; if (pics.TryGetValue(move, out t) && t) return t;
            for (int i = 0; i < plain.skills.Length; i++) if (plain.skills[i].move == move) { int row = 0; while (row < DB.Classes.Length - 1 && DB.Classes[row].id != cls) row++; if (!own || move == DoubleJump.Move) return Mx.Skill(row, i); t = First(row, i); if (t) pics[move] = t; return t ? t : Texture2D.whiteTexture; }
            if (!sheetRead) { sheetRead = true; Cut(); } return pics.TryGetValue(move, out t) && t ? t : Texture2D.whiteTexture;
        }
        static Texture2D Piece(Texture2D from, int x, int y, int w, int h) { var t = new Texture2D(w, h, TextureFormat.RGBA32, true, Mx.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels(from.GetPixels(x, y, w, h)); t.Apply(true, true); return t; }
        // the same piece as Mx.Skill cuts, but that one keeps it for good
        static Texture2D First(int row, int col) { var s = Looks.Icons; if (!s) return null; int w = s.width / 14, h = s.height / 13; return Piece(s, col * w, s.height - (row + 1) * h, w, h); }
        // the two other ways lie on one large sheet: theirs are cut out once, and the sheet is put away again
        void Cut()
        {
            var a = Resources.Load<TextAsset>("SpireMenus/wayicons"); if (!a) return; var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false, Mx.Linear); sheet.LoadImage(a.bytes, false); Resources.UnloadAsset(a);
            for (int w = 1; w < 3; w++) { var W = Ways.Of(cls, w); if (W != null) foreach (var s in W.skills) { int x = s.pic % 16 * 96, y = sheet.height - (s.pic / 16 + 1) * 96; if (s.pic < 0 || y < 0 || x + 96 > sheet.width) continue; pics[s.move] = Piece(sheet, x, y, 96, 96); } } UnityEngine.Object.Destroy(sheet);
        }
    }

    public static class TreePeek
    {
        static readonly Dictionary<string, TreeBook> books = new Dictionary<string, TreeBook>(); static TreeBook book; static OneTree.Build build; static Hero by; static int seen, level; static float way; static string say = "";
        public static bool On { get { return build != null; } } public static OneTree.Build Tree { get { return build; } } public static ClassD Class { get { return book.Plain; } } public static SkillD Skill(string m) { return book.Skill(m); } public static Texture2D Pic(string m) { return book.Pic(m); }
        /// the level of that weapon, 0: never played. And how far to the next one
        public static int Level { get { return level; } } public static float Way { get { return way; } } public static string Say { get { return say; } }
        /// the tree of this class as it lies in the save. False: there is none to show
        public static bool Open(string cls)
        {
            var h = Game.I != null ? Game.I.hero : null; var T = OneTree.Of(cls); if (h == null || DevTree.Tree == null || T == null || T.columns == null || T.columns.Length == 0) return false; if (h.c.id == cls) { Close(); return false; } TreeBook k; if (!books.TryGetValue(cls, out k)) books[cls] = k = new TreeBook(true); k.Load(cls); if (k.Plain == null) return false;
            bool played = PlayerPrefs.HasKey(TreeSave.K(cls, "level")); int lv = Mathf.Clamp(PlayerPrefs.GetInt(TreeSave.K(cls, "level"), 1), 1, ZoneRules.Top), xp = PlayerPrefs.GetInt(TreeSave.K(cls, "xp"), 0); var r = new TreeSave.Rec(); string name = Wield.On && Heroes.Last != null ? Heroes.Last.name : Heroes.Of(cls) != null ? Heroes.Of(cls).name : "";
            if (played) { r = TreeSave.Read(PlayerPrefs.GetString(TreeSave.K(cls, TreeSave.Tree), "")); if (r.any && TreeSave.Other(r, lv, xp, name)) r = new TreeSave.Rec(); } bool any = r.any; TreeSave.Begin(ref r, lv, xp); var b = new OneTree.Build(cls, k.Skill) { level = r.use }; var old = played && !any ? TreeSave.Had(cls, k.Plain) : null;
            b.opened = r.open || OneTree.ByRule(cls, lv) || old != null && old.Exists(m => { int c; return b.Node(m, out c) != null && c > 0; }); if (any) b.Read(r.say); else if (old != null) TreeSave.Carry(b, old); /* he has not been played since there is a tree: what he will find */
            book = k; by = h; level = played ? r.use : 0; way = !played ? 0 : r.use >= ZoneRules.TreeTop ? 1 : Mathf.Clamp01(r.done / (float)DB.XpFor(r.use)); seen = Time.frameCount; say = "You are looking at the " + k.Plain.name + ". " + (Wield.On ? "Take it in your hand to learn" : "Play this class to learn"); build = b; return true;
        }
        /// the page is there, and this hero looks at it
        public static void Seen(Hero h) { if (On && (h != by || h.c.id == book.Cls)) Close(); seen = Time.frameCount; }
        /// once in every picture: nobody looks any more
        public static void Step() { if (!On && books.Count == 0) return; var h = Game.I != null ? Game.I.hero : null; if (On && h != by || Time.frameCount > seen + 3) Close(true); }
        /// back to his own. all: the page is closed, and the pictures go too
        public static void Close(bool all = false) { build = null; book = null; by = null; say = ""; level = 0; way = 0; seen = Time.frameCount; if (!all) return; foreach (var k in books.Values) k.Forget(); books.Clear(); }
    }
}
