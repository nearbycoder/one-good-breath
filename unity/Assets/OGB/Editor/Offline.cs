using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

/// <summary>The game never uses the network, so the Android app does not ask for it: Unity adds the permission by itself when the web request classes are in the build.</summary>
class Offline : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 100;
    public void OnPostGenerateGradleAndroidProject(string library)
    {
        const string net = "android.permission.INTERNET"; int had = 0;
        foreach (var f in new[] { Path.Combine(library, "src/main/AndroidManifest.xml"), Path.Combine(library, "../launcher/src/main/AndroidManifest.xml") })
        {
            if (!File.Exists(f)) continue; string s = File.ReadAllText(f), t = Regex.Replace(s, "\\s*<uses-permission[^>]*" + Regex.Escape(net) + "\"[^>]*/>", _ => { had++; return ""; });
            if (f.Contains("launcher"))
            {   // whatever a library inside still asks for is taken out where everything is put together
                if (!t.Contains("xmlns:tools")) t = new Regex("<manifest ").Replace(t, "<manifest xmlns:tools=\"http://schemas.android.com/tools\" ", 1);
                int at = t.LastIndexOf("</manifest>"); if (at > 0) t = t.Insert(at, "  <uses-permission android:name=\"" + net + "\" tools:node=\"remove\" />\n");
            }
            if (t != s) File.WriteAllText(f, t);
        }
        Debug.Log("BUILD android without network permission, taken out " + had);
    }
}
