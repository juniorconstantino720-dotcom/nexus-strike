using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Google Sign-In bridge for iOS. The iOS OAuth client identifies the app,
/// while the Web OAuth client is the server audience used by Firebase Auth.
/// </summary>
public static class NexusGoogleOAuth
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void NexusGoogleOAuthStart();
    [DllImport("__Internal")] private static extern IntPtr NexusGoogleOAuthGetResult();
    [DllImport("__Internal")] private static extern void NexusGoogleOAuthClearResult();
    [DllImport("__Internal")] private static extern void NexusGoogleOAuthCancel();
    [DllImport("__Internal")] private static extern void NexusGoogleOAuthSignOut();
#endif

    public static async Task<string> GetIdToken()
    {
#if UNITY_IOS && !UNITY_EDITOR
        NexusGoogleOAuthClearResult();
        NexusGoogleOAuthStart();

        float deadline = Time.realtimeSinceStartup + 180f;
        while (Time.realtimeSinceStartup < deadline)
        {
            IntPtr resultPointer = NexusGoogleOAuthGetResult();
            if (resultPointer != IntPtr.Zero)
            {
                string nativeResult = Marshal.PtrToStringAnsi(resultPointer);
                NexusGoogleOAuthClearResult();

                if (string.IsNullOrEmpty(nativeResult))
                    continue;

                if (nativeResult.StartsWith("ERROR:", StringComparison.Ordinal))
                    return nativeResult.Substring(6);

                return nativeResult;
            }

            await Task.Delay(50);
        }

        NexusGoogleOAuthCancel();
        return "O login Google expirou. Tente novamente.";
#else
        await Task.Yield();
        return "O login Google estará disponível na build iOS.";
#endif
    }

    public static void SignOut()
    {
#if UNITY_IOS && !UNITY_EDITOR
        NexusGoogleOAuthSignOut();
#endif
    }
}
