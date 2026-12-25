using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

namespace ButterflyGarden.EditorTools
{
    /// <summary>
    /// Butterfly Garden never uses the network. Unity adds INTERNET automatically because packages in
    /// the project (glTFast, the MCP bridge) reference networking APIs, so remove it from the
    /// generated manifest.
    /// </summary>
    public sealed class StripUnneededPermissions : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) return;
            string xml = File.ReadAllText(manifest);
            string stripped = Regex.Replace(xml, @"\s*<uses-permission[^>]*android\.permission\.INTERNET[^>]*/>", "");
            // Haptic feedback needs VIBRATE: a normal install-time permission with no user prompt.
            if (!stripped.Contains("android.permission.VIBRATE"))
                stripped = stripped.Replace("</manifest>", "  <uses-permission android:name=\"android.permission.VIBRATE\" />\n</manifest>");
            if (stripped != xml)
            {
                File.WriteAllText(manifest, stripped);
                Debug.Log("Butterfly Garden: removed INTERNET and ensured VIBRATE permission in " + manifest);
            }
        }
    }
}
