using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Round 13: in-app updater (Gilson's request). Checks the public GitHub
/// releases of the repo, compares with the installed build (stamped into
/// Application.version by NexusBuildScript as 0.1.&lt;run_number&gt;) and,
/// when a newer build exists, offers INSTALAR: on iOS it opens Junior IPAS
/// (junioripas://, Nexus source preloaded; fallback direct IPA), on Android the APK link.
/// No signing/login/Firebase/bundle changes; read-only public API.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusUpdater : MonoBehaviour
{
    private const string ReleasesApi =
        "https://api.github.com/repos/juniorconstantino720-dotcom/nexus-strike/releases?per_page=20";
    private const string DownloadBase =
        "https://github.com/juniorconstantino720-dotcom/nexus-strike/releases/download/";
    private const string PendingKey = "NEXUS_UPDATE_PENDING_BUILD";
    // AltSource feed (Junior IPAS): updated by whichever pipeline
    // (GitHub Actions or Codemagic) published the newest IPA.
    private const string SourceUrl =
        "https://juniorconstantino720-dotcom.github.io/nexus-strike/source.json";

    private enum State { Idle, Checking, UpToDate, UpdateAvailable, Error }

    public static NexusUpdater Instance { get; private set; }

    private State state = State.Idle;
    private int latestBuild;
    private string latestDownloadUrl;
    private string status = "";
    private bool panelOpen;
    private bool autoChecked;
    private GUIStyle buttonStyle;
    private GUIStyle installStyle;
    private GUIStyle smallStyle;

    private static string PlatformPrefix
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return "android";
#else
            return "ios";
#endif
        }
    }

    private static string AssetName
    {
        get { return PlatformPrefix == "android" ? "NEXUS-STRIKE.apk" : "NEXUS-STRIKE.ipa"; }
    }

    /// <summary>Build number stamped at CI time (0 = unknown/old build).</summary>
    public static int InstalledBuild
    {
        get
        {
            string version = Application.version;
            if (string.IsNullOrEmpty(version))
                return 0;
            string[] parts = version.Split('.');
            int build;
            if (parts.Length >= 3 && int.TryParse(parts[parts.Length - 1], out build))
                return build;
            return 0;
        }
    }

    private string LatestUrl
    {
        get
        {
            if (!string.IsNullOrEmpty(latestDownloadUrl))
                return latestDownloadUrl;
            return DownloadBase + PlatformPrefix + "-build-" + latestBuild + "/" + AssetName;
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        StartCoroutine(AutoCheck());
    }

    /// <summary>Round 298: abre o painel a partir da barra do lobby. O
    /// botao flutuante so aparece quando ha update (limpa lobby/config).</summary>
    public static void OpenPanel()
    {
        if (Instance == null)
            return;
        Instance.panelOpen = true;
        Instance.StartCoroutine(Instance.Check(true));
    }

    /// <summary>Settings section (Configuracoes &gt; ATUALIZAR), drawn by the
    /// lobby settings screens. Same check/install flow as the lobby panel.</summary>
    public static void DrawSettingsRow(Rect rect, GUIStyle buttonStyle)
    {
        NexusUpdater updater = Instance;
        int installed = InstalledBuild;
        string info = "ATUALIZAR  /  build instalada: " +
            (installed > 0 ? installed.ToString() : Application.version);
        if (updater != null && !string.IsNullOrEmpty(updater.status))
            info += "  -  " + updater.status;
        if (info.Length > 92)
            info = info.Substring(0, 92);
        float buttonW = Mathf.Clamp(rect.width * 0.34f, 170f, 320f);
        int fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.34f), 13, 24);
        GUI.Label(new Rect(rect.x, rect.y, rect.width - buttonW - 8f, rect.height),
            info, NexusVisualTheme.Label(fontSize, NexusVisualTheme.Text));
        if (updater == null)
            return;
        if (updater.state == State.UpdateAvailable)
        {
            if (GUI.Button(new Rect(rect.xMax - buttonW, rect.y, buttonW, rect.height),
                    "INSTALAR BUILD " + updater.latestBuild, buttonStyle))
                updater.Install(PlatformPrefix == "android" ? "download" : "junioripas");
        }
        else if (GUI.Button(new Rect(rect.xMax - buttonW, rect.y, buttonW, rect.height),
                updater.state == State.Checking ? "VERIFICANDO..." : "VERIFICAR ATUALIZACAO",
                buttonStyle))
        {
            updater.StartCoroutine(updater.Check(true));
        }
    }

    private static string PlatformNote
    {
        get
        {
            return PlatformPrefix == "android"
                ? "Android: baixa o APK e confirma a instalacao no sistema."
                : "iPhone: Atualizar com Junior IPAS (fonte Nexus ja pre-carregada).";
        }
    }

    private IEnumerator AutoCheck()
    {
        yield return new WaitForSeconds(3f);
        if (!autoChecked)
        {
            autoChecked = true;
            yield return Check(false);
        }
    }

    private IEnumerator Check(bool manual)
    {
        if (state == State.Checking)
            yield break;
        state = State.Checking;
        status = "Verificando atualizacoes...";
        if (manual)
            panelOpen = true;

        using (UnityWebRequest request = UnityWebRequest.Get(ReleasesApi))
        {
            request.timeout = 15;
            request.SetRequestHeader("User-Agent", "NexusStrike-Updater");
            request.SetRequestHeader("Accept", "application/vnd.github+json");
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                state = State.Error;
                status = "Sem conexao com o servidor de atualizacoes.";
                yield break;
            }

            string json = request.downloadHandler.text ?? "";
            int found = 0;
            MatchCollection matches = Regex.Matches(json,
                "\"tag_name\"\\s*:\\s*\"" + PlatformPrefix + "-build-(\\d+)\"");
            foreach (Match match in matches)
            {
                int number;
                if (int.TryParse(match.Groups[1].Value, out number) && number > found)
                    found = number;
            }

            latestDownloadUrl = null;
            if (PlatformPrefix == "ios")
            {
                // Second source: the Junior IPAS AltSource feed. Codemagic
                // builds publish there too, so take the newest of both.
                using (UnityWebRequest sourceRequest = UnityWebRequest.Get(SourceUrl))
                {
                    sourceRequest.timeout = 15;
                    sourceRequest.SetRequestHeader("User-Agent", "NexusStrike-Updater");
                    yield return sourceRequest.SendWebRequest();
                    if (sourceRequest.result == UnityWebRequest.Result.Success)
                    {
                        string sourceJson = sourceRequest.downloadHandler.text ?? "";
                        Match buildMatch = Regex.Match(sourceJson,
                            "\"buildVersion\"\\s*:\\s*\"(\\d+)\"");
                        Match urlMatch = Regex.Match(sourceJson,
                            "\"downloadURL\"\\s*:\\s*\"([^\"]+)\"");
                        int sourceBuild;
                        if (buildMatch.Success && urlMatch.Success &&
                            int.TryParse(buildMatch.Groups[1].Value, out sourceBuild) &&
                            sourceBuild > found)
                        {
                            found = sourceBuild;
                            latestDownloadUrl = urlMatch.Groups[1].Value;
                        }
                    }
                }
            }

            if (found <= 0)
            {
                state = State.Error;
                status = "Nenhuma build encontrada no servidor.";
                yield break;
            }

            latestBuild = found;
            int installed = InstalledBuild;
            int pending = PlayerPrefs.GetInt(PendingKey, 0);

            if (installed > 0 && latestBuild <= installed)
            {
                state = State.UpToDate;
                status = "Voce ja esta na build mais nova (" + installed + ").";
                PlayerPrefs.DeleteKey(PendingKey);
            }
            else if (installed == 0 && pending == latestBuild && !manual)
            {
                // Old build without version stamp: the user already tapped
                // INSTALAR for this build; do not nag again automatically.
                // Manual check still shows the install button.
                state = State.UpToDate;
                status = "Build " + latestBuild + " ja solicitada para instalacao.";
            }
            else
            {
                state = State.UpdateAvailable;
                status = installed > 0
                    ? "Nova versao disponivel: build " + latestBuild +
                      " (instalada: " + installed + ")."
                    : "Nova versao disponivel: build " + latestBuild + ".";
                panelOpen = true;
            }
        }
    }

    private void Install(string scheme)
    {
        PlayerPrefs.SetInt(PendingKey, latestBuild);
        PlayerPrefs.Save();
        string url = LatestUrl;
        if (PlatformPrefix == "android")
        {
            Application.OpenURL(url);
            return;
        }
        if (scheme == "download")
        {
            Application.OpenURL(url);
            return;
        }
        // Junior IPAS: open our AltSource (already preloaded in the app):
        // it declares the real bundleIdentifier com.nexusstrike.game, so
        // the update installs over this build with the correct identity.
        Application.OpenURL(scheme + "://source?url=" +
            UnityWebRequest.EscapeURL(SourceUrl));
    }

    private void EnsureStyles()
    {
        if (buttonStyle != null)
            return;
        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        buttonStyle.normal.textColor = Color.white;
        installStyle = new GUIStyle(buttonStyle) { fontSize = 18 };
        smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true
        };
        smallStyle.normal.textColor = Color.white;
    }

    private void OnGUI()
    {
        NexusLobbyUI lobby = NexusLobbyUI.Instance;
        if (lobby == null || !lobby.IsVisible)
            return;

        EnsureStyles();
        GUI.depth = -20;
        float w = Screen.width;
        float h = Screen.height;
        float btnW = Mathf.Clamp(w * 0.20f, 150f, 230f);
        float btnH = 44f;
        float x = Mathf.Max(10f, w * 0.015f);
        float y = h - btnH - Mathf.Clamp(h * 0.16f, 76f, 120f);

        // Round 298: sem update disponivel, nada flutuando sobre o lobby
        // nem sobre as configuracoes (o acesso fica na barra do lobby e
        // na linha ATUALIZAR das configuracoes).
        if (state != State.UpdateAvailable && !panelOpen)
            return;
        string label = "ATUALIZAR (!)";
        if (GUI.Button(new Rect(x, y, btnW, btnH), label, buttonStyle))
        {
            panelOpen = true;
            StartCoroutine(Check(true));
        }

        if (!panelOpen)
            return;

        float panelW = Mathf.Clamp(w * 0.52f, 300f, 560f);
        float panelH = state == State.UpdateAvailable ? 168f : 118f;
        Rect panel = new Rect(x, Mathf.Max(12f, y - panelH - 8f), panelW, panelH);
        NexusVisualTheme.DrawAngularPanel(panel, NexusVisualTheme.Panel,
            NexusVisualTheme.Cyan, 10f);

        GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, panel.width - 58f, 24f),
            "ATUALIZACAO DO JOGO",
            NexusVisualTheme.Label(15, NexusVisualTheme.Text));
        if (GUI.Button(new Rect(panel.xMax - 44f, panel.y + 6f, 34f, 30f), "X", buttonStyle))
            panelOpen = false;

        GUI.Label(new Rect(panel.x + 14f, panel.y + 38f, panel.width - 28f, 40f),
            status + "\n" + PlatformNote, smallStyle);

        if (state == State.UpdateAvailable)
        {
            float rowY = panel.yMax - 56f;
            if (PlatformPrefix == "android")
            {
                if (GUI.Button(new Rect(panel.x + 14f, rowY, panel.width - 28f, 44f),
                        "INSTALAR BUILD " + latestBuild, installStyle))
                    Install("download");
            }
            else
            {
                float mainW = (panel.width - 36f) * 0.68f;
                float sideW = panel.width - 36f - mainW;
                if (GUI.Button(new Rect(panel.x + 14f, rowY, mainW, 44f),
                        "Atualizar com Junior IPAS", installStyle))
                    Install("junioripas");
                if (GUI.Button(new Rect(panel.x + 22f + mainW, rowY, sideW, 44f),
                        "Baixar IPA", buttonStyle))
                    Install("download");
            }
        }
        else if (state != State.Checking)
        {
            if (GUI.Button(new Rect(panel.x + 14f, panel.yMax - 52f, 200f, 40f),
                    "VERIFICAR DE NOVO", buttonStyle))
                StartCoroutine(Check(true));
        }
    }
}
