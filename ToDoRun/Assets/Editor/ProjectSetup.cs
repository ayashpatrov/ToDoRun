using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ToDoRun.EditorTools
{
    /// <summary>
    /// Настройка проекта и сборка. Запускается из build.ps1 в batch-режиме
    /// или из меню ToDoRun в редакторе.
    /// </summary>
    public static class ProjectSetup
    {
        // Версия игры. AndroidVersionCode увеличивать на 1 перед КАЖДОЙ загрузкой в Google Play.
        const string Version = "1.0.0";
        const int AndroidVersionCode = 2;

        const string ScenePath = "Assets/Scenes/Main.unity";
        const string BalancePath = "Assets/Resources/GameBalance.asset";
        const string IconPath = "Assets/Art/icon_app.png";

        [MenuItem("ToDoRun/Setup Project")]
        public static void Setup()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            if (AssetDatabase.LoadAssetAtPath<GameBalance>(BalancePath) == null)
            {
                var b = ScriptableObject.CreateInstance<GameBalance>();
                AssetDatabase.CreateAsset(b, BalancePath);
            }

            PlayerSettings.companyName = "Everlasting Sprint";
            PlayerSettings.productName = "Everlasting Sprint";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.everlastingsprint.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.everlastingsprint.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.everlastingsprint.game");

            // ориентация: только альбомная, в обе стороны
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // desktop
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            // android
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;

            // webgl
            PlayerSettings.WebGL.template = "PROJECT:EverlastingSprint"; // Assets/WebGLTemplates/EverlastingSprint
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            }
#if UNITY_ANDROID
            SetAdaptiveIcon();
#endif

            // уведомления планёрки (спека, 9.13): иконки и перезапуск расписания после перезагрузки телефона
            foreach (var tp in new[] { IconPath, "Assets/Art/notif_small.png" })
            {
                var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                if (ti != null && !ti.isReadable) { ti.isReadable = true; ti.SaveAndReimport(); }
            }
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            var nSmall = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/notif_small.png");
            if (nSmall != null && icon != null)
            {
                Unity.Notifications.NotificationSettings.AndroidSettings.ClearDrawableResources();
                Unity.Notifications.NotificationSettings.AndroidSettings.AddDrawableResource("notif_small", nSmall, Unity.Notifications.NotificationIconType.Small);
                Unity.Notifications.NotificationSettings.AndroidSettings.AddDrawableResource("notif_large", icon, Unity.Notifications.NotificationIconType.Large);
            }
            Unity.Notifications.NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;

            AssetDatabase.SaveAssets();
            Debug.Log("[ToDoRun] Project setup complete");
        }

#if UNITY_ANDROID
        /// <summary>Adaptive-иконка Android: слой 0 — фон с петлёй, слой 1 — человек, слой 2 — одноцветный силуэт. Слои рисует tools/gen_art.py.</summary>
        static void SetAdaptiveIcon()
        {
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/icon_bg.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/icon_fg.png");
            var mono = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/icon_mono.png");
            if (bg == null || fg == null || mono == null) throw new FileNotFoundException("Нет слоёв Assets/Art/icon_{bg,fg,mono}.png, запустите tools/gen_art.py");
            var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var i in icons) i.SetTextures(bg, fg, mono);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
#endif

        [MenuItem("ToDoRun/Build/Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/EverlastingSprint.exe");

        [MenuItem("ToDoRun/Build/Android")]
        public static void BuildAndroid() => Build(BuildTarget.Android, "Builds/Android/EverlastingSprint.apk");

        /// <summary>
        /// .aab для Google Play, подписанный ключом загрузки. Только из build.ps1 -Targets AAB:
        /// путь к ключу и пароль приходят через переменные окружения и в проект не сохраняются.
        /// </summary>
        public static void BuildAAB()
        {
            string keystore = Environment.GetEnvironmentVariable("TODORUN_KEYSTORE");
            string pass = Environment.GetEnvironmentVariable("TODORUN_KEYSTORE_PASS");
            if (string.IsNullOrEmpty(keystore) || string.IsNullOrEmpty(pass) || !File.Exists(keystore))
            {
                Debug.LogError("[ToDoRun] Нет ключа подписи. Собирайте через build.cmd -Targets AAB");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Build(BuildTarget.Android, "Builds/Android/EverlastingSprint.aab", () =>
            {
                EditorUserBuildSettings.buildAppBundle = true;
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = pass;
                PlayerSettings.Android.keyaliasName = "upload";
                PlayerSettings.Android.keyaliasPass = pass;
            });
        }

        static void ResetAndroidSigning()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = "";
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.keyaliasPass = "";
        }

        [MenuItem("ToDoRun/Build/WebGL")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "Builds/WebGL");

        static void Build(BuildTarget target, string relPath, Action configure = null)
        {
            Setup();
            ResetAndroidSigning();
            configure?.Invoke();
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string path = Path.Combine(root, relPath);
            Directory.CreateDirectory(target == BuildTarget.WebGL ? path : Path.GetDirectoryName(path));

            var opts = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = BuildOptions.None,
            };
            BuildReport report;
            try { report = BuildPipeline.BuildPlayer(opts); }
            finally
            {
                ResetAndroidSigning();
                AssetDatabase.SaveAssets();
            }
            var sum = report.summary;
            Debug.Log($"[ToDoRun] Build {target}: {sum.result}, {sum.totalSize / 1024 / 1024} MB, {sum.totalErrors} errors -> {path}");
            if (Application.isBatchMode) EditorApplication.Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
