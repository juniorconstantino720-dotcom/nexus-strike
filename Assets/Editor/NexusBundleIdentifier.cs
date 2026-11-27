#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public static class NexusBundleIdentifier
{
    public const string BundleId = "com.nexusstrike.game";

    static NexusBundleIdentifier()
    {
        EnforceIdentifiers();
    }

    [MenuItem("NEXUS STRIKE/Enforce App Bundle IDs")]
    public static void EnforceIdentifiers()
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleId);
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BundleId);
        Debug.Log("[NEXUS STRIKE] iOS and Android application identifier set to " + BundleId);
    }
}

public sealed class NexusBundleIdentifierBuildGuard : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        NexusBundleIdentifier.EnforceIdentifiers();
        string actual = PlayerSettings.GetApplicationIdentifier(
            report.summary.platformGroup);
        if (actual != NexusBundleIdentifier.BundleId)
            throw new BuildFailedException(
                "NEXUS STRIKE bundle ID mismatch. Expected " +
                NexusBundleIdentifier.BundleId + ", got " + actual);
    }
}
#endif
