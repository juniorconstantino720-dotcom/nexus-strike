#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

public static class NexusGoogleOAuthBuild
{
    private const string ReversedClientId = "com.googleusercontent.apps.290674167782-ov57gdpgq7lh54ne870vt72d0og3rflp";

    [PostProcessBuild(850)]
    public static void ConfigureGoogleOAuth(BuildTarget target, string buildPath)
    {
        if (target != BuildTarget.iOS)
            return;

        string plistPath = Path.Combine(buildPath, "Info.plist");
        if (!File.Exists(plistPath))
        {
            UnityEngine.Debug.LogError("[NEXUS STRIKE] Google OAuth: Info.plist was not found in the iOS build.");
            return;
        }

        PlistDocument plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        PlistElementDict root = plist.root;

        PlistElementArray urlTypes;
        if (root.values.ContainsKey("CFBundleURLTypes"))
            urlTypes = root["CFBundleURLTypes"].AsArray();
        else
            urlTypes = root.CreateArray("CFBundleURLTypes");

        bool alreadyRegistered = false;
        foreach (PlistElement item in urlTypes.values)
        {
            PlistElementDict dict = item.AsDict();
            if (dict == null || !dict.values.ContainsKey("CFBundleURLSchemes"))
                continue;

            foreach (PlistElement scheme in dict["CFBundleURLSchemes"].AsArray().values)
            {
                if (scheme.AsString() == ReversedClientId)
                {
                    alreadyRegistered = true;
                    break;
                }
            }

            if (alreadyRegistered)
                break;
        }

        if (!alreadyRegistered)
        {
            PlistElementDict googleUrlType = urlTypes.AddDict();
            googleUrlType.SetString("CFBundleURLName", "NEXUS STRIKE Google Sign-In");
            PlistElementArray schemes = googleUrlType.CreateArray("CFBundleURLSchemes");
            schemes.AddString(ReversedClientId);
        }

        plist.WriteToFile(plistPath);

        string projectPath = PBXProject.GetPBXProjectPath(buildPath);
        PBXProject project = new PBXProject();
        project.ReadFromFile(projectPath);

        string mainTarget = project.GetUnityMainTargetGuid();
        string frameworkTarget = project.GetUnityFrameworkTargetGuid();
        project.SetBuildProperty(mainTarget, "IPHONEOS_DEPLOYMENT_TARGET", "13.0");
        project.SetBuildProperty(frameworkTarget, "IPHONEOS_DEPLOYMENT_TARGET", "13.0");
        project.AddFrameworkToProject(frameworkTarget, "AuthenticationServices.framework", false);
        project.WriteToFile(projectPath);

        UnityEngine.Debug.Log("[NEXUS STRIKE] Google OAuth callback scheme registered for iOS.");
    }
}
#endif
