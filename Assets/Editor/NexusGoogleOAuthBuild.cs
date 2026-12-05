#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

public static class NexusGoogleOAuthBuild
{
    private const string IosClientId = "290674167782-ov57gdpgq7lh54ne870vt72d0og3rflp.apps.googleusercontent.com";
    private const string ServerClientId = "290674167782-cf91tvq6ljhk1kk87r8dp4ik96un5lv1.apps.googleusercontent.com";
    private const string ReversedClientId = "com.googleusercontent.apps.290674167782-ov57gdpgq7lh54ne870vt72d0og3rflp";
    private const string GoogleSignInPackageUrl = "https://github.com/google/GoogleSignIn-iOS";
    private const string GoogleSignInPackageVersion = "9.2.0";
    private const string MinimumIosVersion = "16.0";

    [PostProcessBuild(850)]
    public static void ConfigureGoogleOAuth(BuildTarget target, string buildPath)
    {
        if (target != BuildTarget.iOS)
            return;

#if UNITY_IOS
        string plistPath = Path.Combine(buildPath, "Info.plist");
        if (!File.Exists(plistPath))
            throw new FileNotFoundException("[NEXUS STRIKE] Google OAuth: Info.plist was not found in the iOS build.", plistPath);

        PlistDocument plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        PlistElementDict root = plist.root;

        root.SetString("GIDClientID", IosClientId);
        root.SetString("GIDServerClientID", ServerClientId);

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

        string frameworkTarget = project.GetUnityFrameworkTargetGuid();
        string mainTarget = project.GetUnityMainTargetGuid();

        // GoogleSignIn is linked into UnityFramework because the native bridge is a Unity iOS plugin.
        string packageGuid = project.AddRemotePackageReferenceAtVersion(
            GoogleSignInPackageUrl, GoogleSignInPackageVersion);
        project.AddRemotePackageFrameworkToProject(frameworkTarget, "GoogleSignIn", packageGuid, false);

        // GoogleSignIn 9.2.0 requires iOS 15+. Keep both app and framework aligned
        // with the cloud workflow's iOS 16.0 deployment target.
        project.SetBuildProperty(mainTarget, "IPHONEOS_DEPLOYMENT_TARGET", MinimumIosVersion);
        project.SetBuildProperty(frameworkTarget, "IPHONEOS_DEPLOYMENT_TARGET", MinimumIosVersion);
        project.WriteToFile(projectPath);

        UnityEngine.Debug.Log("[NEXUS STRIKE] GoogleSignIn package linked with iOS and Web OAuth client IDs; deployment target " + MinimumIosVersion + ".");
#else
        UnityEngine.Debug.LogWarning("[NEXUS STRIKE] Google OAuth post-process skipped: iOS Build Support is not installed in this editor.");
#endif
    }
}
#endif
