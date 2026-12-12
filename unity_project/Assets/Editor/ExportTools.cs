using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IceCreamWorld.EditorTools
{
    /// <summary>
    /// Batch-mode export entry points. They point Unity at the machine's
    /// Android SDK/NDK (instead of the optional Unity-bundled copies) and then
    /// run flutter_embed_unity's exporter in the same editor process.
    ///   -buildTarget Android -executeMethod IceCreamWorld.EditorTools.ExportTools.ExportAndroid -exportPath .../android/unityLibrary
    ///   -buildTarget iOS     -executeMethod IceCreamWorld.EditorTools.ExportTools.ExportIos     -exportPath .../ios/unityLibrary
    /// </summary>
    public static class ExportTools
    {
        public static void ExportAndroid()
        {
            BuildConfigurator.Configure();
#if UNITY_ANDROID
            var home = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
            var sdk = Environment.GetEnvironmentVariable("ANDROID_HOME");
            if (string.IsNullOrEmpty(sdk)) sdk = Path.Combine(home, "Library/Android/sdk");
            var ndk = Path.Combine(sdk, "ndk/27.2.12479018");
            if (!Directory.Exists(sdk)) throw new Exception("Android SDK not found at " + sdk);
            if (!Directory.Exists(ndk)) throw new Exception("NDK r27c (27.2.12479018) not found at " + ndk);
            sdk = MakeUnitySdkView(sdk);
            EditorPrefs.SetBool("SdkUseEmbedded", false);
            EditorPrefs.SetBool("NdkUseEmbedded", false);
            UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdk;
            UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = ndk;
            Debug.Log($"[ExportTools] SDK {sdk}, NDK {ndk}, JDK {UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath}");
#endif
            ProjectExporterBatchmode.ExportProject();
        }

        /// <summary>
        /// Unity 6000.3 parses the output of the older sdkmanager (cmdline-tools 16).
        /// Newer cmdline-tools print a different table, which Unity reads as
        /// "platform-tools 0.0". We give Unity a symlinked view of the same SDK
        /// whose cmdline-tools/latest is version 16.0; nothing is copied or changed.
        /// </summary>
        static string MakeUnitySdkView(string sdk)
        {
            var old = Path.Combine(sdk, "cmdline-tools/16.0");
            if (!Directory.Exists(old)) return sdk;
            var view = Path.Combine(Path.GetDirectoryName(sdk), "unity-sdk-view");
            Directory.CreateDirectory(view);
            foreach (var entry in Directory.GetFileSystemEntries(sdk))
            {
                var name = Path.GetFileName(entry);
                if (name == "cmdline-tools") continue;
                var link = Path.Combine(view, name);
                if (!File.Exists(link) && !Directory.Exists(link)) Run("/bin/ln", $"-s \"{entry}\" \"{link}\"");
            }
            var tools = Path.Combine(view, "cmdline-tools");
            Directory.CreateDirectory(tools);
            var latest = Path.Combine(tools, "latest");
            if (!Directory.Exists(latest)) Run("/bin/ln", $"-s \"{old}\" \"{latest}\"");
            return view;
        }

        static void Run(string exe, string args)
        {
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, args) { UseShellExecute = false });
            p.WaitForExit();
        }

        /// <summary>
        /// iOS export. Pass -iosSimulator to build for the Apple-silicon simulator;
        /// without it the export targets real devices (App Store builds).
        /// </summary>
        public static void ExportIos()
        {
            BuildConfigurator.Configure();
            bool sim = Array.IndexOf(Environment.GetCommandLineArgs(), "-iosSimulator") >= 0;
            PlayerSettings.iOS.sdkVersion = sim ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
            if (sim) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            Debug.Log("[ExportTools] iOS SDK: " + PlayerSettings.iOS.sdkVersion);
            ProjectExporterBatchmode.ExportProject();
        }
    }
}
