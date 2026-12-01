using UnityEngine;

/// <summary>
/// Mobile-first lobby shell inspired by CoD Mobile / Standoff 2 / Free Fire.
/// The 3D operator stays centre screen; the UI is a thin overlay with big mode
/// cards, a large PLAY button and a bottom navigation bar. Login is untouched.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusMobileLobbyUI : MonoBehaviour
{
    private enum Tab { Play, Operators, Weapons, Store, Profile }

    private NexusLobbyUI owner;
    private NexusAccountService account;
    private NexusLobbyCharacter character;
    private GUIStyle title;
    private GUIStyle subtitle;
    private GUIStyle tiny;
    private GUIStyle cardTitle;
    private GUIStyle cardBody;
    private GUIStyle nav;
    private GUIStyle navSelected;
    private GUIStyle playStyle;
    private bool stylesReady;
    private Tab tab = Tab.Play;
    private int mode = 0; // 0 = DM, 1 = Squad, 2 = Online
    private string notice = "";

    private static readonly string[] ModeNames = { "DEATHMATCH", "SQUAD VS BOTS", "ONLINE" };
    private static readonly string[] ModeDesc =
    {
        "Combate livre contra bots",
        "Voce e aliados contra a IA",
        "Mata-mata com jogadores reais"
    };
    private static readonly string[] NavNames = { "JOGAR", "AGENTES", "ARMAS", "LOJA", "PERFIL" };

    public void Initialize(NexusLobbyUI lobby)
    {
        owner = lobby;
        account = NexusAccountService.Instance;
        character = FindObjectOfType<NexusLobbyCharacter>();
        if (character == null)
        {
            GameObject characterObject = new GameObject("NEXUS_Lobby_Character");
            character = characterObject.AddComponent<NexusLobbyCharacter>();
        }
        character.Show();
    }

    private void OnDestroy()
    {
        if (character != null)
            character.Hide();
    }

    private void EnsureStyles()
    {
        if (stylesReady)
            return;
        stylesReady = true;

        title = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 26, 22, 36),
            NexusVisualTheme.Text, TextAnchor.MiddleLeft);
        subtitle = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 60, 11, 16),
            NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false);
        tiny = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 84, 9, 12),
            NexusVisualTheme.Yellow, TextAnchor.MiddleLeft, false);
        cardTitle = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 34, 17, 25),
            NexusVisualTheme.Yellow, TextAnchor.MiddleLeft);
        cardBody = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 64, 11, 15),
            NexusVisualTheme.Text, TextAnchor.MiddleLeft, false);

        nav = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.Clamp(Screen.height / 66, 10, 14),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        nav.normal.textColor = NexusVisualTheme.Muted;
        navSelected = new GUIStyle(nav);
        navSelected.normal.textColor = NexusVisualTheme.Yellow;

        playStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.Clamp(Screen.height / 38, 20, 30),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        playStyle.normal.textColor = Color.white;
        playStyle.hover.textColor = Color.white;
    }

    private void OnGUI()
    {
        EnsureStyles();
        float w = Screen.width;
        float h = Screen.height;
        string playerName = account != null ? account.Username : "OPERADOR";

        // --- Top HUD bar ---
        float topH = Mathf.Clamp(h * 0.09f, 52f, 82f);
        Color old = GUI.color;
        GUI.color = new Color(0.01f, 0.02f, 0.03f, 0.72f);
        GUI.DrawTexture(new Rect(0f, 0f, w, topH), Texture2D.whiteTexture);
        GUI.color = old;

        float avatarSize = Mathf.Clamp(topH * 0.62f, 34f, 50f);
        Rect avatar = new Rect(14f, (topH - avatarSize) * 0.5f, avatarSize, avatarSize);
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(avatar, Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Ink;
        GUI.Label(avatar, playerName.Substring(0, 1).ToUpperInvariant(),
            NexusVisualTheme.Label(Mathf.Clamp(avatarSize * 0.5f, 16, 24), NexusVisualTheme.Ink, TextAnchor.MiddleCenter));
        GUI.color = old;

        GUI.Label(new Rect(avatar.xMax + 10f, avatar.y, w * 0.5f, avatarSize * 0.58f), playerName, title);
        GUI.Label(new Rect(avatar.xMax + 10f, avatar.y + avatarSize * 0.56f, w * 0.5f, avatarSize * 0.42f),
            "NEXUS ID  /  NIVEL " + NexusAccountProgression.Level, subtitle);

        GUI.Label(new Rect(w - 190f, avatar.y, 176f, avatarSize * 0.55f),
            "◆ " + (NexusMatchEconomy.Instance != null ? NexusMatchEconomy.Instance.Credits : 0),
            NexusVisualTheme.Label(13, NexusVisualTheme.Yellow, TextAnchor.MiddleRight));

        if (GUI.Button(new Rect(w - 58f, avatar.y + 2f, 44f, avatarSize - 4f), "⚙", nav))
            tab = Tab.Profile;

        // --- Centre content (operator is rendered behind by NexusLobbyCharacter) ---
        float bottomH = Mathf.Clamp(h * 0.17f, 92f, 140f);
        float contentTop = topH + 8f;
        float contentBottom = h - bottomH;

        if (tab == Tab.Play)
        {
            DrawPlay(contentTop, contentBottom, w);
        }
        else if (tab == Tab.Operators)
        {
            DrawLoadout(contentTop, contentBottom, w, "OPERADORES", false);
        }
        else if (tab == Tab.Weapons)
        {
            DrawLoadout(contentTop, contentBottom, w, "ARSENAL", true);
        }
        else if (tab == Tab.Store)
        {
            DrawInfoCard(contentTop, contentBottom, w, "LOJA",
                "SKINS E COSMETICOS", "EM BREVE", "NENHUMA COMPRA REAL HABILITADA");
        }
        else
        {
            DrawInfoCard(contentTop, contentBottom, w, "PERFIL",
                "ID  " + (account != null ? account.ShortPlayerID : "--"),
                "NIVEL  " + NexusAccountProgression.Level,
                NexusAccountProgression.RankName);
        }

        if (!string.IsNullOrEmpty(notice))
            GUI.Label(new Rect(12f, contentBottom - 22f, w - 24f, 20f), notice, subtitle);

        // --- Bottom navigation bar (mobile style) ---
        GUI.color = new Color(0.01f, 0.02f, 0.03f, 0.86f);
        GUI.DrawTexture(new Rect(0f, h - bottomH, w, bottomH), Texture2D.whiteTexture);
        GUI.color = old;

        float navY = h - bottomH + 6f;
        float navH = Mathf.Clamp(bottomH * 0.42f, 32f, 48f);
        float gap = 6f;
        float navW = (w - gap * (NavNames.Length + 1)) / NavNames.Length;
        for (int i = 0; i < NavNames.Length; i++)
        {
            Rect navRect = new Rect(gap + i * (navW + gap), navY, navW, navH);
            if (GUI.Button(navRect, NavNames[i], (int)tab == i ? navSelected : nav))
                tab = (Tab)i;
        }

        if (GUI.Button(new Rect(w - 150f, navY + navH + 6f, 138f, Mathf.Clamp(bottomH * 0.34f, 26f, 36f)),
            "SAIR DA CONTA", nav))
        {
            if (account != null) account.SignOut();
            Time.timeScale = 1f;
            Destroy(gameObject);
            GameObject gate = new GameObject("NexusAccountGate");
            gate.AddComponent<NexusAccountUI>();
        }
    }

    private void DrawPlay(float top, float bottom, float w)
    {
        float h = bottom - top;

        // Mode card - big, translucent, anchored low-left so the 3D operator stays visible.
        float cardW = Mathf.Min(w * 0.52f, 420f);
        float cardH = Mathf.Clamp(h * 0.30f, 110f, 190f);
        Rect card = new Rect(16f, bottom - cardH - 16f, cardW, cardH);
        NexusVisualTheme.DrawAngularPanel(card,
            new Color(0.02f, 0.04f, 0.05f, 0.86f), NexusVisualTheme.Yellow, 10f);

        GUI.Label(new Rect(card.x + 14f, card.y + 8f, card.width - 28f, 30f), ModeNames[mode], cardTitle);
        GUI.Label(new Rect(card.x + 14f, card.y + 40f, card.width - 28f, 26f), ModeDesc[mode], cardBody);

        float selectorY = card.y + card.height - 46f;
        float buttonW = (card.width - 36f) / 3f;
        for (int i = 0; i < 3; i++)
        {
            Rect modeRect = new Rect(card.x + 12f + i * (buttonW + 6f), selectorY, buttonW, 34f);
            if (GUI.Button(modeRect, i == 0 ? "DM" : (i == 1 ? "SQUAD" : "ONLINE"),
                i == mode ? navSelected : nav))
                mode = i;
        }

        // Large primary PLAY button - the signature element of mobile shooters.
        float playW = Mathf.Min(w * 0.40f, 300f);
        float playH = Mathf.Clamp(h * 0.13f, 58f, 86f);
        Rect play = new Rect(w - playW - 16f, bottom - playH - 20f, playW, playH);
        Color old = GUI.color;
        GUI.color = new Color(0.12f, 0.78f, 0.36f, 1f);
        GUI.DrawTexture(play, Texture2D.whiteTexture);
        GUI.color = old;
        if (GUI.Button(play, "PLAY", playStyle))
            StartMatch();
    }

    /// <summary>Interactive loadout: selecting a weapon calls the real weapon system.</summary>
    private void DrawLoadout(float top, float bottom, float w, string heading, bool weapons)
    {
        float h = bottom - top;
        Rect card = new Rect(16f, top + 12f, Mathf.Min(w - 32f, 560f), Mathf.Clamp(h * 0.66f, 220f, 380f));
        NexusVisualTheme.DrawAngularPanel(card,
            new Color(0.02f, 0.04f, 0.05f, 0.86f), NexusVisualTheme.Yellow, 10f);
        GUI.Label(new Rect(card.x + 16f, card.y + 10f, card.width - 32f, 34f), heading, cardTitle);

        string[] names = weapons
            ? new[] { "AKM  /  RIFLE", "PISTOLA", "AWP  /  SNIPER", "FACA  /  CORPO A CORPO" }
            : new[] { "NEXUS-01  RECRUTA", "NEXUS-02  SOLCADO", "NEXUS-03  ELITE" };
        string[] stats = weapons
            ? new[] { "34 dano  /  30 tiros", "40 dano  /  15 tiros", "100 dano  /  5 tiros", "55 dano  /  corpo a corpo" }
            : new[] { "Estilo tatico", "Estilo agressivo", "Estilo elite" };

        NexusWeaponSystem system = FindObjectOfType<NexusWeaponSystem>();
        float rowH = (card.height - 60f) / names.Length;
        for (int i = 0; i < names.Length; i++)
        {
            Rect row = new Rect(card.x + 12f, card.y + 46f + i * rowH, card.width - 24f, rowH - 4f);
            bool selected = weapons && system != null && system.CurrentIndex == i;
            Color old = GUI.color;
            GUI.color = selected ? new Color(1f, 0.82f, 0.08f, 0.20f) : new Color(1f, 1f, 1f, 0.06f);
            GUI.DrawTexture(row, Texture2D.whiteTexture);
            GUI.color = old;

            if (GUI.Button(row, GUIContent.none, GUIStyle.none) && weapons && system != null)
                system.SelectWeapon(i);

            GUI.Label(new Rect(row.x + 10f, row.y, row.width * 0.52f, row.height), names[i], cardBody);
            GUI.Label(new Rect(row.x + row.width * 0.54f, row.y, row.width * 0.44f, row.height), stats[i], tiny);
        }

        if (weapons)
        {
            Rect skin = new Rect(card.x + 12f, card.yMax - 46f, card.width - 24f, 38f);
            if (GUI.Button(skin, "SKIN DA ARMA: " + NexusWeaponSystem.CurrentSkinName, nav))
                NexusWeaponSystem.CycleSkin();
        }
    }

    private void DrawInfoCard(float top, float bottom, float w, string heading, string a, string b, string c)
    {
        float h = bottom - top;
        Rect card = new Rect(16f, top + 12f, Mathf.Min(w - 32f, 520f), Mathf.Clamp(h * 0.46f, 150f, 260f));
        NexusVisualTheme.DrawAngularPanel(card,
            new Color(0.02f, 0.04f, 0.05f, 0.86f), NexusVisualTheme.Yellow, 10f);
        GUI.Label(new Rect(card.x + 16f, card.y + 10f, card.width - 32f, 34f), heading, cardTitle);

        string[] rows = { a, b, c };
        float rowH = (card.height - 50f) / 3f;
        for (int i = 0; i < rows.Length; i++)
        {
            Rect row = new Rect(card.x + 12f, card.y + 44f + i * rowH, card.width - 24f, rowH - 4f);
            Color old = GUI.color;
            GUI.color = i == 0 ? new Color(1f, 0.82f, 0.08f, 0.16f) : new Color(1f, 1f, 1f, 0.06f);
            GUI.DrawTexture(row, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(row.x + 10f, row.y, row.width - 20f, row.height), rows[i], cardBody);
        }
    }

    private void StartMatch()
    {
        notice = "";
        if (owner != null)
            owner.LaunchMode(mode);
    }
}
