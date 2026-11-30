#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;

/// <summary>
/// Adds the iOS local-network usage description needed when the iPhone joins
/// a NEXUS STRIKE deathmatch server on the same Wi-Fi network.
/// </summary>
public static class NexusIOSNetworkBuild
{
    private const string UsageKey = "NSLocalNetworkUsageDescription";
    private const string UsageText = "NEXUS STRIKE usa a rede local para partidas online com outros jogadores.";

    [PostProcessBuild(1000)]
    public static void OnPostprocessBuild(BuildTarget target, string buildPath)
    {
        if (target != BuildTarget.iOS)
            return;

        string plistPath = Path.Combine(buildPath, "Info.plist");
        if (!File.Exists(plistPath))
            return;

        string plist = File.ReadAllText(plistPath);
        if (plist.Contains(UsageKey))
            return;

        string entry = "\t<key>" + UsageKey + "</key>\n\t<string>" + UsageText + "</string>\n";
        int close = plist.LastIndexOf("</dict>", System.StringComparison.Ordinal);
        if (close < 0)
            return;

        plist = plist.Insert(close, entry);
        File.WriteAllText(plistPath, plist);
        UnityEngine.Debug.Log("[NEXUS STRIKE] Info.plist: permissao de rede local adicionada.");
    }
}
#endif
