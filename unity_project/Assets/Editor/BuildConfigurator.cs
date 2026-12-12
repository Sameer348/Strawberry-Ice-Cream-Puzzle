using System;
using System.IO;
using IceCreamWorld.Bridge;
using IceCreamWorld.Core;
using IceCreamWorld.Gameplay;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IceCreamWorld.EditorTools
{
    /// <summary>
    /// Reproducible project setup, runnable from the menu or batch mode:
    ///   Unity -batchmode -projectPath unity_project -buildTarget Android
    ///         -executeMethod IceCreamWorld.EditorTools.BuildConfigurator.Configure -quit
    /// Sets privacy-safe player settings, creates the URP asset and the Boot scene.
    /// </summary>
    public static class BuildConfigurator
    {
        const string AppId = "com.qurat.strawberryicecream";
        const string ProductName = "Strawberry Ice Cream World";
        const string ScenePath = "Assets/Scenes/Boot.unity";
        const string UrpDir = "Assets/Settings";

        [MenuItem("Ice Cream World/Configure Project")]
        public static void Configure()
        {
            ConfigurePlayer();
            ConfigureUrp();
            BuildBootScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[BuildConfigurator] done");
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Qurat";
            PlayerSettings.productName = ProductName;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.enableCrashReportAPI = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            foreach (var t in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                PlayerSettings.SetApplicationIdentifier(t, AppId);
                PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);
            }

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            // Match the Flutter app's compileSdk (36); AGP 9.1 does not support 37 yet.
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            // Requirements of flutter_embed_unity's exporter.
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            // OpenGL ES 3 first (widest support, incl. emulators), Vulkan as fallback.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3, UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
            EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.iOS, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.iOS, Il2CppCodeGeneration.OptimizeSpeed);
            // Strip unused engine code (all game code is referenced from the Boot scene).
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.iOS.targetOSVersionString = "13.0";

            // No internet permission is requested by Unity.
            PlayerSettings.Android.forceInternetPermission = false;

            // Privacy: disable every Unity data service.
            UnityEditor.Analytics.AnalyticsSettings.enabled = false;
            UnityEditor.Analytics.PerformanceReportingSettings.enabled = false;
            UnityEditor.CrashReporting.CrashReportingSettings.enabled = false;

            // Legacy Input Manager (used by gameplay scripts).
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings.Length > 0)
            {
                var so = new SerializedObject(settings[0]);
                var input = so.FindProperty("activeInputHandler");
                if (input != null)
                {
                    input.intValue = 0;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

#if UNITY_ANDROID
            // Use the NDK r27c installed in the user's Android SDK; JDK/SDK from Unity's modules.
            var home = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
            var ndk = Path.Combine(home, "Library/Android/sdk/ndk/27.2.12479018");
            if (Directory.Exists(ndk))
            {
                UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = ndk;
            }
            var sdk = Path.Combine(home, "Library/Android/sdk");
            if (Directory.Exists(sdk))
            {
                UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdk;
            }
#endif
        }

        static void ConfigureUrp()
        {
            Directory.CreateDirectory(UrpDir);
            var assetPath = $"{UrpDir}/MobileURP.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, $"{UrpDir}/MobileURP_Renderer.asset");
                urp = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urp, assetPath);
            }
            urp.supportsHDR = false;
            // No MSAA: the iOS simulator and some GPUs reject multisampled passes when
            // Unity is embedded; at phone DPI the toon look stays clean without it.
            urp.msaaSampleCount = 1;
            urp.renderScale = 1f;
            urp.shadowDistance = 6f;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            for (var i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
        }

        static void BuildBootScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(1f, 0.92f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(1f, 0.85f, 0.8f);
            RenderSettings.ambientGroundColor = new Color(0.75f, 0.9f, 0.85f);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<AudioListener>();
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowMSAA = false;
            cam.backgroundColor = new Color(1f, 0.87f, 0.9f);
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 30f;
            camGo.transform.SetPositionAndRotation(new Vector3(0, 1.15f, -1.9f), Quaternion.Euler(22f, 0, 0));
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            new GameObject(FlutterBridge.ObjectName).AddComponent<FlutterBridge>();
            new GameObject("GameSession").AddComponent<GameSession>();

            // The 3D world is built at runtime by the GameDirector from procedural meshes.
            var director = new GameObject("GameDirector").AddComponent<GameDirector>();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/CandyToon.shader");
            if (shader == null) throw new Exception("CandyToon shader not found");
            var so = new SerializedObject(director);
            so.FindProperty("toonShader").objectReferenceValue = shader;
            so.FindProperty("particleShader").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/CandyParticle.shader");
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
