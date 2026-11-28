using UnityEngine;

/// <summary>
/// Post-authentication lobby with profile, match selection, HUD layout editor and controls.
/// Gameplay remains paused until the player explicitly launches a mode.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusLobbyUI : MonoBehaviour
{
    private enum Tab { Play, Profile, Hud, Settings }
    private enum MatchMode { Deathmatch, Squad }

    public static NexusLobbyUI Instance { get; private set; }

    private NexusAccountService account;
    private Behaviour[] pausedBehaviours = new Behaviour[0];
    private Tab tab = Tab.Play;
    private MatchMode mode = MatchMode.Deathmatch;
    private bool visible = true;
    private float desktopSensitivity = 0.08f;
    private float touchSensitivity = 0.11f;
    private GUIStyle title;
    private GUIStyle section;
    private GUIStyle text;
    private GUIStyle muted;
    private GUIStyle button;
    private GUIStyle selectedButton;
    private GUIStyle tiny;
    private static Texture2D panelTexture;
    private static Texture2D backgroundTexture;
    private static Texture2D accentTexture;
    private static Texture2D cardTexture;
    private string notice = "";

    public bool IsVisible => visible;

    private void Awake()
    {
        Instance = this;
        account = NexusAccountService.Instance;
        desktopSensitivity = PlayerPrefs.GetFloat("NEXUS_MOUSE_SENS", 0.08f);
        touchSensitivity = PlayerPrefs.GetFloat("NEXUS_TOUCH_SENS", 0.11f);
        NexusMobileControls.SetLookSensitivity(touchSensitivity);
    }

    public void Initialize(Behaviour[] behaviours)
    {
        pausedBehaviours = behaviours ?? new Behaviour[0];
        visible = true;
        tab = Tab.Play;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private static Texture2D Texture(Color color)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    private void EnsureStyles()
    {
        if (title != null)
            return;

        if (backgroundTexture == null) backgroundTexture = Texture(new Color(0.012f, 0.024f, 0.032f, 0.96f));
        if (panelTexture == null) panelTexture = Texture(new Color(0.025f, 0.045f, 0.056f, 0.98f));
        if (cardTexture == null) cardTexture = Texture(new Color(0.045f, 0.072f, 0.083f, 0.98f));
        if (accentTexture == null) accentTexture = Texture(new Color(0.08f, 0.72f, 0.68f, 1f));

        title = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 28, 22, 38),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        title.normal.textColor = new Color(0.94f, 0.98f, 0.98f);

        section = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 42, 16, 23),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        section.normal.textColor = new Color(0.91f, 0.97f, 0.97f);

        text = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 66, 12, 17),
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft
        };
        text.normal.textColor = new Color(0.82f, 0.89f, 0.90f);

        muted = new GUIStyle(text);
        muted.fontSize = Mathf.Clamp(Screen.height / 78, 10, 14);
        muted.normal.textColor = new Color(0.53f, 0.67f, 0.70f);

        button = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.Clamp(Screen.height / 62, 12, 18),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        button.normal.textColor = Color.white;
        button.hover.textColor = Color.white;

        selectedButton = new GUIStyle(button);
        selectedButton.normal.background = accentTexture;
        selectedButton.hover.background = accentTexture;
        selectedButton.normal.textColor = new Color(0.012f, 0.04f, 0.045f);

        tiny = new GUIStyle(muted)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
    }

    private void OnGUI()
    {
        if (!visible)
            return;

        EnsureStyles();
        float w = Screen.width;
        float h = Screen.height;

        GUI.DrawTexture(new Rect(0f, 0f, w, h), backgroundTexture);
        Color previous = GUI.color;
        GUI.color = new Color(0.08f, 0.68f, 0.67f, 0.10f);
        GUI.DrawTexture(new Rect(0f, h * 0.14f, w, 2f), accentTexture);
        GUI.DrawTexture(new Rect(0f, h * 0.91f, w, 2f), accentTexture);
        GUI.color = previous;

        float margin = Mathf.Clamp(w * 0.035f, 12f, 28f);
        Rect shell = new Rect(margin, h * 0.025f, w - margin * 2f, h * 0.95f);
        GUI.color = Color.white;
        GUI.DrawTexture(shell, panelTexture);

        float pad = Mathf.Clamp(w * 0.045f, 16f, 34f);
        float contentX = shell.x + pad;
        float contentW = shell.width - pad * 2f;
        float headerH = Mathf.Max(72f, h * 0.095f);

        GUI.Label(new Rect(contentX, shell.y + 8f, contentW * 0.72f, headerH * 0.58f), "NEXUS STRIKE", title);
        GUI.Label(new Rect(contentX, shell.y + headerH * 0.59f, contentW * 0.75f, 22f),
            "CENTRAL DE OPERACOES  /  " + account.Username.ToUpperInvariant(), muted);

        string playerId = string.IsNullOrEmpty(account.ShortPlayerID) ? "ID PENDENTE" : account.ShortPlayerID;
        GUI.Label(new Rect(contentX + contentW * 0.68f, shell.y + 12f, contentW * 0.32f, 34f),
            playerId, tiny);

        float tabsY = shell.y + headerH + 8f;
        float tabH = Mathf.Clamp(h * 0.052f, 38f, 58f);
        float tabGap = 6f;
        float tabW = (contentW - tabGap * 3f) / 4f;
        DrawTab(new Rect(contentX, tabsY, tabW, tabH), "JOGAR", Tab.Play);
        DrawTab(new Rect(contentX + (tabW + tabGap), tabsY, tabW, tabH), "PERFIL", Tab.Profile);
        DrawTab(new Rect(contentX + (tabW + tabGap) * 2f, tabsY, tabW, tabH), "HUD", Tab.Hud);
        DrawTab(new Rect(contentX + (tabW + tabGap) * 3f, tabsY, tabW, tabH), "AJUSTES", Tab.Settings);

        float bodyY = tabsY + tabH + 15f;
        float footerH = Mathf.Clamp(h * 0.075f, 52f, 82f);
        Rect body = new Rect(contentX, bodyY, contentW, shell.yMax - footerH - bodyY - 10f);

        switch (tab)
        {
            case Tab.Play: DrawPlay(body); break;
            case Tab.Profile: DrawProfile(body); break;
            case Tab.Hud: DrawHud(body); break;
            case Tab.Settings: DrawSettings(body); break;
        }

        if (!string.IsNullOrEmpty(notice))
            GUI.Label(new Rect(contentX, shell.yMax - footerH - 7f, contentW, 24f), notice, tiny);

        GUI.Label(new Rect(contentX, shell.yMax - 30f, contentW * 0.62f, 20f),
            "NEXUS ID  /  PERFIL SINCRONIZADO", muted);
        if (GUI.Button(new Rect(shell.xMax - pad - contentW * 0.31f, shell.yMax - footerH + 5f,
            contentW * 0.31f, footerH - 14f), "SAIR DA CONTA", button))
            SignOut();
    }

    private void DrawTab(Rect rect, string label, Tab target)
    {
        if (GUI.Button(rect, label, tab == target ? selectedButton : button))
            tab = target;
    }

    private void DrawPlay(Rect body)
    {
        GUI.Label(new Rect(body.x, body.y, body.width, 42f), "ESCOLHA SUA PARTIDA", section);
        GUI.Label(new Rect(body.x, body.y + 42f, body.width, 42f),
            "Selecione um modo e entre no campo de batalha.", muted);

        float gap = 12f;
        float cardY = body.y + Mathf.Max(105f, body.height * 0.19f);
        float cardH = Mathf.Clamp(body.height * 0.28f, 170f, 280f);
        float cardW = (body.width - gap) * 0.5f;
        DrawModeCard(new Rect(body.x, cardY, cardW, cardH), "DEATHMATCH",
            "Cada eliminacao vale um ponto. Vence quem atingir o limite ou liderar quando o tempo acabar.",
            mode == MatchMode.Deathmatch, MatchMode.Deathmatch);
        DrawModeCard(new Rect(body.x + cardW + gap, cardY, cardW, cardH), "SQUAD VS BOTS",
            "Entre com aliados controlados por IA contra a equipe inimiga.",
            mode == MatchMode.Squad, MatchMode.Squad);

        float infoY = cardY + cardH + 22f;
        GUI.Label(new Rect(body.x, infoY, body.width, 60f),
            "JOGADOR  " + account.Username + "     /     " + playerIdText(), text);

        float startH = Mathf.Clamp(body.height * 0.105f, 54f, 78f);
        Rect start = new Rect(body.x, body.yMax - startH - 12f, body.width, startH);
        if (GUI.Button(start, "INICIAR PARTIDA", selectedButton))
            StartMatch();
    }

    private void DrawModeCard(Rect rect, string heading, string description, bool selected, MatchMode selectedMode)
    {
        Color old = GUI.color;
        GUI.color = selected ? new Color(0.06f, 0.32f, 0.32f, 1f) : Color.white;
        GUI.DrawTexture(rect, cardTexture);
        GUI.color = old;

        GUI.Label(new Rect(rect.x + 14f, rect.y + 12f, rect.width - 28f, 34f), heading, section);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 58f, rect.width - 28f, rect.height - 103f), description, text);
        if (GUI.Button(new Rect(rect.x + 12f, rect.yMax - 45f, rect.width - 24f, 34f),
            selected ? "SELECIONADO" : "SELECIONAR", selected ? selectedButton : button))
            mode = selectedMode;
    }

    private string playerIdText()
    {
        return string.IsNullOrEmpty(account.ShortPlayerID) ? "ID PENDENTE" : account.ShortPlayerID;
    }

    private void DrawProfile(Rect body)
    {
        float avatar = Mathf.Clamp(body.width * 0.25f, 92f, 150f);
        Rect avatarRect = new Rect(body.center.x - avatar * 0.5f, body.y + 16f, avatar, avatar);
        Color old = GUI.color;
        GUI.color = new Color(0.05f, 0.55f, 0.56f, 1f);
        GUI.DrawTexture(avatarRect, accentTexture);
        GUI.color = old;

        string initials = account.Username.Length > 1
            ? account.Username.Substring(0, 2).ToUpperInvariant()
            : account.Username.ToUpperInvariant();
        GUI.Label(avatarRect, initials, new GUIStyle(title)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(avatar * 0.33f), 25, 48)
        });

        float y = avatarRect.yMax + 22f;
        GUI.Label(new Rect(body.x, y, body.width, 42f), account.Username, section);
        y += 48f;
        DrawProfileRow(body, ref y, "ID DE JOGADOR", playerIdText());
        DrawProfileRow(body, ref y, "E-MAIL", string.IsNullOrEmpty(account.Email) ? "Nao informado" : account.Email);
        DrawProfileRow(body, ref y, "CONTA", account.IsAuthenticated ? "CONECTADA" : "DESCONECTADA");
        DrawProfileRow(body, ref y, "UID", string.IsNullOrEmpty(account.UserID) ? "Indisponivel" : MaskUserId(account.UserID));
        GUI.Label(new Rect(body.x, y + 22f, body.width, 62f),
            "O perfil mostra somente informacoes realmente vinculadas a sua conta. Avatar e estatisticas competitivas poderao ser adicionados quando houver dados no servico.", muted);
        Rect refresh = new Rect(body.x, body.yMax - 58f, body.width, 48f);
        if (GUI.Button(refresh, "ATUALIZAR PERFIL", button))
            _ = account.LoadPlayerProfile();
    }

    private void DrawProfileRow(Rect body, ref float y, string key, string value)
    {
        Rect card = new Rect(body.x, y, body.width, 64f);
        GUI.DrawTexture(card, cardTexture);
        GUI.Label(new Rect(card.x + 14f, card.y + 5f, card.width - 28f, 20f), key, muted);
        GUI.Label(new Rect(card.x + 14f, card.y + 27f, card.width - 28f, 27f), value, text);
        y += 74f;
    }

    private static string MaskUserId(string id)
    {
        if (string.IsNullOrEmpty(id) || id.Length <= 8)
            return id;
        return id.Substring(0, 4) + "..." + id.Substring(id.Length - 4);
    }

    private void DrawHud(Rect body)
    {
        GUI.Label(new Rect(body.x, body.y, body.width, 30f), "PERSONALIZAR HUD", section);
        GUI.Label(new Rect(body.x, body.y + 28f, body.width, 32f),
            "Arraste os paineis para mover. Puxe o canto inferior direito para mudar o tamanho.", muted);

        Rect preview = new Rect(body.x, body.y + 62f, body.width, body.height - 132f);
        NexusHUDLayout.DrawEditor(preview);

        float controlY = body.yMax - 58f;
        float half = (body.width - 10f) * 0.5f;
        if (GUI.Button(new Rect(body.x, controlY, half, 46f), "RESTAURAR PADRAO", button))
        {
            NexusHUDLayout.Reset();
            notice = "HUD restaurado para o layout padrao.";
        }
        if (GUI.Button(new Rect(body.x + half + 10f, controlY, half, 46f), "SALVAR HUD", selectedButton))
        {
            NexusHUDLayout.Save();
            notice = "Layout salvo neste dispositivo.";
        }
    }

    private void DrawSettings(Rect body)
    {
        GUI.Label(new Rect(body.x, body.y, body.width, 36f), "CONTROLES E SENSIBILIDADE", section);

        float y = body.y + 58f;
        GUI.Label(new Rect(body.x, y, body.width, 28f), "Sensibilidade do mouse / controle", text);
        desktopSensitivity = GUI.HorizontalSlider(
            new Rect(body.x, y + 38f, body.width, 26f), desktopSensitivity, 0.02f, 0.25f);
        GUI.Label(new Rect(body.x, y + 63f, body.width, 26f),
            desktopSensitivity.ToString("0.00"), muted);

        y += 110f;
        GUI.Label(new Rect(body.x, y, body.width, 28f), "Sensibilidade de toque (iPhone)", text);
        touchSensitivity = GUI.HorizontalSlider(
            new Rect(body.x, y + 38f, body.width, 26f), touchSensitivity, 0.03f, 0.30f);
        GUI.Label(new Rect(body.x, y + 63f, body.width, 26f),
            touchSensitivity.ToString("0.00"), muted);

        y += 120f;
        GUI.Label(new Rect(body.x, y, body.width, 62f),
            "Controles: movimento no lado esquerdo; olhar no lado direito; disparo, mira, pulo, agachar, recarregar e trocar arma pelos botoes na tela.", muted);

        Rect save = new Rect(body.x, body.yMax - 58f, body.width, 46f);
        if (GUI.Button(save, "SALVAR CONFIGURACOES", selectedButton))
        {
            PlayerPrefs.SetFloat("NEXUS_MOUSE_SENS", desktopSensitivity);
            PlayerPrefs.SetFloat("NEXUS_TOUCH_SENS", touchSensitivity);
            PlayerPrefs.Save();
            NexusMobileControls.SetLookSensitivity(touchSensitivity);
            notice = "Configuracoes salvas.";
        }
    }

    private void StartMatch()
    {
        Time.timeScale = 1f;

        // Release only gameplay systems that the account gate paused. Development-only
        // test overlays and the old round harness remain disabled.
        foreach (Behaviour behaviour in pausedBehaviours)
        {
            if (behaviour == null || behaviour is NexusMatchTestHUD || behaviour is NexusSquadRoundManager)
                continue;
            behaviour.enabled = true;
        }

        FPSPlayerController player = FindObjectOfType<FPSPlayerController>();
        if (player != null) player.mouseSensitivity = desktopSensitivity;

        NexusSquadMatchController squad = FindObjectOfType<NexusSquadMatchController>();
        NexusDeathmatchManager deathmatch = FindObjectOfType<NexusDeathmatchManager>();
        NexusBotMatchSpawner spawner = FindObjectOfType<NexusBotMatchSpawner>();

        if (mode == MatchMode.Deathmatch)
        {
            if (squad != null)
                squad.EndMatch();
            if (deathmatch == null)
            {
                notice = "Gerenciador de Deathmatch nao encontrado.";
                PauseGameplay();
                return;
            }
            deathmatch.enabled = true;
            deathmatch.Restart();
            if (!deathmatch.IsRunning)
            {
                notice = "Nao foi possivel iniciar. Verifique os pontos de spawn.";
                PauseGameplay();
                return;
            }
        }
        else
        {
            if (deathmatch != null)
                deathmatch.StopMatchToLobby();
            if (squad == null || spawner == null || spawner.BotPrefab == null)
            {
                notice = "Sistema Squad ou prefab de soldado nao encontrado.";
                PauseGameplay();
                return;
            }
            squad.enabled = true;
            squad.StartMatch();
            if (!squad.IsActive)
            {
                notice = "Nao foi possivel iniciar o Squad.";
                PauseGameplay();
                return;
            }
        }

        visible = false;
        notice = "";
        Cursor.lockState = Application.isMobilePlatform ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = Application.isMobilePlatform;
        NexusStandoffHUD.ShowBanner("BEM-VINDO, " + account.Username.ToUpperInvariant(), 2f);
    }

    public void ReturnToLobby()
    {
        Time.timeScale = 1f;

        NexusDeathmatchManager manager = FindObjectOfType<NexusDeathmatchManager>();
        if (manager != null)
            manager.StopMatchToLobby();

        FPSPlayerController player = FindObjectOfType<FPSPlayerController>();
        if (player != null) player.mouseSensitivity = desktopSensitivity;

        NexusSquadMatchController squad = FindObjectOfType<NexusSquadMatchController>();
        if (squad != null)
            squad.EndMatch();

        NexusBotMatchSpawner spawner = FindObjectOfType<NexusBotMatchSpawner>();
        if (spawner != null)
            spawner.EndMatch();

        PauseGameplay();
        tab = Tab.Play;
        notice = "Voce voltou ao lobby.";
        visible = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void PauseGameplay()
    {
        foreach (Behaviour behaviour in pausedBehaviours)
        {
            if (behaviour == null || behaviour is NexusMatchTestHUD || behaviour is NexusSquadRoundManager)
                continue;
            behaviour.enabled = false;
        }
    }

    private void SignOut()
    {
        account.SignOut();
        Time.timeScale = 1f;
        Destroy(gameObject);
        GameObject gate = new GameObject("NexusAccountGate");
        gate.AddComponent<NexusAccountUI>();
    }
}

