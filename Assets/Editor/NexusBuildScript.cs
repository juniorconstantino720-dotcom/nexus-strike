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

        // Treat every warning recorded by the Unity build report as a blocker.
        // This keeps non-fatal build warnings from silently reaching the IPA.
        int warningCount = 0;
        foreach (var step in report.steps)
        {
            foreach (var message in step.messages)
            {
                if (message.type == LogType.Warning)
                {
                    warningCount++;
                    Debug.LogError(
                        "[NEXUS STRIKE] Build warning blocked in step '" +
                        step.name + "': " + message.content);
                }
            }
        }

        if (warningCount > 0)
            throw new Exception(
                "NEXUS STRIKE: build stopped because the BuildReport contains " +
                warningCount + " warning(s). Treat warnings as errors.");

        string project = Path.Combine(Output, "Unity-iPhone.xcodeproj");
        if (!Directory.Exists(project))
            throw new Exception("NEXUS STRIKE: Xcode project was not generated at " + project);

        // GameCI CLI validates custom build methods using this exact success marker.
        // Emit it only after Unity reports success and the Xcode project exists.
        Debug.Log("Build succeeded!");

        Debug.Log("[NEXUS STRIKE] Xcode project generated at " + Output);
    }
}
#endif
