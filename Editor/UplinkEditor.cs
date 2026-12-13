using System;
using UnityEditor;
using UnityEngine;

namespace Uplink.Editor
{
    /// <summary>The Uplink Client's inspector: who this is and how it stands, while playing.</summary>
    [CustomEditor(typeof(UplinkClientBehaviour))]
    public sealed class UplinkClientBehaviourEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var b = (UplinkClientBehaviour)target;
            EditorGUILayout.Space();
            if (Application.isPlaying && b.Client != null)
            {
                EditorGUILayout.LabelField("Id", b.Client.Id);
                EditorGUILayout.LabelField("Connected", b.Client.IsConnected ? "yes" : "no");
                Repaint();
            }
            else if (!string.IsNullOrEmpty(b.keyPref) && PlayerPrefs.HasKey(b.keyPref))
            {
                EditorGUILayout.HelpBox($"A key is kept in PlayerPrefs \"{b.keyPref}\".", MessageType.None);
                if (GUILayout.Button("Forget the kept key (a new identity next run)"))
                {
                    PlayerPrefs.DeleteKey(b.keyPref);
                    PlayerPrefs.Save();
                }
            }
        }
    }

    public static class UplinkMenu
    {
        [MenuItem("Tools/Uplink/Check the native library")]
        public static void Check()
        {
            try
            {
                uint abi = UplinkClient.LibraryAbi();
                string key = UplinkClient.GenerateKey();
                string id = UplinkClient.IdOf(key);
                bool ok = abi == UplinkClient.PackageAbi;
                EditorUtility.DisplayDialog("Uplink",
                    ok
                        ? $"The native library is found (ABI {abi}) and works: a new key's id is {id}."
                        : $"The native library is ABI {abi}; this package wants {UplinkClient.PackageAbi}. Build ffi/ from the same uplink-sdk version.",
                    "OK");
            }
            catch (DllNotFoundException e)
            {
                EditorUtility.DisplayDialog("Uplink",
                    "The native library wasn't found: put uplink.dll in the package's Plugins/Windows/x86_64/ (see TESTING.md), then restart the editor.\n\n" + e.Message,
                    "OK");
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("Uplink", e.GetType().Name + ": " + e.Message, "OK");
            }
        }
    }

    /// <summary>
    /// Sets each native library's platforms as it is imported, by the folder it is in (Plugins/Windows/x86_64 and so on),
    /// so a library dropped into the package (installed from disk) works without touching its import settings.
    /// </summary>
    public sealed class UplinkNativeImporter : AssetPostprocessor
    {
        private void OnPreprocessAsset()
        {
            if (!(assetImporter is PluginImporter p)) return;
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("com.uplinkmessenger.uplink/Plugins/") || path.Contains("/Plugins/WebGL/")) return;
            string file = System.IO.Path.GetFileName(path);
            if (!file.StartsWith("uplink", StringComparison.Ordinal) && !file.StartsWith("libuplink", StringComparison.Ordinal)) return;

            p.SetCompatibleWithAnyPlatform(false);
            p.SetCompatibleWithEditor(false);
            if (path.Contains("/Plugins/Windows/x86_64/"))
            {
                p.SetCompatibleWithEditor(true);
                p.SetEditorData("OS", "Windows");
                p.SetEditorData("CPU", "x86_64");
                p.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
            }
            else if (path.Contains("/Plugins/macOS/"))
            {
                p.SetCompatibleWithEditor(true);
                p.SetEditorData("OS", "OSX");
                p.SetEditorData("CPU", "AnyCPU");
                p.SetCompatibleWithPlatform(BuildTarget.StandaloneOSX, true);
            }
            else if (path.Contains("/Plugins/Linux/x86_64/"))
            {
                p.SetCompatibleWithEditor(true);
                p.SetEditorData("OS", "Linux");
                p.SetEditorData("CPU", "x86_64");
                p.SetCompatibleWithPlatform(BuildTarget.StandaloneLinux64, true);
            }
            else if (path.Contains("/Plugins/iOS/"))
            {
                p.SetCompatibleWithPlatform(BuildTarget.iOS, true);
            }
            else if (path.Contains("/Plugins/Android/arm64-v8a/"))
            {
                p.SetCompatibleWithPlatform(BuildTarget.Android, true);
                p.SetPlatformData(BuildTarget.Android, "CPU", "ARM64");
            }
        }
    }
}
