using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorTools.MacLessBuilder
{
    internal sealed class NexusFirebaseConfigWindow : EditorWindow
    {
        private const string CredentialTarget = "NexusStrike/FirebaseApiKey";
        private string _apiKey = string.Empty;
        private string _status = string.Empty;

        [MenuItem("Tools/MacLess Builder/Firebase API Key")]
        private static void Open()
        {
            GetWindow<NexusFirebaseConfigWindow>("Firebase API Key");
        }

        private void OnEnable()
        {
            _apiKey = CredentialStore.Read(CredentialTarget) ?? string.Empty;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("NEXUS STRIKE — Firebase", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Paste the Firebase Web API key for project nexus-strike-e818e. " +
                "It is saved in Windows Credential Manager, not in the project files. " +
                "MacLess Builder injects it only while exporting the iOS build, then restores the original JSON.",
                MessageType.Info);

            _apiKey = EditorGUILayout.PasswordField("Firebase Web API Key", _apiKey);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save key"))
                {
                    if (string.IsNullOrWhiteSpace(_apiKey) || !_apiKey.Trim().StartsWith("AIza", StringComparison.Ordinal))
                    {
                        _status = "The value does not look like a Google API key (expected prefix AIza).";
                    }
                    else
                    {
                        CredentialStore.Write(CredentialTarget, "NEXUS STRIKE Firebase", _apiKey.Trim());
                        _apiKey = _apiKey.Trim();
                        _status = "Key saved securely. The next MacLess iOS export will include it.";
                    }
                }

                if (GUILayout.Button("Forget key"))
                {
                    CredentialStore.Delete(CredentialTarget);
                    _apiKey = string.Empty;
                    _status = "Saved key removed.";
                }
            }

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, MessageType.None);
        }
    }

    public static class NexusFirebaseBuildConfig
    {
        private const string CredentialTarget = "NexusStrike/FirebaseApiKey";
        private const string ConfigRelativePath = "Assets/Resources/NexusFirebaseConfig.json";

        private static string _originalJson;
        private static bool _configWasModified;

        [Serializable]
        private sealed class FirebaseConfig
        {
            public string apiKey;
            public string projectId;
        }

        public static void PrepareForIosBuild()
        {
            string apiKey = CredentialStore.Read(CredentialTarget);
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new UnityEditor.Build.BuildFailedException(
                    "Firebase API key is not configured. Open Tools > MacLess Builder > Firebase API Key, " +
                    "paste the Firebase Web API key for nexus-strike-e818e, and save it before building.");
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string configPath = Path.Combine(projectRoot, ConfigRelativePath);
            if (!File.Exists(configPath))
                throw new FileNotFoundException("Firebase configuration JSON was not found.", configPath);

            _originalJson = File.ReadAllText(configPath);
            FirebaseConfig config = JsonUtility.FromJson<FirebaseConfig>(_originalJson);
            if (config == null)
                throw new UnityEditor.Build.BuildFailedException("Firebase configuration JSON is invalid.");

            config.apiKey = apiKey.Trim();
            if (string.IsNullOrWhiteSpace(config.projectId))
                config.projectId = "nexus-strike-e818e";

            File.WriteAllText(configPath, JsonUtility.ToJson(config, true));
            AssetDatabase.ImportAsset(ConfigRelativePath, ImportAssetOptions.ForceUpdate);
            _configWasModified = true;

            Debug.Log("[NEXUS STRIKE] Firebase API key injected for this iOS export.");
        }

        public static void RestoreAfterIosBuild()
        {
            if (!_configWasModified)
                return;

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string configPath = Path.Combine(projectRoot, ConfigRelativePath);
            try
            {
                File.WriteAllText(configPath, _originalJson ?? string.Empty);
                AssetDatabase.ImportAsset(ConfigRelativePath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[NEXUS STRIKE] Original Firebase JSON restored after iOS export.");
            }
            finally
            {
                _originalJson = null;
                _configWasModified = false;
            }
        }
    }
}
