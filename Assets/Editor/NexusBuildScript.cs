#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Called by GameCI/Codemagic to generate the Xcode project from the Unity project.
/// GameCI validates the iOS output directly inside build/iOS.
/// </summary>
public static class NexusBuildScript
{
    private const string Scene = "Assets/Scenes/SampleScene.unity";
    private const string Output = "build/iOS";

    public static void BuildIos()
    {
        NexusBundleIdentifier.EnforceIdentifiers();

        if (!File.Exists(Scene))
            throw new Exception("NEXUS STRIKE: scene not found: " + Scene);

        if (Directory.Exists(Output))
            Directory.Delete(Output, true);
        Directory.CreateDirectory(Output);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = Output,
            target = BuildTarget.iOS,
            options = BuildOptions.StrictMode
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("NEXUS STRIKE: iOS build failed: " + report.summary.result);

        // Keep the build strict, but do not block on known non-fatal Unity/toolchain
        // warnings that do not affect the generated iOS player or Xcode project.
        // All other BuildReport warnings remain blockers.
        int blockingWarningCount = 0;
        int knownNonBlockingWarningCount = 0;
        foreach (var step in report.steps)
        {
            foreach (var message in step.messages)
            {
                if (message.type != LogType.Warning)
                    continue;

                string content = message.content ?? "";
                bool knownNonBlocking =
                    content.StartsWith("Pre-baked collision is disabled on ", StringComparison.Ordinal) ||
                    content.Contains("warning UAC0005:") ||
                    content.Contains("warning CS0618:") ||
                    content.Contains("warning CS0414:") ||
                    content.StartsWith(
                        "Exception occurred attempting to connect to Unity services. Native symbols will not be uploaded for this build.",
                        StringComparison.Ordinal);

                if (knownNonBlocking)
                {
                    knownNonBlockingWarningCount++;
                    Debug.LogWarning(
                        "[NEXUS STRIKE] Known non-blocking warning in step '" +
                        step.name + "': " + content);
                    continue;
                }

                blockingWarningCount++;
                Debug.LogError(
                    "[NEXUS STRIKE] Build warning blocked in step '" +
                    step.name + "': " + content);
            }
        }

        Debug.Log(
            "[NEXUS STRIKE] BuildReport warnings: " +
            knownNonBlockingWarningCount + " known non-blocking; " +
            blockingWarningCount + " blocking.");

        if (blockingWarningCount > 0)
            throw new Exception(
                "NEXUS STRIKE: build stopped because the BuildReport contains " +
                blockingWarningCount + " unapproved warning(s).");

        string project = Path.Combine(Output, "Unity-iPhone.xcodeproj");
        if (!Directory.Exists(project))
            throw new Exception("NEXUS STRIKE: Xcode project was not generated at " + project);

        // GameCI CLI validates custom build methods using this exact success marker.
        // Emit it only after Unity reports success and the Xcode project exists.
        Debug.Log("Build succeeded!");

        Debug.Log("[NEXUS STRIKE] Xcode project generated at " + Output);
    }

    // Android: mesmo jogo/código do iOS, gera APK instalável (debug signing
    // enquanto não houver keystore de release). Chamado pelo android-apk.yml.
    public static void BuildAndroid()
    {
        NexusBundleIdentifier.EnforceIdentifiers();

        if (!File.Exists(Scene))
            throw new Exception("NEXUS STRIKE: scene not found: " + Scene);

        // APK (não AAB), ARM64 + IL2CPP (já é o padrão do ProjectSettings:
        // AndroidTargetArchitectures=2, scriptingBackend Android=1).
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        PlayerSettings.SetScriptingBackend(
            UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        // Sem keystore de release: debug signing do Unity (instalável p/ teste).
        PlayerSettings.Android.useCustomKeystore = false;

        // versionCode único por build do CI, se disponível.
        string runNumber = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        if (int.TryParse(runNumber, out int versionCode) && versionCode > 0)
            PlayerSettings.Android.bundleVersionCode = versionCode;

        const string apkOutput = "build/Android/NEXUS-STRIKE.apk";
        Directory.CreateDirectory("build/Android");
        if (File.Exists(apkOutput))
            File.Delete(apkOutput);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = apkOutput,
            target = BuildTarget.Android,
            options = BuildOptions.StrictMode
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("NEXUS STRIKE: Android build failed: " + report.summary.result);

        if (!File.Exists(apkOutput))
            throw new Exception("NEXUS STRIKE: APK was not generated at " + apkOutput);

        // GameCI CLI valida build methods customizados por este marcador.
        Debug.Log("Build succeeded!");
        Debug.Log("[NEXUS STRIKE] APK generated at " + apkOutput);
    }
}
#endif
