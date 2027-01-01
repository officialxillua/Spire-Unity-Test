// Only the game and the start and stop buttons: the game view fills the whole editor (Owen, 1 January). Menu Spire, "Just the game": press again and all the panels are back as they were.
// Kept on this computer alone, so nobody else's Unity changes. By Jerry Jr.
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    static class SpireJustGame
    {
        const string Key = "Spire.JustGame", Item = "Spire/Just the game"; static bool On { get { return EditorPrefs.GetBool(Key, false); } }
        [InitializeOnLoadMethod] static void Boot() { if (Application.isBatchMode) return; EditorApplication.delayCall += Again; EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredPlayMode || s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Again; }; }
        static void Again() { if (On) Fill(true); }
        [MenuItem(Item, priority = 0)] static void Turn() { bool v = !On; EditorPrefs.SetBool(Key, v); Fill(v); }
        [MenuItem(Item, true)] static bool Mark() { Menu.SetChecked(Item, On); return true; }
        static void Fill(bool v)
        {
            var t = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"); if (t == null) return; var all = Resources.FindObjectsOfTypeAll(t); var w = all.Length > 0 ? all[0] as EditorWindow : v ? EditorWindow.GetWindow(t) : null;
            if (w == null || w.maximized == v) return; w.Show(); w.maximized = v;
        }
    }
}
