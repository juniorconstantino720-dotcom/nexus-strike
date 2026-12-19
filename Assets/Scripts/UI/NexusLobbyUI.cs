using UnityEngine;

/// <summary>
/// Post-authentication lobby with profile, match selection, HUD layout editor and controls.
/// Gameplay remains paused until the player explicitly launches a mode.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusLobbyUI : MonoBehaviour
{
    private enum Tab { Play, Arsenal, Store, Profile, Settings }
    private enum MorePage { Menu, Profile, Hud, Settings, Store, Pass }
    // 342: 0 DM, 1 Defuse, 2 Squad, 3 Treino (ordem do lobby mobile)
    private enum MatchMode { Deathmatch, Defuse, Squad, Training }

    public static NexusLobbyUI Instance { get; private set; }

    private NexusAccountService account;
    private NexusLobbyCharacter character;
    private Behaviour[] pausedBehaviours = new Behaviour[0];
    private Tab tab = Tab.Play;
    private MorePage morePage = MorePage.Menu;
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
    private GUIStyle playButton;
    private GUIStyle tiny;
    private bool useMobileShell;
    private NexusMobileLobbyUI mobileShell;
    private static Texture2D panelTexture;
    private static Texture2D backgroundTexture;
    private static Texture2D accentTexture;
    private static Texture2D cardTexture;
    private static Texture2D playTexture;
    private string notice = "";
    private string serverAddress = "woody-breach.tun.ply.gg";
    private int serverPort = 26482;

    public bool IsVisible => visible;

    private void Awake()
    {
        Instance = this;
        account = NexusAccountService.Instance;
        NexusAccountProgression.Bind(account != null ? account.UserID : null);
        desktopSensitivity = PlayerPrefs.GetFloat("NEXUS_MOUSE_SENS", 0.08f);
        touchSensitivity = PlayerPrefs.GetFloat("NEXUS_TOUCH_SENS", 0.11f);
        serverAddress = PlayerPrefs.GetString("NEXUS_SERVER_ADDR", "woody-breach.tun.ply.gg");
        serverPort = PlayerPrefs.GetInt("NEXUS_SERVER_PORT", 26482);
        NexusMobileControls.SetLookSensitivity(touchSensitivity);
    }

    public void Initialize(Behaviour[] behaviours)
    {
        pausedBehaviours = behaviours ?? new Behaviour[0];
        character = FindObjectOfType<NexusLobbyCharacter>();
        if (character == null)
        {
            GameObject characterObject = new GameObject("NEXUS_Lobby_Character");
            character = characterObject.AddComponent<NexusLobbyCharacter>();
        }
        character.Show();
        visible = true;
        tab = Tab.Play;
        morePage = MorePage.Menu;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (Application.isMobilePlatform || Screen.width < 900)
        {
            useMobileShell = true;
            if (mobileShell == null)
            {
                GameObject shellObject = new GameObject("NEXUS_Mobile_Lobby");
                mobileShell = shellObject.AddComponent<NexusMobileLobbyUI>();
            }
            mobileShell.Initialize(this);
        }
    }

    /// <summary>Starts the requested mode from the mobile lobby shell.</summary>
    public void LaunchMode(int selectedMode)
    {
        mode = (MatchMode)Mathf.Clamp(selectedMode, 0, 3);
        StartMatch();
    }

    private void OnDestroy()
    {
        if (character != null)
            character.Hide();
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

        if (backgroundTexture == null) backgroundTexture = Texture(new Color(0.012f, 0.024f, 0.032f, 0.20f));
        if (panelTexture == null) panelTexture = Texture(new Color(0.02f, 0.035f, 0.045f, 0.34f));
        if (cardTexture == null) cardTexture = Texture(new Color(0.045f, 0.072f, 0.083f, 0.98f));
        if (accentTexture == null) accentTexture = Texture(NexusVisualTheme.Yellow);
        if (playTexture == null) playTexture = Texture(new Color(0.16f, 0.74f, 0.34f, 1f));

        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        title = new GUIStyle(GUI.skin.label)
        {
            fontSize = mobile ? Mathf.Clamp(Screen.height / 24, 24, 36) : Mathf.Clamp(Screen.height / 28, 22, 38),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        title.normal.textColor = new Color(0.94f, 0.98f, 0.98f);

        section = new GUIStyle(GUI.skin.label)
        {
            fontSize = mobile ? Mathf.Clamp(Screen.height / 36, 16, 22) : Mathf.Clamp(Screen.height / 42, 16, 23),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        section.normal.textColor = new Color(0.91f, 0.97f, 0.97f);

        text = new GUIStyle(GUI.skin.label)
        {
            fontSize = mobile ? Mathf.Clamp(Screen.height / 54, 13, 16) : Mathf.Clamp(Screen.height / 66, 12, 17),
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft
        };
        text.normal.textColor = new Color(0.82f, 0.89f, 0.90f);

        muted = new GUIStyle(text);
        muted.fontSize = mobile ? Mathf.Clamp(Screen.height / 66, 11, 14) : Mathf.Clamp(Screen.height / 78, 10, 14);
        muted.normal.textColor = new Color(0.53f, 0.67f, 0.70f);

        button = new GUIStyle(GUI.skin.button)
        {
            fontSize = mobile ? Mathf.Clamp(Screen.height / 52, 14, 18) : Mathf.Clamp(Screen.height / 62, 12, 18),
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

        playButton = new GUIStyle(button);
        playButton.normal.background = playTexture;
        playButton.hover.background = playTexture;
        playButton.normal.textColor = Color.white;
        playButton.hover.textColor = Color.white;

        tiny = new GUIStyle(muted)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
    }

    private void OnGUI()
    {
        if (useMobileShell)
            return;

        if (!visible)
            return;

        EnsureStyles();
        float w = Screen.width;
        float h = Screen.height;
        bool mobileLayout = Application.isMobilePlatform || w < 900f;
        bool compactMobile = mobileLayout && w > h;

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
        float headerH = compactMobile ? 52f : Mathf.Max(72f, h * 0.095f);

        GUI.Label(new Rect(contentX, shell.y + 8f, contentW * 0.72f, headerH * 0.58f), "NEXUS STRIKE", title);
        GUI.Label(new Rect(contentX, shell.y + headerH * 0.59f, contentW * 0.75f, 22f),
            "CENTRAL DE OPERACOES  /  " + account.Username.ToUpperInvariant(), muted);

        string playerId = string.IsNullOrEmpty(account.ShortPlayerID) ? "ID PENDENTE" : account.ShortPlayerID;
        GUI.Label(new Rect(contentX + contentW * 0.68f, shell.y + 12f, contentW * 0.32f, 34f),
            playerId, tiny);

        float tabsY = shell.y + headerH + (compactMobile ? 2f : 8f);
        float tabH = compactMobile ? 34f : (mobileLayout ? Mathf.Clamp(h * 0.052f, 40f, 50f) : Mathf.Clamp(h * 0.052f, 38f, 58f));
        float tabGap = 6f;
        float tabW = (contentW - tabGap * 4f) / 5f;
        DrawTab(new Rect(contentX, tabsY, tabW, tabH), "JOGAR", Tab.Play);
        DrawTab(new Rect(contentX + (tabW + tabGap), tabsY, tabW, tabH), "ARMAS", Tab.Arsenal);
        DrawTab(new Rect(contentX + (tabW + tabGap) * 2f, tabsY, tabW, tabH), "LOJA", Tab.Store);
        DrawTab(new Rect(contentX + (tabW + tabGap) * 3f, tabsY, tabW, tabH), "PERFIL", Tab.Profile);
        DrawTab(new Rect(contentX + (tabW + tabGap) * 4f, tabsY, tabW, tabH), "CONFIG.", Tab.Settings);

        float bodyY = tabsY + tabH + (compactMobile ? 8f : 15f);
        float footerH = compactMobile ? 42f : Mathf.Clamp(h * 0.075f, 52f, 82f);
        Rect body = new Rect(contentX, bodyY, contentW, shell.yMax - footerH - bodyY - 10f);
        bool landscapeMobile = Application.isMobilePlatform && Screen.width > Screen.height;
        float side = landscapeMobile
            ? Mathf.Clamp(w * 0.13f, 110f, 190f)
            : (mobileLayout ? 0f : Mathf.Clamp(w * 0.15f, 120f, 210f));
        Rect main = new Rect(body.x + side, body.y, Mathf.Max(240f, body.width - side * 2f), body.height);

        if (side > 0f)
            DrawLobbySidePanels(body, side);

        if (landscapeMobile)
        {
            DrawStandoffLobby(main);
        }
        else
        {
            switch (tab)
            {
                case Tab.Play: DrawPlay(main); break;
                case Tab.Arsenal: DrawArsenal(main); break;
                case Tab.Store: DrawStore(main); break;
                case Tab.Profile: DrawProfile(main); break;
                case Tab.Settings: if (morePage == MorePage.Hud) DrawHud(main); else DrawSettings(main); break;
            }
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

    private void DrawStandoffLobby(Rect body)
    {
        string playerName = account != null ? account.Username : "OPERADOR";

        Rect chip = new Rect(body.x, body.y + 4f, Mathf.Min(230f, body.width * 0.30f), 40f);
        GUI.color = new Color(0.02f, 0.02f, 0.02f, 0.55f);
        GUI.DrawTexture(chip, Texture2D.whiteTexture);
        GUI.color = Color.white;
        Rect avatar = new Rect(chip.x + 4f, chip.y + 4f, 30f, 30f);
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(avatar, Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Ink;
        GUI.Label(avatar, playerName.Substring(0, 1).ToUpperInvariant(),
            NexusVisualTheme.Label(17, NexusVisualTheme.Ink, TextAnchor.MiddleCenter));
        GUI.color = Color.white;
        GUI.Label(new Rect(chip.x + 40f, chip.y + 3f, chip.width - 44f, 20f),
            playerName, NexusVisualTheme.Label(12, NexusVisualTheme.Text));
        GUI.Label(new Rect(chip.x + 40f, chip.y + 21f, chip.width - 44f, 15f),
            "NEXUS ID  /  NIVEL " + NexusAccountProgression.Level,
            NexusVisualTheme.Label(9, NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false));

        GUI.Label(new Rect(body.xMax - 260f, body.y + 6f, 250f, 20f),
            "◆ " + NexusMatchEconomy.Instance?.Credits + "     ◈ " + NexusAccountProgression.Level,
            NexusVisualTheme.Label(11, NexusVisualTheme.Yellow, TextAnchor.MiddleRight));

        float bottomY = body.yMax - 128f;
        float selectorW = Mathf.Min(300f, body.width * 0.62f);
        Rect selector = new Rect(body.xMax - selectorW, bottomY, selectorW, 54f);
        GUI.Label(new Rect(selector.x, selector.y - 20f, selector.width, 18f),
            "SELECIONE O MODO", NexusVisualTheme.Label(10, NexusVisualTheme.Muted, TextAnchor.MiddleRight, false));

        string[] labels = { "DM", "DEFUSE", "SQUAD" };
        MatchMode[] modes = { MatchMode.Deathmatch, MatchMode.Defuse, MatchMode.Squad };
        float buttonW = (selector.width - 12f) / 3f;
        for (int i = 0; i < 3; i++)
        {
            Rect modeButton = new Rect(selector.x + i * (buttonW + 6f), selector.y, buttonW, 32f);
            bool selected = mode == modes[i];
            GUIStyle style = selected ? selectedButton : this.button;
            if (GUI.Button(modeButton, labels[i], style))
                mode = modes[i];
        }

        // Mobile landscape needs its own PLAY button - the desktop side panel is
        // hidden in this layout, so without this the mode could never be launched.
        Rect playRect = new Rect(body.xMax - selectorW, bottomY + 62f, selectorW, 52f);
        if (GUI.Button(playRect, "PLAY", playButton))
            StartMatch();
        GUI.Label(new Rect(selector.x, playRect.yMax + 2f, selector.width, 16f),
            mode == MatchMode.Defuse ? "DEFUSE SITES A/B" :
            (mode == MatchMode.Squad ? "SQUAD VS BOTS" : "DEATHMATCH LOCAL"),
            NexusVisualTheme.Label(9, NexusVisualTheme.Muted, TextAnchor.MiddleRight, false));
    }

    private void DrawLobbySidePanels(Rect body, float side)
    {
        Color previous = GUI.color;

        Rect rail = new Rect(body.x, body.y, 42f, body.height);
        GUI.color = new Color(0.02f, 0.03f, 0.04f, 0.68f);
        GUI.DrawTexture(rail, Texture2D.whiteTexture);
        GUI.color = previous;
        string[] icons = { "◈", "◆", "◎", "▣", "♥", "⚙", "▤" };
        for (int i = 0; i < icons.Length; i++)
        {
            Rect icon = new Rect(rail.x + 4f, rail.y + 12f + i * Mathf.Min(52f, rail.height / 9f),
                rail.width - 8f, Mathf.Min(42f, rail.height / 10f));
            GUI.Label(icon, icons[i], NexusVisualTheme.Label(16,
                i == 0 ? NexusVisualTheme.Yellow : NexusVisualTheme.Muted, TextAnchor.MiddleCenter));
        }

        Rect friends = new Rect(rail.xMax + 6f, body.y + 12f, Mathf.Max(90f, side - 54f),
            Mathf.Min(190f, body.height * 0.36f));
        NexusVisualTheme.DrawAngularPanel(friends, NexusVisualTheme.Panel, NexusVisualTheme.PanelLight, 8f);
        GUI.Label(new Rect(friends.x + 8f, friends.y + 4f, friends.width - 16f, 20f),
            "AMIGOS  2/12", NexusVisualTheme.Label(12, NexusVisualTheme.Yellow));
        GUI.Label(new Rect(friends.x + 8f, friends.y + 28f, friends.width - 16f, 20f),
            "Frost_x7   ONLINE", NexusVisualTheme.Label(11, NexusVisualTheme.Text, TextAnchor.MiddleLeft, false));
        GUI.Label(new Rect(friends.x + 8f, friends.y + 50f, friends.width - 16f, 20f),
            "NadiaBR   ONLINE", NexusVisualTheme.Label(11, NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false));

        Rect right = new Rect(body.xMax - side, body.y + 12f, side - 6f, body.height - 12f);
        Rect eventCard = new Rect(right.x, right.y, right.width, Mathf.Min(94f, right.height * 0.26f));
        NexusVisualTheme.DrawAngularPanel(eventCard, NexusVisualTheme.Panel, NexusVisualTheme.Yellow, 8f);
        GUI.Label(new Rect(eventCard.x + 8f, eventCard.y + 6f, eventCard.width - 16f, 22f),
            "META-EVENT", NexusVisualTheme.Label(12, NexusVisualTheme.Yellow));
        GUI.Label(new Rect(eventCard.x + 8f, eventCard.y + 28f, eventCard.width - 16f, 18f),
            "Operacao em andamento", NexusVisualTheme.Label(10, NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false));

        Rect passCard = new Rect(right.x, eventCard.yMax + 8f, right.width,
            Mathf.Min(120f, right.height * 0.30f));
        NexusVisualTheme.DrawAngularPanel(passCard, NexusVisualTheme.Panel, NexusVisualTheme.DeepYellow, 8f);
        GUI.Label(new Rect(passCard.x + 8f, passCard.y + 6f, passCard.width - 16f, 22f),
            "BATTLE PASS", NexusVisualTheme.Label(12, NexusVisualTheme.Yellow));
        GUI.Label(new Rect(passCard.x + 8f, passCard.y + 28f, passCard.width - 16f, 36f),
            "TEMPORADA 01", NexusVisualTheme.Label(18, NexusVisualTheme.Text));

        Rect play = new Rect(right.x + 8f, right.yMax - 64f, right.width - 16f, 52f);
        if (GUI.Button(play, "PLAY", playButton))
            StartMatch();
    }

    private void DrawPlay(Rect body)
    {
        bool compact = (Application.isMobilePlatform || Screen.width < 900) && Screen.width > Screen.height;
        float startH = compact ? 46f : Mathf.Clamp(body.height * 0.10f, 54f, 76f);
        float gap = compact ? 6f : 10f;
        float available = Mathf.Max(120f, body.yMax - startH - body.y - 10f);

        GUI.Label(new Rect(body.x, body.y, body.width, compact ? 26f : 38f), "ESCOLHA SUA PARTIDA", section);
        GUI.Label(new Rect(body.x, body.y + (compact ? 26f : 38f), body.width, compact ? 18f : 26f),
            "Deathmatch local, contra IA ou online. Matar vale ponto.", muted);

        float cardY = body.y + (compact ? 46f : 70f);
        float cardH = Mathf.Clamp(available * (compact ? 0.26f : 0.28f), compact ? 84f : 140f, compact ? 150f : 230f);
        float cardW = (body.width - gap * 2f) / 3f;
        DrawModeCard(new Rect(body.x, cardY, cardW, cardH), "DEATHMATCH",
            "Eliminacoes contra bots.", mode == MatchMode.Deathmatch, MatchMode.Deathmatch, compact);
        DrawModeCard(new Rect(body.x + cardW + gap, cardY, cardW, cardH), "SQUAD VS BOTS",
            "Voce e aliados contra IA.", mode == MatchMode.Squad, MatchMode.Squad, compact);
        DrawModeCard(new Rect(body.x + (cardW + gap) * 2f, cardY, cardW, cardH), "DEFUSE",
            "Plante ou defuse nos sites.", mode == MatchMode.Defuse, MatchMode.Defuse, compact);

        float lowerY = cardY + cardH + gap;
        float lowerH = Mathf.Max(20f, body.yMax - startH - lowerY - 6f);
        if (false) // 342: online fora dos modos do lobby
        {
            float fieldW = body.width * 0.68f;
            serverAddress = GUI.TextField(new Rect(body.x, lowerY, fieldW, compact ? 30f : 36f), serverAddress, 48);
            serverPort = EditorIntField(new Rect(body.x + fieldW + 6f, lowerY,
                body.width - fieldW - 6f, compact ? 30f : 36f), serverPort);
            lowerY += compact ? 34f : 42f;
            lowerH -= compact ? 34f : 42f;
        }

        if (lowerH > 30f)
        {
            float opH = Mathf.Clamp(lowerH * 0.46f, compact ? 58f : 90f, compact ? 120f : 160f);
            DrawOperatorStrip(new Rect(body.x, lowerY, body.width, opH), compact);
            lowerY += opH + gap;
            lowerH -= opH + gap;
        }

        bool landscapeMobile = Application.isMobilePlatform && Screen.width > Screen.height;
        if (lowerH > 30f && !landscapeMobile)
            DrawRankedPanel(new Rect(body.x, lowerY, body.width, lowerH), compact);

        Rect start = new Rect(body.x, body.yMax - startH - (compact ? 2f : 10f), body.width, startH);
        if (GUI.Button(start, "INICIAR PARTIDA", selectedButton))
            StartMatch();
    }

    private void DrawModeCard(Rect rect, string heading, string description, bool selected, MatchMode selectedMode, bool compact)
    {
        NexusVisualTheme.DrawAngularPanel(rect,
            selected ? new Color(0.14f, 0.12f, 0.05f, 0.96f) : NexusVisualTheme.Panel,
            selected ? NexusVisualTheme.Yellow : NexusVisualTheme.PanelLight, 10f);

        float buttonH = compact ? 28f : 34f;
        float buttonY = rect.yMax - buttonH - (compact ? 6f : 11f);
        float headingY = rect.y + (compact ? 7f : 12f);
        float headingH = compact ? 24f : 34f;
        float descriptionY = rect.y + (compact ? 34f : 58f);
        float descriptionH = Mathf.Max(18f, buttonY - descriptionY - 4f);

        GUI.Label(new Rect(rect.x + 10f, headingY, rect.width - 20f, headingH), heading, section);
        GUI.Label(new Rect(rect.x + 10f, descriptionY, rect.width - 20f, descriptionH), description, compact ? muted : text);
        if (GUI.Button(new Rect(rect.x + 10f, buttonY, rect.width - 20f, buttonH),
            selected ? "SELECIONADO" : "SELECIONAR", selected ? selectedButton : button))
            mode = selectedMode;
    }

    private void DrawRankedPanel(Rect rect, bool compact)
    {
        NexusVisualTheme.DrawAngularPanel(rect, NexusVisualTheme.Panel, NexusVisualTheme.Yellow, 10f);
        float labelH = Mathf.Min(24f, rect.height * 0.24f);
        GUI.Label(new Rect(rect.x + 10f, rect.y + 1f, rect.width * 0.62f, labelH),
            "RANKED 5v5  /  SALA TATICA", NexusVisualTheme.Label(compact ? 11 : 14, NexusVisualTheme.Yellow));
        GUI.Label(new Rect(rect.xMax - rect.width * 0.36f, rect.y + 1f, rect.width * 0.34f, labelH),
            "AMIGOS  2/12", NexusVisualTheme.Label(compact ? 10 : 12, NexusVisualTheme.Muted, TextAnchor.MiddleRight, false));

        float rowH = (rect.height - labelH - 6f) / 3f;
        string[] names = { account != null ? account.Username : "VOCE", "Frost_x7", "NadiaBR" };
        string[] values = { "12 / 3 / 2  $4.250  12ms", "6 / 4 / 3  $3.200  18ms", "5 / 4 / 1  $2.900  20ms" };
        for (int i = 0; i < 3 && i < names.Length; i++)
        {
            Rect row = new Rect(rect.x + 10f, rect.y + labelH + i * rowH, rect.width - 20f, rowH - 2f);
            Color previous = GUI.color;
            GUI.color = i == 0 ? new Color(1f, 0.82f, 0.08f, 0.16f) : new Color(1f, 1f, 1f, 0.06f);
            GUI.DrawTexture(row, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(row.x + 8f, row.y, row.width * 0.28f, row.height),
                (i + 1).ToString("00") + "  " + names[i], NexusVisualTheme.Label(compact ? 10 : 13, NexusVisualTheme.Text));
            GUI.Label(new Rect(row.x + row.width * 0.30f, row.y, row.width * 0.68f, row.height),
                values[i], NexusVisualTheme.Label(compact ? 10 : 12, NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false));
        }
    }

    private void DrawOperatorStrip(Rect rect, bool compact)
    {
        string[] names = { "NEXUS-01", "NEXUS-02", "NEXUS-03" };
        string[] roles = { "RECRUTA", "SOLCADO", "ELITE" };
        Color[] accents = { NexusVisualTheme.Yellow, new Color(0.35f, 0.85f, 0.75f, 1f), NexusVisualTheme.Red };
        float gap = 6f;
        float cardW = (rect.width - gap * 2f) / 3f;
        for (int i = 0; i < 3; i++)
        {
            Rect card = new Rect(rect.x + i * (cardW + gap), rect.y, cardW, rect.height);
            NexusVisualTheme.DrawAngularPanel(card, NexusVisualTheme.PanelLight, accents[i], 8f);
            GUI.Label(new Rect(card.x + 6f, card.y + 2f, card.width - 12f, card.height * 0.42f),
                names[i], NexusVisualTheme.Label(compact ? 11 : 15, NexusVisualTheme.Yellow, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(card.x + 6f, card.y + card.height * 0.42f, card.width - 12f, card.height * 0.40f),
                roles[i], NexusVisualTheme.Label(compact ? 9 : 12, NexusVisualTheme.Muted, TextAnchor.MiddleCenter, false));
        }
    }

    private static int EditorIntField(Rect rect, int value)
    {
        string text = GUI.TextField(rect, value.ToString(), 6);
        int parsed;
        return int.TryParse(text, out parsed) ? Mathf.Clamp(parsed, 1, 65535) : value;
    }

    private string playerIdText()
    {
        return string.IsNullOrEmpty(account.ShortPlayerID) ? "ID PENDENTE" : account.ShortPlayerID;
    }

    private void DrawArsenal(Rect body)
    {
        bool compact = (Application.isMobilePlatform || Screen.width < 900) && Screen.width > Screen.height;
        GUI.Label(new Rect(body.x, body.y, body.width, compact ? 28f : 38f), "ARSENAL DE COMBATE", section);
        string[] names = { "AKM / RIFLE", "PISTOLA", "AWP / SNIPER", "FACA" };
        string[] stats =
        {
            "34 dano   |   30 / 90   |   medio alcance",
            "40 dano   |   15 / 45   |   curta distancia",
            "100 dano   |   5 / 15   |   longo alcance",
            "55 dano   |   corpo a corpo"
        };
        float rowH = compact ? 32f : 52f;
        float gap = compact ? 5f : 8f;
        float y = body.y + (compact ? 31f : 48f);
        for (int i = 0; i < names.Length; i++)
        {
            Rect row = new Rect(body.x, y, body.width, rowH);
            GUI.DrawTexture(row, cardTexture);
            GUI.Label(new Rect(row.x + 10f, row.y + 2f, row.width * 0.31f, row.height - 4f), names[i], section);
            GUI.Label(new Rect(row.x + row.width * 0.33f, row.y + 2f, row.width * 0.65f, row.height - 4f), stats[i], compact ? muted : text);
            y += rowH + gap;
        }

        NexusGrenadeSystem grenades = NexusGrenadeSystem.Instance;
        string grenadeInfo = grenades != null
            ? "FRAG x" + grenades.GetCount(NexusGrenadeType.Frag) + "    FLASH x" +
              grenades.GetCount(NexusGrenadeType.Flash) + "    SMOKE x" + grenades.GetCount(NexusGrenadeType.Smoke)
            : "FRAG / FLASH / SMOKE";
        GUI.Label(new Rect(body.x, y + 2f, body.width, 24f), "GRANADAS   " + grenadeInfo, muted);
    }

    private void DrawCareer(Rect body)
    {
        bool compact = (Application.isMobilePlatform || Screen.width < 900) && Screen.width > Screen.height;
        GUI.Label(new Rect(body.x, body.y, body.width, compact ? 28f : 34f), "CARREIRA / PATENTE DE CONTA", section);
        float cardY = body.y + (compact ? 34f : 42f);
        float cardH = compact ? 88f : Mathf.Min(112f, body.height * 0.48f);
        Rect card = new Rect(body.x, cardY, body.width, cardH);
        GUI.DrawTexture(card, cardTexture);

        GUI.Label(new Rect(card.x + 14f, card.y + 8f, card.width * 0.45f, 34f),
            "NIVEL  " + NexusAccountProgression.Level, title);
        GUI.Label(new Rect(card.x + card.width * 0.48f, card.y + 10f, card.width * 0.48f, 30f),
            NexusAccountProgression.RankName, section);

        Rect bar = new Rect(card.x + 14f, card.y + card.height - 30f, card.width - 28f, 10f);
        GUI.DrawTexture(bar, Texture2D.blackTexture);
        Color previous = GUI.color;
        GUI.color = new Color(0.12f, 0.82f, 0.75f, 1f);
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * NexusAccountProgression.LevelProgress, bar.height),
            Texture2D.whiteTexture);
        GUI.color = previous;

        GUI.Label(new Rect(body.x, card.yMax + (compact ? 5f : 10f), body.width, compact ? 20f : 26f),
            NexusAccountProgression.XPIntoLevel + " / " + NexusAccountProgression.XPForNextLevel +
            " XP para o proximo nivel    |    TOTAL " + NexusAccountProgression.TotalXP + " XP", compact ? muted : text);
        GUI.Label(new Rect(body.x, card.yMax + (compact ? 28f : 42f), body.width, compact ? 34f : 52f),
            "Patente permanente neste dispositivo, separada do ranking competitivo.", muted);
    }

    private void DrawMore(Rect body)
    {
        bool compact = (Application.isMobilePlatform || Screen.width < 900) && Screen.width > Screen.height;
        if (morePage == MorePage.Menu)
        {
            GUI.Label(new Rect(body.x, body.y, body.width, 32f), "OUTRAS AREAS", section);
            string[] labels = { "PERFIL", "HUD", "AJUSTES", "LOJA", "PASSE DE BATALHA" };
            MorePage[] pages = { MorePage.Profile, MorePage.Hud, MorePage.Settings, MorePage.Store, MorePage.Pass };
            float gap = compact ? 6f : 10f;
            float cardH = compact ? 44f : 68f;
            float cardW = (body.width - gap) * 0.5f;
            float y = body.y + 40f;
            for (int i = 0; i < labels.Length; i++)
            {
                int row = i / 2;
                int col = i % 2;
                Rect tile = new Rect(body.x + col * (cardW + gap), y + row * (cardH + gap), cardW, cardH);
                if (GUI.Button(tile, labels[i], button))
                    morePage = pages[i];
            }
            return;
        }

        if (GUI.Button(new Rect(body.xMax - 108f, body.y, 108f, 32f), "VOLTAR", button))
        {
            morePage = MorePage.Menu;
            return;
        }

        Rect content = new Rect(body.x, body.y + 38f, body.width, body.height - 38f);
        switch (morePage)
        {
            case MorePage.Profile: DrawProfile(content); break;
            case MorePage.Hud: DrawHud(content); break;
            case MorePage.Settings: DrawSettings(content); break;
            case MorePage.Store: DrawStore(content); break;
            case MorePage.Pass: DrawPass(content); break;
        }
    }

    private void DrawStore(Rect body)
    {
        bool compact = (Application.isMobilePlatform || Screen.width < 900) && Screen.width > Screen.height;
        GUI.Label(new Rect(body.x, body.y, body.width, 34f), "LOJA DE OPERACAO", section);
        Rect card = new Rect(body.x, body.y + (compact ? 36f : 46f),
            body.width, compact ? Mathf.Max(96f, body.height - 64f) : Mathf.Min(150f, body.height - 50f));
        GUI.DrawTexture(card, cardTexture);
        GUI.Label(new Rect(card.x + 18f, card.y + 16f, card.width - 36f, 36f),
            "VISUAIS / PERSONALIZACAO", section);
        GUI.Label(new Rect(card.x + 18f, card.y + 58f, card.width - 36f, card.height - 68f),
            "Skins de armas, uniformes e itens cosmeticos serao disponibilizados em uma atualizacao futura. Nenhuma compra real esta habilitada nesta versao.",
            text);
        if (!compact)
            GUI.Label(new Rect(body.x, card.yMax + 8f, body.width, 28f), "LOJA  /  EM BREVE", tiny);
    }

    private void DrawPass(Rect body)
    {
        bool compact = (Application.isMobilePlatform || Screen.width < 900) && Screen.width > Screen.height;
        GUI.Label(new Rect(body.x, body.y, body.width, 34f), "PASSE DE BATALHA", section);
        Rect card = new Rect(body.x, body.y + (compact ? 36f : 46f),
            body.width, compact ? Mathf.Max(96f, body.height - 64f) : Mathf.Min(150f, body.height - 50f));
        GUI.DrawTexture(card, cardTexture);
        GUI.Label(new Rect(card.x + 18f, card.y + 16f, card.width - 36f, 36f),
            "TEMPORADAS E RECOMPENSAS", section);
        GUI.Label(new Rect(card.x + 18f, card.y + 58f, card.width - 36f, card.height - 68f),
            "O passe de batalha esta planejado para uma atualizacao futura. Seu nivel de conta continua evoluindo independentemente do passe.",
            text);
        if (!compact)
            GUI.Label(new Rect(body.x, card.yMax + 8f, body.width, 28f), "PASSE  /  PLANEJADO", tiny);
    }

    private void DrawProfile(Rect body)
    {
        bool compact = (Application.isMobilePlatform || Screen.width < 900) && Screen.width > Screen.height;
        if (compact)
        {
            GUI.Label(new Rect(body.x, body.y, body.width, 28f), "PERFIL DO JOGADOR", section);
            Rect avatarSmall = new Rect(body.x, body.y + 36f, 58f, 58f);
            GUI.DrawTexture(avatarSmall, accentTexture);
            string shortName = account.Username.Length > 2
                ? account.Username.Substring(0, 2).ToUpperInvariant()
                : account.Username.ToUpperInvariant();
            GUI.Label(avatarSmall, shortName, new GUIStyle(section) { alignment = TextAnchor.MiddleCenter, fontSize = 22 });
            GUI.Label(new Rect(body.x + 70f, body.y + 38f, body.width - 74f, 26f), account.Username, section);
            GUI.Label(new Rect(body.x + 70f, body.y + 66f, body.width - 74f, 24f),
                "ID  " + playerIdText(), muted);
            GUI.Label(new Rect(body.x, body.y + 105f, body.width, 22f),
                "E-MAIL  " + (string.IsNullOrEmpty(account.Email) ? "Nao informado" : account.Email), text);
            GUI.Label(new Rect(body.x, body.y + 132f, body.width, 22f),
                "CONTA  " + (account.IsAuthenticated ? "CONECTADA" : "DESCONECTADA"), text);
            return;
        }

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
        if (GUI.Button(new Rect(body.xMax - 108f, body.y, 108f, 30f), "VOLTAR", button))
        {
            morePage = MorePage.Settings;
            return;
        }
        GUI.Label(new Rect(body.x, body.y, body.width - 116f, 30f), "PERSONALIZAR HUD", section);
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
        bool compact = (Application.isMobilePlatform || Screen.width < 900) && Screen.width > Screen.height;
        if (compact)
        {
            GUI.Label(new Rect(body.x, body.y, body.width, 32f), "SENSIBILIDADE DE TOQUE", section);
            GUI.Label(new Rect(body.x, body.y + 42f, body.width, 24f), "Mira no iPhone", text);
            touchSensitivity = GUI.HorizontalSlider(
                new Rect(body.x, body.y + 72f, body.width, 28f), touchSensitivity, 0.03f, 0.30f);
            GUI.Label(new Rect(body.x, body.y + 100f, body.width, 22f),
                touchSensitivity.ToString("0.00"), muted);
            GUI.Label(new Rect(body.x, body.y + 112f, body.width, 24f),
                "Movimento a esquerda; camera e disparo pelos controles na tela.", muted);
            Rect hudMobile = new Rect(body.x, body.yMax - 86f, body.width, 38f);
            if (GUI.Button(hudMobile, "PERSONALIZAR HUD", button))
                morePage = MorePage.Hud;
            Rect saveMobile = new Rect(body.x, body.yMax - 42f, body.width, 38f);
            if (GUI.Button(saveMobile, "SALVAR CONFIGURACOES", selectedButton))
            {
                PlayerPrefs.SetFloat("NEXUS_MOUSE_SENS", desktopSensitivity);
                PlayerPrefs.SetFloat("NEXUS_TOUCH_SENS", touchSensitivity);
                PlayerPrefs.Save();
                NexusMobileControls.SetLookSensitivity(touchSensitivity);
                notice = "Configuracoes salvas.";
            }
            return;
        }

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

        NexusUpdater.DrawSettingsRow(
            new Rect(body.x, body.yMax - 166f, body.width, 44f), button);

        Rect hudButton = new Rect(body.x, body.yMax - 112f, body.width, 44f);
        if (GUI.Button(hudButton, "PERSONALIZAR HUD", button))
            morePage = MorePage.Hud;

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
        if (character != null)
            character.Hide();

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

        if (false) // 342 online fora
        {
            if (squad != null)
                squad.EndMatch();
            if (deathmatch != null)
                deathmatch.StopMatchToLobby();
            if (spawner != null)
                spawner.EndMatch();

            NexusNetClient net = FindObjectOfType<NexusNetClient>();
            if (net == null)
            {
                GameObject netObject = new GameObject("NexusNetClient");
                net = netObject.AddComponent<NexusNetClient>();
            }

            PlayerPrefs.SetString("NEXUS_SERVER_ADDR", serverAddress);
            PlayerPrefs.SetInt("NEXUS_SERVER_PORT", serverPort);
            PlayerPrefs.Save();

            string onlineName = account != null ? account.Username : "OPERADOR";
            if (!net.Connect(serverAddress, onlineName, serverPort))
            {
                // Never disable the HUD/touch controls when the server is down:
                // fall back to a fully playable local deathmatch instead.
                notice = "Servidor offline - deathmatch local";
                mode = MatchMode.Deathmatch;
                NexusStandoffHUD.ShowBanner("SERVIDOR OFFLINE - DEATHMATCH LOCAL", 2.5f);
            }
            else
            {
                visible = false;
                notice = "";
                if (useMobileShell && mobileShell != null)
                    mobileShell.gameObject.SetActive(false);
                Cursor.lockState = Application.isMobilePlatform ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = Application.isMobilePlatform;
                NexusStandoffHUD.ShowBanner("CONECTANDO AO SERVER...", 2f);
                return;
            }
        }

        // 342: Treino = alvos que nao atiram; resto atira.
        NexusBotAI.HoldFire = mode == MatchMode.Training;
        NexusBotAI.FreezeMovement = false;
        // 344 cada modo joga diferente de verdade:
        // DM rapido respawn/30, Defuse tatico sem respawn +
        // objetivo A/B, Squad aliados+respawn, Treino alvos.
        NexusBotAI.ModeAggression =
            mode == MatchMode.Defuse ? 0.85f :
            mode == MatchMode.Training ? 0.5f : 1.1f;
        PlayerPrefs.SetString("NEXUS_MODE",
            mode == MatchMode.Defuse ? "defuse" :
            mode == MatchMode.Squad ? "squad" :
            mode == MatchMode.Training ? "training" : "deathmatch");
        PlayerPrefs.Save();
        NexusDefuseObjective objective =
            FindAnyObjectByType<NexusDefuseObjective>();
        if (objective != null)
            objective.ActivateIfSelected();
        if (mode == MatchMode.Deathmatch || mode == MatchMode.Training)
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
            // 342: Defuse sem respawn (rodada); Squad com respawn.
            squad.StartMatch(mode == MatchMode.Squad);
            if (!squad.IsActive)
            {
                notice = "Nao foi possivel iniciar o Squad.";
                PauseGameplay();
                return;
            }
        }

        visible = false;
        notice = "";
        if (useMobileShell && mobileShell != null)
            mobileShell.gameObject.SetActive(false);
        Cursor.lockState = Application.isMobilePlatform ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = Application.isMobilePlatform;
        NexusStandoffHUD.ShowBanner(
            mode == MatchMode.Training ? "TREINO - ALVOS NAO ATIRAM" :
            mode == MatchMode.Defuse ? "DEFUSE - SEM RESPAWN, PLANTE NO A/B" :
            mode == MatchMode.Squad ? "COUNTER SQUAD - VOCE + 4 ALIADOS" :
            "TEAM DM - RESPAWN, PRIMEIRO A 30", 2.5f);
    }

    public void ReturnToLobby()
    {
        Time.timeScale = 1f;

        NexusNetClient net = FindObjectOfType<NexusNetClient>();
        if (net != null && (net.IsConnected || net.IsConnecting))
            net.Disconnect();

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

        if (character != null)
            character.Show();
        PauseGameplay();
        tab = Tab.Play;
        notice = "Voce voltou ao lobby.";
        visible = true;
        if (useMobileShell && mobileShell != null)
            mobileShell.gameObject.SetActive(true);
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

