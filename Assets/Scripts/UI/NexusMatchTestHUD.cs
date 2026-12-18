using UnityEngine;

/// <summary>
/// Lightweight in-game controls for validating the configured NEXUS STRIKE round.
/// This is a development HUD and can be removed when the production menu is connected.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusMatchTestHUD : MonoBehaviour
{
    [SerializeField] private NexusSquadRoundManager roundManager;
    [SerializeField] private NexusBotMatchSpawner botSpawner;
    private GUIStyle titleStyle;
    private GUIStyle statusStyle;

    private void Awake()
    {
        if (roundManager == null) roundManager = GetComponent<NexusSquadRoundManager>();
        if (botSpawner == null) botSpawner = GetComponent<NexusBotMatchSpawner>();
    }

    private void OnGUI()
    {
        // 332: HUD de teste congelado; HUD unico e o NexusStandoffHUD.
        return;
        if (roundManager == null || botSpawner == null) return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = Mathf.Max(18, Screen.height / 42);
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = Color.white;

            statusStyle = new GUIStyle(GUI.skin.label);
            statusStyle.fontSize = Mathf.Max(13, Screen.height / 60);
            statusStyle.normal.textColor = Color.white;
        }

        const float panelWidth = 270f;
        const float panelHeight = 154f;
        Rect panel = new Rect(18f, Screen.height - panelHeight - 18f, panelWidth, panelHeight);
        GUI.Box(panel, GUIContent.none);

        GUILayout.BeginArea(new Rect(panel.x + 12f, panel.y + 9f, panel.width - 24f, panel.height - 18f));
        GUILayout.Label("NEXUS STRIKE  |  TEST", titleStyle);
        GUILayout.Label(roundManager.IsRoundActive
            ? "ROUND ACTIVE  •  " + (roundManager.CurrentRoundIndex + 1)
            : "LOBBY  •  READY", statusStyle);
        GUILayout.Space(6f);

        GUI.enabled = !roundManager.IsRoundActive;
        if (GUILayout.Button("START ROUND", GUILayout.Height(34f)))
            roundManager.StartRound(roundManager.CurrentRoundIndex < 0 ? 0 : roundManager.CurrentRoundIndex);

        GUI.enabled = roundManager.IsRoundActive;
        if (GUILayout.Button("END MATCH", GUILayout.Height(30f)))
            roundManager.EndRound();

        GUI.enabled = true;
        GUILayout.Label("Bots configured: " + botSpawner.botCount + "  |  Squads: 4", statusStyle);
        GUILayout.EndArea();
    }
}