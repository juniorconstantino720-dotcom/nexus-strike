using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Secure token storage. On iOS it uses the real Keychain (via the native plugin in
/// Assets/Plugins/iOS/NexusKeychain.mm). On other platforms it falls back to PlayerPrefs
/// so the account flow can still be tested in the Editor.
/// </summary>
public static class NexusSecureStore
{
    private const string Prefix = "nexus.auth.";

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void NexusKeychainSet(string key, string value);
    [DllImport("__Internal")] private static extern string NexusKeychainGet(string key);
    [DllImport("__Internal")] private static extern void NexusKeychainDelete(string key);
#endif

    public static void Set(string key, string value)
    {
#if UNITY_IOS && !UNITY_EDITOR
        NexusKeychainSet(key, value);
#else
        PlayerPrefs.SetString(Prefix + key, value);
        PlayerPrefs.Save();
#endif
    }

    public static string Get(string key)
    {
#if UNITY_IOS && !UNITY_EDITOR
        return NexusKeychainGet(key) ?? "";
#else
        return PlayerPrefs.GetString(Prefix + key, "");
#endif
    }

    public static void Delete(string key)
    {
#if UNITY_IOS && !UNITY_EDITOR
        NexusKeychainDelete(key);
#else
        PlayerPrefs.DeleteKey(Prefix + key);
        PlayerPrefs.Save();
#endif
    }
}
