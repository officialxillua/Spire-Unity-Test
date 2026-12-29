using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    public static class IsleMenu
    {
        [MenuItem("Spire/Photos of Floor One (preview)", priority = 24)]
        public static void Run() { if (Application.isPlaying) return; SpireSetup.Open(); File.WriteAllText(IslePhotos.Flag, "photos"); EditorApplication.isPlaying = true; }
        [MenuItem("Spire/Pictures of the rooms", priority = 26)]
        static void Rooms() { if (Application.isPlaying) return; SpireSetup.Open(); File.WriteAllText(RoomPhotos.Flag, ""); EditorApplication.isPlaying = true; }
        [MenuItem("Spire/Pictures of the menus", priority = 25)]
        public static void Windows() { if (Application.isPlaying) return; SpireSetup.Open(); File.WriteAllText(MenuPhotos.Flag, "photos"); EditorApplication.isPlaying = true; }
    }
}
