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

    // Round 13: stamp the CI run number into the player version
    // (0.1.<run>) so the in-app updater can compare the installed build
    // with the latest GitHub release. Bundle ID/signing untouched.
    private static void StampCiVersion()
    {
        string runNumber = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        int run;
        if (int.TryParse(runNumber, out run) && run > 0)
        {
            PlayerSettings.bundleVersion = "0.1." + run;
            PlayerSettings.iOS.buildNumber = run.ToString();
            PlayerSettings.Android.bundleVersionCode = run;
        }
    }

    public static void BuildIos()
    {
        NexusBundleIdentifier.EnforceIdentifiers();
        StampCiVersion();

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
                    // 352: cache frio recompila as camadas congeladas
                    // (return no topo = CS0162) e o check de tipo
                    // morto (CS0184); nao afetam o player. Sem isto
                    // a build so passava com cache quente.
                    content.Contains("warning CS0162:") ||
                    content.Contains("warning CS0184:") ||
                    content.StartsWith(
                        "Access token is empty. Native symbols will not be uploaded for this build.",
                        StringComparison.Ordinal) ||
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
        StampCiVersion();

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
