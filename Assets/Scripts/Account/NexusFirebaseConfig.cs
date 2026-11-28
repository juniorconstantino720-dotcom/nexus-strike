using UnityEngine;

/// <summary>
/// Firebase public config. The Web API key is injected temporarily by MacLess Builder
/// during the Unity iOS export and the original JSON is restored immediately afterward.
/// </summary>
public static class NexusFirebaseConfig
{
    public const string DefaultProjectId = "nexus-strike-e818e";

    private static bool loaded;
    private static string apiKey = "";
    private static string projectId = DefaultProjectId;

    [System.Serializable]
    private class Config
    {
        public string apiKey;
        public string projectId;
    }

    public static string ApiKey
    {
        get { Load(); return apiKey; }
    }

    public static string ProjectId
    {
        get { Load(); return projectId; }
    }

    private static void Load()
    {
        if (loaded) return;
        loaded = true;

        TextAsset asset = Resources.Load<TextAsset>("NexusFirebaseConfig");
        if (asset == null) return;

        Config config = JsonUtility.FromJson<Config>(asset.text);
        if (config == null) return;

        apiKey = string.IsNullOrEmpty(config.apiKey) ? "" : config.apiKey.Trim();
        projectId = string.IsNullOrEmpty(config.projectId) ? DefaultProjectId : config.projectId.Trim();
    }
}
