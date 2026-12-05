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

        fieldStyle = new GUIStyle(GUI.skin.textField)
        {
            fontSize = Mathf.Clamp(Screen.height / 58, 12, 16),
            alignment = TextAnchor.MiddleLeft
        };
        fieldStyle.normal.textColor = Color.white;
    }

    private void OnGUI()
    {
        EnsureStyles();
        Rect safe = Screen.safeArea;
        float safeY = Screen.height - safe.yMax;
        GUI.BeginGroup(new Rect(safe.x, safeY, safe.width, safe.height));
        float w = safe.width;
        float h = safe.height;
        string playerName = account != null ? account.Username : "OPERADOR";
        if (string.IsNullOrEmpty(playerName))
            playerName = "OPERADOR";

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
            NexusVisualTheme.Label(Mathf.Clamp(Mathf.RoundToInt(avatarSize * 0.5f), 16, 24), NexusVisualTheme.Ink, TextAnchor.MiddleCenter));
        GUI.color = old;

        float playerTextWidth = Mathf.Max(82f, w - avatar.xMax - 176f);
        GUI.Label(new Rect(avatar.xMax + 10f, avatar.y, playerTextWidth, avatarSize * 0.58f), playerName, title);
        GUI.Label(new Rect(avatar.xMax + 10f, avatar.y + avatarSize * 0.56f, playerTextWidth, avatarSize * 0.42f),
            "NEXUS ID  /  NIVEL " + NexusAccountProgression.Level, subtitle);

        GUI.Label(new Rect(w - 142f, avatar.y, 92f, avatarSize * 0.55f),
            "◆ " + (NexusMatchEconomy.Instance != null ? NexusMatchEconomy.Instance.Credits : 0),
            NexusVisualTheme.Label(13, NexusVisualTheme.Yellow, TextAnchor.MiddleRight));

        if (GUI.Button(new Rect(w - 46f, avatar.y + 2f, 40f, avatarSize - 4f), "⚙", nav))
            tab = Tab.Profile;

        // --- Centre content (operator is rendered behind by NexusLobbyCharacter) ---
        float bottomH = Mathf.Clamp(h * (h > w ? 0.145f : 0.205f), 112f, 154f);
        float contentTop = topH + 8f;
        float contentBottom = h - bottomH;

        if (tab == Tab.Play)
        {
            DrawPlay(contentTop, contentBottom, w);
        }
        else if (tab == Tab.Operators)
        {
            DrawOperators(contentTop, contentBottom, w);
        }
        else if (tab == Tab.Weapons)
        {
            DrawWeapons(contentTop, contentBottom, w);
        }
        else if (tab == Tab.Store)
        {
            DrawStore(contentTop, contentBottom, w);
        }
        else
        {
            DrawProfile(contentTop, contentBottom, w);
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

        if (GUI.Button(new Rect(w - 150f, navY + navH + 5f, 138f, Mathf.Clamp(bottomH * 0.28f, 32f, 38f)),
            "SAIR DA CONTA", nav))
        {
            if (account != null) account.SignOut();
            Time.timeScale = 1f;
            Destroy(gameObject);
            GameObject gate = new GameObject("NexusAccountGate");
            gate.AddComponent<NexusAccountUI>();
        }
        GUI.EndGroup();
    }

    private void DrawPlay(float top, float bottom, float w)
    {
        float h = bottom - top;
        bool portrait = Screen.height > Screen.width;
        float margin = Mathf.Clamp(Mathf.Min(w, h) * 0.035f, 14f, 26f);
        float cardW = portrait ? w - margin * 2f : Mathf.Min(w * 0.36f, 470f);
        float cardH = portrait ? Mathf.Clamp(h * 0.30f, 156f, 220f) : Mathf.Clamp(h * 0.68f, 126f, 174f);
        float cardY = portrait
            ? Mathf.Max(top + 8f, bottom - cardH - Mathf.Clamp(h * 0.13f, 62f, 84f) - 12f - margin)
            : Mathf.Max(top + 8f, bottom - cardH - margin);

        // The operator remains visible; match selection stays low-left.
        Rect card = new Rect(margin, cardY, cardW, cardH);
        NexusVisualTheme.DrawAngularPanel(card,
            new Color(0.02f, 0.04f, 0.05f, 0.86f), NexusVisualTheme.Yellow, 10f);

        GUI.Label(new Rect(card.x + 14f, card.y + 8f, card.width - 28f, 24f), "MODO DE JOGO", tiny);
        GUI.Label(new Rect(card.x + 14f, card.y + 32f, card.width - 28f, 30f), ModeNames[mode], cardTitle);
        GUI.Label(new Rect(card.x + 14f, card.y + 62f, card.width - 28f, 28f), ModeDesc[mode], cardBody);

        float selectorY = card.yMax - 52f;
        float buttonW = (card.width - 36f) / 3f;
        for (int i = 0; i < 3; i++)
        {
            Rect modeRect = new Rect(card.x + 12f + i * (buttonW + 6f), selectorY, buttonW, 42f);
            if (GUI.Button(modeRect, i == 0 ? "DM" : (i == 1 ? "SQUAD" : "ONLINE"),
                i == mode ? navSelected : nav))
                mode = i;
        }

        // Large primary PLAY button - the signature element of mobile shooters.
        float playW = portrait ? w - margin * 2f : Mathf.Min(w * 0.31f, 440f);
        float playH = Mathf.Clamp(h * (portrait ? 0.13f : 0.22f), 62f, 84f);
        Rect play = portrait
            ? new Rect(margin, card.yMax + 12f, playW, playH)
            : new Rect(w - playW - margin, bottom - playH - margin, playW, playH);
        Color old = GUI.color;
        GUI.color = new Color(0.12f, 0.78f, 0.36f, 1f);
        GUI.DrawTexture(play, Texture2D.whiteTexture);
        GUI.color = old;
        if (GUI.Button(play, "PLAY", playStyle))
            StartMatch();
    }

    /// <summary>Large card with icon, title, description and an optional action button.</summary>
    private void DrawBigCard(Rect rect, string icon, string heading, string body, string action = "", System.Action onClick = null)
    {
        NexusVisualTheme.DrawAngularPanel(rect,
            new Color(0.02f, 0.04f, 0.05f, 0.88f), NexusVisualTheme.Yellow, 12f);

        float iconSize = Mathf.Min(rect.height * 0.52f, 62f);
        Rect iconRect = new Rect(rect.x + 14f, rect.y + (rect.height - iconSize) * 0.5f, iconSize, iconSize);
        Color old = GUI.color;
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(iconRect, Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Ink;
        GUI.Label(iconRect, icon, NexusVisualTheme.Label(Mathf.Clamp(Mathf.RoundToInt(iconSize * 0.45f), 16, 28),
            NexusVisualTheme.Ink, TextAnchor.MiddleCenter));
        GUI.color = old;

        float textX = iconRect.xMax + 14f;
        float textW = rect.width - (textX - rect.x) - 14f;
        GUI.Label(new Rect(textX, rect.y + 10f, textW, 30f), heading, cardTitle);
        GUI.Label(new Rect(textX, rect.y + 40f, textW, rect.height - 50f), body, cardBody);

        if (!string.IsNullOrEmpty(action))
        {
            Rect actionRect = new Rect(rect.xMax - 130f, rect.yMax - 44f, 118f, 34f);
            if (GUI.Button(actionRect, action, navSelected) && onClick != null)
                onClick();
        }
    }

    private void DrawOperators(float top, float bottom, float w)
    {
        float h = bottom - top;
        float gap = 10f;
        float cardH = (h - gap * 2f) / 3f;
        float x = 16f;
        float cardW = Mathf.Min(w - 32f, 560f);

        DrawBigCard(new Rect(x, top + 8f, cardW, cardH), "01", "NEXUS-01  RECRUTA",
            "Agente de entrada  /  equilibrado", "");
        DrawBigCard(new Rect(x, top + 8f + cardH + gap, cardW, cardH), "02", "NEXUS-02  SOLCADO",
            "Combate proximo  /  agressivo", "");
        DrawBigCard(new Rect(x, top + 8f + (cardH + gap) * 2f, cardW, cardH), "03", "NEXUS-03  ELITE",
            "Precisao e tatica  /  elite", "");
    }

    private void DrawWeapons(float top, float bottom, float w)
    {
        float h = bottom - top;
        float gap = 8f;
        float cardH = (h - gap * 3f) / 4f;
        float x = 16f;
        float cardW = Mathf.Min(w - 32f, 560f);

        DrawBigCard(new Rect(x, top + 6f, cardW, cardH), "AK", "AKM  /  RIFLE",
            "34 dano  /  30 tiros  /  medio alcance", "");
        DrawBigCard(new Rect(x, top + 6f + (cardH + gap), cardW, cardH), "PS", "PISTOLA",
            "40 dano  /  15 tiros  /  curta distancia", "");
        DrawBigCard(new Rect(x, top + 6f + (cardH + gap) * 2f, cardW, cardH), "AW", "AWP  /  SNIPER",
            "100 dano  /  5 tiros  /  longo alcance", "");
        DrawBigCard(new Rect(x, top + 6f + (cardH + gap) * 3f, cardW, cardH), "FK", "FACA",
            "55 dano  /  corpo a corpo", "");
    }

    private void DrawStore(float top, float bottom, float w)
    {
        float h = bottom - top;
        float x = 16f;
        float cardW = Mathf.Min(w - 32f, 560f);
        DrawBigCard(new Rect(x, top + 8f, cardW, h * 0.42f), "$", "LOJA DE OPERACAO",
            "Skins de armas, uniformes e itens cosmeticos em atualizacao futura.", "");
        DrawBigCard(new Rect(x, top + 16f + h * 0.42f, cardW, h * 0.42f), "!!", "PASSE DE BATALHA",
            "Temporadas e recompensas planejadas. Seu nivel evolui independente.", "");
    }

    private void DrawProfile(float top, float bottom, float w)
    {
        float h = bottom - top;
        float x = 16f;
        float cardW = Mathf.Min(w - 32f, 560f);
        string id = account != null ? account.ShortPlayerID : "--";
        string status = account != null && account.IsGuest ? "CONVIDADO" : "CONTA VINCULADA";
        DrawBigCard(new Rect(x, top + 8f, cardW, h * 0.34f), "@", "PERFIL DO OPERADOR",
            "ID  " + id + "   /   " + (account != null ? account.Username : "OPERADOR") + "   /   " + status, "");
        DrawBigCard(new Rect(x, top + 12f + h * 0.34f, cardW, h * 0.24f), "LV", "CARREIRA",
            "NIVEL  " + NexusAccountProgression.Level + "   /   " + NexusAccountProgression.RankName, "");

        float y = top + 20f + h * 0.58f;
        if (account != null && account.IsGuest)
        {
            NexusVisualTheme.DrawAngularPanel(new Rect(x, y, cardW, h * 0.26f),
                new Color(0.02f, 0.04f, 0.05f, 0.86f), NexusVisualTheme.Yellow, 10f);
            GUI.Label(new Rect(x + 12f, y + 6f, cardW - 24f, 22f),
                "VINCULAR CONTA (mantem seu progresso)", cardTitle);
            float half = (cardW - 36f) * 0.5f;
            if (GUI.Button(new Rect(x + 12f, y + 32f, half, 34f), "VINCULAR GOOGLE", navSelected))
                _ = LinkAccountGoogle();
            if (GUI.Button(new Rect(x + 24f + half, y + 32f, half, 34f), "VINCULAR E-MAIL", navSelected))
                linkEmailMode = !linkEmailMode;
            if (linkEmailMode)
            {
                linkEmail = GUI.TextField(new Rect(x + 12f, y + 72f, cardW - 24f, 30f), linkEmail, fieldStyle);
                linkPassword = GUI.PasswordField(new Rect(x + 12f, y + 104f, cardW - 24f, 30f), linkPassword, '*', fieldStyle);
                if (GUI.Button(new Rect(x + 12f, y + 138f, cardW - 24f, 32f), "CONFIRMAR VINCULACAO", navSelected))
                    _ = LinkAccountEmail();
                if (!string.IsNullOrEmpty(linkNotice))
                    GUI.Label(new Rect(x + 12f, y + 172f, cardW - 24f, 20f), linkNotice, tiny);
            }
            else if (!string.IsNullOrEmpty(linkNotice))
            {
                GUI.Label(new Rect(x + 12f, y + 70f, cardW - 24f, 20f), linkNotice, tiny);
            }
        }

        // Live HUD/button adjustment, available right here in the lobby.
        NexusVisualTheme.DrawAngularPanel(new Rect(x, bottom - 60f, cardW, 46f),
            new Color(0.02f, 0.04f, 0.05f, 0.86f), NexusVisualTheme.Yellow, 8f);
        NexusMobileControls.DrawSizeControls(new Rect(x + 10f, bottom - 54f, cardW - 20f, 34f));
    }

    private string linkEmail = "";
    private string linkPassword = "";
    private string linkNotice = "";
    private bool linkEmailMode;
    private GUIStyle fieldStyle;

    private async System.Threading.Tasks.Task LinkAccountGoogle()
    {
        if (account == null) return;
        linkNotice = "Vinculando Google...";
        string error = await account.LinkGoogle();
        linkNotice = string.IsNullOrEmpty(error) ? "Conta vinculada ao Google!" : error;
    }

    private async System.Threading.Tasks.Task LinkAccountEmail()
    {
        if (account == null) return;
        linkNotice = "Vinculando e-mail...";
        string error = await account.LinkEmailPassword(linkEmail, linkPassword);
        linkNotice = string.IsNullOrEmpty(error) ? "Conta vinculada ao e-mail!" : error;
        if (string.IsNullOrEmpty(error)) linkEmailMode = false;
    }

    private void StartMatch()
    {
        notice = "";
        if (owner != null)
            owner.LaunchMode(mode);
    }
}
