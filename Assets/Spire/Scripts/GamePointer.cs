// The mouse pointer of the game (Owen, 1 January: "a special cursor with the theme of the game"): a blade of blue glass in gold with a star at its heel, which lights up while the button is down.
// Seen wherever the mouse is free: with Ctrl, in the book, in shops, on the map. The pictures are Resources/SpireMenus/cursor and cursor_down. By Jerry Jr.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpireTest
{
    [DefaultExecutionOrder(900)]
    public class GamePointer : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (Application.isBatchMode) return; var g = new GameObject("Pointer"); DontDestroyOnLoad(g); g.AddComponent<GamePointer>(); }
        static readonly Vector2 tip = new Vector2(3, 3); Texture2D up, down, now;
        static Texture2D Read(string n)
        {
            var a = Resources.Load<TextAsset>("SpireMenus/" + n); if (a == null) return null; var q = new Texture2D(2, 2, TextureFormat.RGBA32, false); if (!q.LoadImage(a.bytes)) { Destroy(q); return null; }
            // LoadImage makes ARGB32 of it, and a pointer has to be RGBA32: so the points are carried over
            var t = new Texture2D(q.width, q.height, TextureFormat.RGBA32, false) { name = n, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; t.SetPixels32(q.GetPixels32()); t.Apply(false, false); Destroy(q);
#if UNITY_EDITOR
            t.alphaIsTransparency = true;
#endif
            return t;
        }
        static bool Pressed
        {
#if ENABLE_INPUT_SYSTEM
            get { return Mouse.current != null && Mouse.current.leftButton.isPressed; }
#else
            get { return Input.GetMouseButton(0); }
#endif
        }
        void Start() { up = Read("cursor"); down = Read("cursor_down"); if (down == null) down = up; if (up == null) enabled = false; }
        void Update() { if (!Cursor.visible) return; var t = Pressed ? down : up; if (t == now) return; now = t; Cursor.SetCursor(t, tip, CursorMode.Auto); }
        void OnApplicationFocus(bool on) { now = null; }
        void OnDestroy() { Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto); if (up != null) Destroy(up); if (down != null && down != up) Destroy(down); }
    }
}
