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

            PlayerSettings.companyName = "ToDoRun";
            PlayerSettings.productName = "ToDoRun";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.todorun.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.todorun.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.todorun.game");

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
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            }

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

        [MenuItem("ToDoRun/Build/Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/ToDoRun.exe");

        [MenuItem("ToDoRun/Build/Android")]
        public static void BuildAndroid() => Build(BuildTarget.Android, "Builds/Android/ToDoRun.apk");

        [MenuItem("ToDoRun/Build/WebGL")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "Builds/WebGL");

        static void Build(BuildTarget target, string relPath)
        {
            Setup();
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
            var report = BuildPipeline.BuildPlayer(opts);
            var sum = report.summary;
            Debug.Log($"[ToDoRun] Build {target}: {sum.result}, {sum.totalSize / 1024 / 1024} MB, {sum.totalErrors} errors -> {path}");
            if (Application.isBatchMode) EditorApplication.Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
