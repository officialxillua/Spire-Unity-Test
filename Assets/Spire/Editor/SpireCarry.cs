// The project's company name changed from "DefaultCompany" to "Spire" (30 December). Unity keeps what the game has saved in the editor under that name, so every hero, house and setting of the dev build would seem to be gone.
// Once, when the project is opened under the new name, whatever is missing there is copied over from the old place. Nothing is deleted or written over.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    [InitializeOnLoad] public static class SpireCarry
    {
        const string Done = "spire.editor.carried";
        static SpireCarry() { EditorApplication.delayCall += Run; }
        static void Run()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor || Application.companyName != "Spire" || EditorApplication.isPlayingOrWillChangePlaymode || PlayerPrefs.HasKey(Done)) return;
            try
            {
                var i = new ProcessStartInfo("reg", "query \"HKCU\\Software\\Unity\\UnityEditor\\DefaultCompany\\" + Application.productName + "\"") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 }; string all; using (var p = Process.Start(i)) { all = p.StandardOutput.ReadToEnd(); p.WaitForExit(); }
                int n = 0; foreach (var line in all.Split('\n'))
                {
                    var l = line.TrimEnd('\r'); if (!l.StartsWith("    ")) continue; int t = l.LastIndexOf("    REG_", StringComparison.Ordinal); if (t < 4) continue; string name = l.Substring(4, t - 4), rest = l.Substring(t + 4); int h = name.LastIndexOf("_h", StringComparison.Ordinal), gap = rest.IndexOf("    ", StringComparison.Ordinal); if (h <= 0 || gap < 0) continue; name = name.Substring(0, h); string kind = rest.Substring(0, gap), v = rest.Substring(gap).Trim(); if (name.StartsWith("unity.", StringComparison.OrdinalIgnoreCase) || PlayerPrefs.HasKey(name)) continue;
                    if (kind == "REG_BINARY") { var b = new byte[v.Length / 2]; for (int k = 0; k < b.Length; k++) b[k] = byte.Parse(v.Substring(k * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture); int end = b.Length; while (end > 0 && b[end - 1] == 0) end--; PlayerPrefs.SetString(name, Encoding.UTF8.GetString(b, 0, end)); n++; }
                    else if (kind == "REG_DWORD" && v.StartsWith("0x") && v.Length <= 10) { uint u; if (uint.TryParse(v.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out u)) { PlayerPrefs.SetInt(name, unchecked((int)u)); n++; } }
                }
                PlayerPrefs.SetInt(Done, 1); PlayerPrefs.Save(); if (n > 0) UnityEngine.Debug.Log("Spire: " + n + " saved things of the dev build were carried over to the new name of the project.");
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("Spire: what the dev build had saved could not be carried over. " + e.Message); }
        }
    }
}
