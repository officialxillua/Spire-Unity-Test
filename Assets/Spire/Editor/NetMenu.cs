using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    public static class NetMenu
    {
        [MenuItem("Spire/Playing together (test with three others)", priority = 26)]
        public static void Run() { if (Application.isPlaying) return; SpireSetup.Open(); File.WriteAllText(NetTest.Flag, "together"); EditorApplication.isPlaying = true; }
    }
}
