#if UNITY_EDITOR
using System;
using System.Threading.Tasks;
using MCPForUnity.Editor.Services;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class NexusEditorRecovery
{
    private static bool attempted;

    static NexusEditorRecovery()
    {
        // Keep the local HTTP bridge enabled across later Unity domain reloads.
        EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
        EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
        EditorApplication.update += WaitForEditorReady;
    }

    private static void WaitForEditorReady()
    {
        if (attempted || Application.isBatchMode ||
            EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        attempted = true;
        EditorApplication.update -= WaitForEditorReady;
        _ = ReconnectAsync();
    }

    private static async Task ReconnectAsync()
    {
        try
        {
            // Recreate the stale client left by the previous domain reload.
            await MCPServiceLocator.Bridge.StopAsync();
            await Task.Delay(500);
            bool connected = await MCPServiceLocator.Bridge.StartAsync();
            Debug.Log("[NEXUS STRIKE] Unity MCP bridge reconnect: " +
                      (connected ? "connected" : "not connected"));
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[NEXUS STRIKE] Unity MCP bridge reconnect failed: " + ex.Message);
        }
    }
}
#endif
