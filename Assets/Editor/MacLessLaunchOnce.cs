using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

[InitializeOnLoad]
internal static class MacLessLaunchOnce
{
    private const string Key = "NexusStrike.MacLessLaunchOnce.Pending";
    private static string StatusPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "MacLessLaunchStatus.txt");

    static MacLessLaunchOnce()
    {
        EditorApplication.delayCall += Run;
    }

    private static void Run()
    {
        try
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
                throw new Exception("iOS Build Support is not available to this Unity Editor.");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            {
                SessionState.SetBool(Key, true);
                File.WriteAllText(StatusPath, "SWITCHING_FROM=" + EditorUserBuildSettings.activeBuildTarget);
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS))
                    throw new Exception("Unity rejected the switch to iOS.");
                EditorApplication.delayCall += Run;
                return;
            }

            SessionState.SetBool(Key, false);
            bool opened = EditorApplication.ExecuteMenuItem("Tools/MacLess Builder");
            File.WriteAllText(StatusPath, "TARGET=" + EditorUserBuildSettings.activeBuildTarget + "\nWINDOW_OPEN=" + opened);
            Debug.Log("[MacLess launch] Target=" + EditorUserBuildSettings.activeBuildTarget + "; window menu executed=" + opened);
        }
        catch (Exception ex)
        {
            File.WriteAllText(StatusPath, "ERROR=" + ex);
            Debug.LogError("[MacLess launch] " + ex);
        }
    }
}
