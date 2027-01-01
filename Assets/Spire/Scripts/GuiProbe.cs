// A probe for "Measure the game" (Otto, 31 December): can Unity's immediate GUI be drawn into a picture of our own in the middle of its drawing, and what do its shaders leave there?
// The cure for the screen texts (keep what does not change as a finished picture) stands or falls with that, and only this machine can tell. In ONE drawing of the GUI it makes a picture of
// 64 dots, draws a few known things into it (two half see-through squares that overlap, one drawn the plain way, a rounded one, two letters), reads the dots back and writes the numbers down.
// It touches nothing of the game and is gone afterwards. Only in the Unity editor.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class GuiProbe : MonoBehaviour
    {
        public static bool Done; public static readonly List<string> Lines = new List<string>(); static GuiProbe me;
        public static void Begin() { Done = false; Lines.Clear(); if (me) Destroy(me.gameObject); me = new GameObject("GUI probe").AddComponent<GuiProbe>(); me.useGUILayout = false; }
        public static void End() { if (me) Destroy(me.gameObject); me = null; }
        static string B(Color32 c) { return c.r + " " + c.g + " " + c.b + " " + c.a; }
        void OnGUI()
        {
            if (Done || Event.current.type != EventType.Repaint) return; Done = true; var before = RenderTexture.active; RenderTexture rt = null; Texture2D t = null; bool pushed = false; var m = GUI.matrix; var col = GUI.color;
            Lines.Add("drawn on: " + SystemInfo.graphicsDeviceType + "; the picture the GUI was drawing into when it began: " + (before ? before.name + " " + before.width + " x " + before.height + " " + before.graphicsFormat : "none (the screen itself)") + "; colours of the project: " + QualitySettings.activeColorSpace);
            try
            {
                rt = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); RenderTexture.active = rt; GL.Clear(true, true, new Color(0, 0, 0, 0)); GL.PushMatrix(); pushed = true; GL.LoadPixelMatrix(0, 64, 64, 0); GUI.matrix = Matrix4x4.identity; var w = Texture2D.whiteTexture;
                GUI.DrawTexture(new Rect(0, 0, 16, 16), w, ScaleMode.StretchToFill, true, 0, new Color(1, 0, 0, .5f), 0, 0); GUI.DrawTexture(new Rect(8, 0, 16, 16), w, ScaleMode.StretchToFill, true, 0, new Color(0, 1, 0, .5f), 0, 0);
                GUI.color = new Color(0, 0, 1, .5f); GUI.DrawTextureWithTexCoords(new Rect(32, 0, 16, 16), w, new Rect(0, 0, 1, 1)); GUI.DrawTextureWithTexCoords(new Rect(40, 0, 16, 16), w, new Rect(0, 0, 1, 1)); GUI.color = col;
                GUI.DrawTexture(new Rect(0, 32, 16, 16), w, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, .5f), 0, 6);
                var st = new GUIStyle { fontSize = 20, clipping = TextClipping.Overflow }; st.normal.textColor = new Color(1, 1, 1, 1); GUI.Label(new Rect(30, 30, 34, 34), "HH", st);
                t = new Texture2D(64, 64, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); t.Apply(false); var p = t.GetPixels32();
                // the picture may stand on its head, depending on the graphics card's way: each place is read at both heights
                System.Func<int, int, string> at = (x, y) => B(p[y * 64 + x]) + "  |  " + B(p[(63 - y) * 64 + x]);
                Lines.Add("numbers are red green blue cover, 0 to 255, as they lie in the picture (read from above | read from below)");
                Lines.Add("  nothing drawn (60,20):                         " + at(60, 20));
                Lines.Add("  red, half see-through, alone (3,4):            " + at(3, 4));
                Lines.Add("  green half see-through over the red (12,4):    " + at(12, 4));
                Lines.Add("  green alone (20,4):                            " + at(20, 4));
                Lines.Add("  blue the plain way, half, alone (35,4):        " + at(35, 4));
                Lines.Add("  blue over blue (44,4):                         " + at(44, 4));
                Lines.Add("  rounded white, half, its middle (8,40):        " + at(8, 40));
                Lines.Add("  rounded white, its very corner (0,32):         " + at(0, 32));
                /* the letters are the only white thing right of the middle (the squares there are blue) */ int most = 0, lit = 0; for (int y = 0; y < 64; y++) for (int x = 30; x < 64; x++) { var c = p[y * 64 + x]; if (c.r == 0 || c.r != c.g || c.g != c.b) continue; lit++; if (c.a > most) most = c.a; }
                Lines.Add("  the letters (white): dots " + lit + ", strongest cover " + most);
                int any = 0; foreach (var c in p) if (c.a > 0 || c.r > 0 || c.g > 0 || c.b > 0) any++; Lines.Add("  dots of the 4096 with anything in them: " + any + (any == 0 ? "   -> NOTHING ARRIVED in the picture" : ""));
            }
            catch (System.Exception e) { Lines.Add("it broke off: " + e.GetType().Name + " " + e.Message); }
            finally { if (pushed) GL.PopMatrix(); GUI.matrix = m; GUI.color = col; RenderTexture.active = before; if (rt) RenderTexture.ReleaseTemporary(rt); if (t) Destroy(t); }
            Lines.Add("put back: the picture the GUI draws into is " + (RenderTexture.active == before ? "the same as before" : "NOT the same as before"));
        }
    }
}
#endif
