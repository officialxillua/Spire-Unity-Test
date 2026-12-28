// A photo of the game (F2). In the editor it also goes to the Outbox of the Discord sender, which posts whatever lies there.
using System;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class Photo : MonoBehaviour
    {
        string file, name_; float t;
        static string Clean(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, ' '); return s; }
        public static string Outbox { get { try { var p = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Discord/Outbox")); return Directory.Exists(p) ? p : null; } catch (Exception) { return null; } } }
        static string Where() { var G = Game.I; var c = DB.Classes[G.classI].name; return Game.Now == Mode.Spire ? c + " in " + DB.Floors[Fight.Floor - 1].n : Game.Now == Mode.Pick ? c + " in the creator" : c + " in the city"; }
        public static void Take(string what)
        {
            var dir = Path.Combine(Application.isEditor ? "Self-test" : Application.persistentDataPath, "Photos"); Directory.CreateDirectory(dir); var n = Clean("Unity - " + (what ?? Where()) + " " + DateTime.Now.ToString("HH.mm.ss")); var p = new GameObject("Photo").AddComponent<Photo>(); p.name_ = n; p.file = Path.Combine(dir, n + ".png"); ScreenCapture.CaptureScreenshot(p.file); Sfx.Play("parry", .4f);
        }
        void Update()
        {
            t += Time.unscaledDeltaTime; if (t < .5f || !File.Exists(file)) { if (t > 6) Destroy(gameObject); return; } var o = Application.isEditor ? Outbox : null;
            try { if (o != null) { var tex = new Texture2D(2, 2); tex.LoadImage(File.ReadAllBytes(file)); File.WriteAllBytes(Path.Combine(o, name_ + ".jpg"), tex.EncodeToJPG(93)); Destroy(tex); } if (!In.Robot) Hud.Note(o != null ? "Photo sent to Discord" : "Photo saved", 1.6f); } catch (Exception e) { Debug.Log("Photo: " + e.Message); } Destroy(gameObject);
        }
    }
}
