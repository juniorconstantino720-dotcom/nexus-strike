using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Injects the Firebase Web API key supplied by the build environment
/// into the Resources JSON before Unity packages the player.
/// Configure NEXUS_FIREBASE_API_KEY in the Unity Build Automation environment.
/// </summary>
public sealed class NexusFirebaseBuildConfig : IPreprocessBuildWithReport
{
    private const string ApiKeyEnvironmentVariable = "NEXUS_FIREBASE_API_KEY";
    private const string DefaultProjectId = "nexus-strike-e818e";
    private const string RelativeConfigPath = "Assets/Resources/NexusFirebaseConfig.json";

    [Serializable]
    private sealed class FirebaseConfig
    {
        public string apiKey;
        public string projectId;
    }

    // Run before other preprocessors so the updated Resources asset is included.
    public int callbackOrder { get { return -1000; } }

    public void OnPreprocessBuild(BuildReport report)
    {
        string apiKey = Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new BuildFailedException(
                "Firebase config missing: environment variable " +
                ApiKeyEnvironmentVariable +
                " was not provided to the Unity build process. Add it to the Unity Build Automation environment and run the build again.");
        }

        string configPath = Path.GetFullPath(RelativeConfigPath);
        if (!File.Exists(configPath))
            throw new BuildFailedException("Firebase config file not found: " + RelativeConfigPath);

        FirebaseConfig config;
        try
        {
            string existingJson = File.ReadAllText(configPath);
            config = JsonUtility.FromJson<FirebaseConfig>(existingJson);
        }
        catch (Exception exception)
        {
            throw new BuildFailedException("Could not read " + RelativeConfigPath + ": " + exception.Message);
        }

        if (config == null)
            config = new FirebaseConfig();

        config.apiKey = apiKey.Trim();
        if (string.IsNullOrWhiteSpace(config.projectId))
            config.projectId = DefaultProjectId;

        File.WriteAllText(configPath, JsonUtility.ToJson(config, true));
        AssetDatabase.ImportAsset(RelativeConfigPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Verify the value was written without printing the key to build logs.
        FirebaseConfig verified = JsonUtility.FromJson<FirebaseConfig>(File.ReadAllText(configPath));
        if (verified == null || string.IsNullOrWhiteSpace(verified.apiKey) ||
            verified.apiKey != apiKey.Trim() || verified.projectId != DefaultProjectId)
        {
            throw new BuildFailedException("Firebase config verification failed before build.");
        }

        Debug.Log("NEXUS STRIKE Firebase config injected and verified for project " + verified.projectId + ".");
    }
}
