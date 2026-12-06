using UnityEngine;

/// <summary>
/// Mobile-first lobby shell inspired by CoD Mobile / Standoff 2 / Free Fire.
/// The 3D operator stays centre screen; the UI is a thin overlay with big mode
/// cards, a large PLAY button and a bottom navigation bar. Login is untouched.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusMobileLobbyUI : MonoBehaviour
{
    private enum Tab { Play, Weapons, Characters, Events, Store, Pass, Missions, Profile, Settings }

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
    private bool editingHud;
    private bool modeSelectionOpen;
    private Tab tab = Tab.Play;
    private int mode = 0; // 0 = DM, 1 = Squad, 2 = Online
    private string notice = "";

    private static readonly string[] ModeNames = { "TEAM DEATHMATCH", "COUNTER SQUAD", "ONLINE" };
    private static readonly string[] ModeDesc =
    {
        "Combate por equipes contra operadores controlados pela IA",
        "EM BREVE",
        "EM BREVE"
    };
    private static readonly string[] NavNames = { "ARMAS", "PERSONAGENS", "EVENTOS", "LOJA", "PASSE" };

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

        int shortSide = Mathf.Min(Screen.width, Screen.height);
        title = NexusVisualTheme.Label(Mathf.Clamp(shortSide / 22, 22, 34),
            NexusVisualTheme.Text, TextAnchor.MiddleLeft);
        subtitle = NexusVisualTheme.Label(Mathf.Clamp(shortSide / 34, 13, 18),
            NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false);
        tiny = NexusVisualTheme.Label(Mathf.Clamp(shortSide / 42, 11, 14),
            NexusVisualTheme.Cyan, TextAnchor.MiddleLeft, false);
        cardTitle = NexusVisualTheme.Label(Mathf.Clamp(shortSide / 25, 18, 26),
            NexusVisualTheme.Cyan, TextAnchor.MiddleLeft);
        cardBody = NexusVisualTheme.Label(Mathf.Clamp(shortSide / 36, 13, 17),
            NexusVisualTheme.Text, TextAnchor.MiddleLeft, false);

        nav = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.Clamp(shortSide / 24, 16, 22),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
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
        if (character != null)
            character.SetPresentationActive(tab == Tab.Play);
        Rect safe = Screen.safeArea;
        float safeY = Screen.height - safe.yMax;
        GUI.BeginGroup(new Rect(safe.x, safeY, safe.width, safe.height));
        float w = safe.width;
        float h = safe.height;
        bool portrait = h > w;
        float topH = Mathf.Clamp(h * 0.17f, 72f, 86f);
        // Keep the bottom navigation comfortably tappable on compact landscape phones.
        float bottomH = Mathf.Clamp(h * 0.18f, 76f, 88f);
        string playerName = account != null ? account.Username : "OPERADOR";
        if (string.IsNullOrEmpty(playerName)) playerName = "OPERADOR";

        DrawHeader(w, topH, playerName);
        DrawTeamColumn(w, topH, h, bottomH);

        if (tab == Tab.Play)
        {
            DrawPlay(topH + 6f, h - bottomH - 4f, w);
        }
        else
        {
            float contentX = w * 0.205f;
            float contentWidth = Mathf.Max(180f, w * 0.77f);
            float contentHeight = Mathf.Max(100f, h - topH - bottomH - 14f);
            GUI.BeginGroup(new Rect(contentX, topH + 6f, contentWidth, contentHeight));
            if (tab == Tab.Weapons) DrawWeapons(0f, contentHeight, contentWidth);
            else if (tab == Tab.Characters) DrawOperators(0f, contentHeight, contentWidth);
            else if (tab == Tab.Events) DrawEvents(0f, contentHeight, contentWidth);
            else if (tab == Tab.Store) DrawStore(0f, contentHeight, contentWidth);
            else if (tab == Tab.Pass) DrawBattlePass(0f, contentHeight, contentWidth);
            else if (tab == Tab.Missions) DrawMissions(0f, contentHeight, contentWidth);
            else if (tab == Tab.Profile) DrawProfile(0f, contentHeight, contentWidth);
            else DrawSettings(0f, contentHeight, contentWidth);
            GUI.EndGroup();
        }

        DrawBottomStatus(w, h, bottomH);
        if (!string.IsNullOrEmpty(notice))
            GUI.Label(new Rect(100f, h - bottomH - 24f, Mathf.Max(120f, w - 220f), 20f), notice, subtitle);
        GUI.EndGroup();
    }

    private static Texture2D CreateAvatarFrame()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "NEXUS_Menu_Avatar_Frame";
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                pixels[y * size + x] = distance > 0.49f
                    ? new Color(0f, 0f, 0f, 0f)
                    : distance > 0.41f
                        ? NexusVisualTheme.Yellow
                        : new Color(0.025f, 0.075f, 0.09f, 1f);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }


    private static Texture2D CreateIconCircleTexture()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "NEXUS_UI_Icon_Circle";
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01((size * 0.46f - distance) * 1.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static void DrawVectorLine(Vector2 from, Vector2 to, float thickness, Color color)
    {
        Vector2 delta = to - from;
        Vector2 center = (from + to) * 0.5f;
        Rect line = new Rect(center.x - delta.magnitude * 0.5f,
            center.y - thickness * 0.5f, delta.magnitude, thickness);
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, center);
        GUI.color = color;
        GUI.DrawTexture(line, Texture2D.whiteTexture);
        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }

    private static void DrawIconCircle(Rect rect, Color color)
    {
        if (iconCircleTexture == null)
            iconCircleTexture = CreateIconCircleTexture();
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, iconCircleTexture);
        GUI.color = old;
    }

    // Lightweight IMGUI vector icons avoid missing-font squares on iOS/Android.
    private static void DrawNavIcon(Rect rect, int kind, Color color)
    {
        Vector2 c = rect.center;
        float unit = Mathf.Min(rect.width, rect.height) * 0.42f;
        float t = Mathf.Max(2f, unit * 0.105f);
        if (kind == 0) // rifle
        {
            DrawVectorLine(c + new Vector2(-unit * 0.78f, unit * 0.50f),
                c + new Vector2(unit * 0.70f, -unit * 0.42f), t, color);
            DrawVectorLine(c + new Vector2(-unit * 0.12f, unit * 0.10f),
                c + new Vector2(-unit * 0.48f, unit * 0.78f), t, color);
            DrawVectorLine(c + new Vector2(unit * 0.44f, -unit * 0.26f),
                c + new Vector2(unit * 0.78f, -unit * 0.58f), t, color);
        }
        else if (kind == 1) // operator
        {
            DrawIconCircle(new Rect(c.x - unit * 0.25f, c.y - unit * 0.84f,
                unit * 0.50f, unit * 0.50f), color);
            DrawVectorLine(c + new Vector2(-unit * 0.72f, unit * 0.70f),
                c + new Vector2(-unit * 0.52f, unit * 0.05f), t, color);
            DrawVectorLine(c + new Vector2(-unit * 0.52f, unit * 0.05f),
                c + new Vector2(unit * 0.52f, unit * 0.05f), t, color);
            DrawVectorLine(c + new Vector2(unit * 0.52f, unit * 0.05f),
                c + new Vector2(unit * 0.72f, unit * 0.70f), t, color);
            DrawVectorLine(c + new Vector2(-unit * 0.45f, unit * 0.38f),
                c + new Vector2(unit * 0.45f, unit * 0.38f), t, color);
        }
        else if (kind == 2) // store bag
        {
            DrawVectorLine(c + new Vector2(-unit * 0.62f, -unit * 0.18f),
                c + new Vector2(unit * 0.62f, -unit * 0.18f), t, color);
            DrawVectorLine(c + new Vector2(-unit * 0.62f, -unit * 0.18f),
                c + new Vector2(-unit * 0.48f, unit * 0.70f), t, color);
            DrawVectorLine(c + new Vector2(unit * 0.62f, -unit * 0.18f),
                c + new Vector2(unit * 0.48f, unit * 0.70f), t, color);
            DrawVectorLine(c + new Vector2(-unit * 0.48f, unit * 0.70f),
                c + new Vector2(unit * 0.48f, unit * 0.70f), t, color);
            DrawVectorLine(c + new Vector2(-unit * 0.32f, -unit * 0.18f),
                c + new Vector2(-unit * 0.12f, -unit * 0.66f), t, color);
            DrawVectorLine(c + new Vector2(unit * 0.32f, -unit * 0.18f),
                c + new Vector2(unit * 0.12f, -unit * 0.66f), t, color);
        }
        else if (kind == 3) // events / spark
        {
            DrawVectorLine(c + new Vector2(0f, -unit), c + new Vector2(0f, unit), t, color);
            DrawVectorLine(c + new Vector2(-unit, 0f), c + new Vector2(unit, 0f), t, color);
            DrawVectorLine(c + new Vector2(-unit * 0.68f, -unit * 0.68f),
                c + new Vector2(unit * 0.68f, unit * 0.68f), t, color);
            DrawVectorLine(c + new Vector2(-unit * 0.68f, unit * 0.68f),
                c + new Vector2(unit * 0.68f, -unit * 0.68f), t, color);
        }
        else // missions / checklist
        {
            for (int row = 0; row < 3; row++)
            {
                float y = c.y - unit * 0.62f + row * unit * 0.62f;
                DrawVectorLine(new Vector2(c.x - unit * 0.78f, y),
                    new Vector2(c.x - unit * 0.58f, y + unit * 0.20f), t, color);
                DrawVectorLine(new Vector2(c.x - unit * 0.58f, y + unit * 0.20f),
                    new Vector2(c.x - unit * 0.35f, y - unit * 0.18f), t, color);
                DrawVectorLine(new Vector2(c.x - unit * 0.12f, y),
                    new Vector2(c.x + unit * 0.78f, y), t, color);
            }
        }
    }

    private static void DrawHeaderVectorIcon(Rect rect, bool settings)
    {
        Vector2 c = rect.center + new Vector2(0f, -2f);
        Color color = NexusVisualTheme.Text;
        float unit = 15f;
        float t = 2.2f;
        if (!settings) // envelope
        {
            Rect frame = new Rect(c.x - 13f, c.y - 9f, 26f, 18f);
            DrawVectorLine(new Vector2(frame.x, frame.y), new Vector2(frame.xMax, frame.y), t, color);
            DrawVectorLine(new Vector2(frame.x, frame.y), new Vector2(frame.x, frame.yMax), t, color);
            DrawVectorLine(new Vector2(frame.xMax, frame.y), new Vector2(frame.xMax, frame.yMax), t, color);
            DrawVectorLine(new Vector2(frame.x, frame.yMax), new Vector2(frame.xMax, frame.yMax), t, color);
            DrawVectorLine(new Vector2(frame.x, frame.y), c, t, color);
            DrawVectorLine(new Vector2(frame.xMax, frame.y), c, t, color);
        }
        else // settings gear
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                DrawVectorLine(c + direction * 8f, c + direction * unit, 3f, color);
            }
            DrawIconCircle(new Rect(c.x - 8f, c.y - 8f, 16f, 16f), color);
            Color old = GUI.color;
            GUI.color = NexusVisualTheme.Panel;
            if (iconCircleTexture == null) iconCircleTexture = CreateIconCircleTexture();
            GUI.DrawTexture(new Rect(c.x - 3.5f, c.y - 3.5f, 7f, 7f), iconCircleTexture);
            GUI.color = old;
        }
    }

    private static void DrawCurrencyMark(Rect rect, bool gem)
    {
        Vector2 c = rect.center;
        Color color = gem ? NexusVisualTheme.Cyan : NexusVisualTheme.DeepYellow;
        if (!gem)
        {
            DrawIconCircle(new Rect(c.x - 8f, c.y - 8f, 16f, 16f), color);
            DrawVectorLine(new Vector2(c.x, c.y - 5f), new Vector2(c.x, c.y + 5f), 1.8f, NexusVisualTheme.Ink);
        }
        else
        {
            DrawVectorLine(new Vector2(c.x, c.y - 9f), new Vector2(c.x + 7f, c.y), 2f, color);
            DrawVectorLine(new Vector2(c.x + 7f, c.y), new Vector2(c.x, c.y + 9f), 2f, color);
            DrawVectorLine(new Vector2(c.x, c.y + 9f), new Vector2(c.x - 7f, c.y), 2f, color);
            DrawVectorLine(new Vector2(c.x - 7f, c.y), new Vector2(c.x, c.y - 9f), 2f, color);
        }
    }
    private void DrawHeader(float width, float height, string playerName)
    {
        Color previous = GUI.color;
        GUI.color = new Color(0.008f, 0.022f, 0.035f, 0.94f);
        GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = previous;

        Rect profile = new Rect(10f, 7f, Mathf.Min(286f, width * 0.46f), height - 14f);
        NexusVisualTheme.DrawAngularPanel(profile, new Color(0.018f, 0.045f, 0.060f, 0.96f),
            new Color(0.20f, 0.58f, 0.64f, 0.78f), 12f);
        Rect avatar = new Rect(profile.x + 9f, profile.y + 5f, 48f, 48f);
        if (avatarFrameTexture == null) avatarFrameTexture = CreateAvatarFrame();
        GUI.color = Color.white;
        GUI.DrawTexture(avatar, avatarFrameTexture);
        GUI.Label(avatar, playerName.Substring(0, 1).ToUpperInvariant(),
            NexusVisualTheme.Label(20, Color.white, TextAnchor.MiddleCenter));
        GUI.color = previous;

        float textX = avatar.xMax + 10f;
        float textW = profile.width - (textX - profile.x) - 10f;
        Rect nameRect = new Rect(textX, profile.y + 4f, textW, 22f);
        GUI.Label(nameRect, playerName.ToUpperInvariant(),
            FitLabel(playerName.ToUpperInvariant(), textW, 16, 12, NexusVisualTheme.Text, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(textX, profile.y + 26f, textW, 16f),
            "NÍVEL " + NexusAccountProgression.Level + "  /  " + NexusAccountProgression.RankName,
            NexusVisualTheme.Label(12, NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false));

        Rect xpBack = new Rect(textX, profile.yMax - 11f, Mathf.Max(50f, textW), 6f);
        GUI.color = new Color(0.22f, 0.25f, 0.27f, 1f);
        GUI.DrawTexture(xpBack, Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(new Rect(xpBack.x, xpBack.y,
            xpBack.width * Mathf.Clamp01(NexusAccountProgression.LevelProgress), xpBack.height), Texture2D.whiteTexture);
        GUI.color = previous;
        if (GUI.Button(profile, GUIContent.none, GUIStyle.none))
        {
            tab = Tab.Profile;
            if (Application.isMobilePlatform) Handheld.Vibrate();
        }

        float actionSize = 52f;
        float actionGap = 9f;
        float right = width - 10f;
        Rect settings = new Rect(right - actionSize, 10f, actionSize, 52f);
        Rect mail = new Rect(settings.x - actionGap - actionSize, 10f, actionSize, 52f);
        float currencyRight = mail.x - 8f;
        Rect gems = new Rect(currencyRight - 88f, 12f, 84f, 48f);
        Rect credits = new Rect(gems.x - 94f, 12f, 90f, 48f);
        NexusVisualTheme.DrawAngularPanel(credits, new Color(0.025f, 0.065f, 0.095f, 0.94f),
            new Color(0.50f, 0.39f, 0.15f, 0.78f), 8f);
        DrawCurrencyMark(new Rect(credits.x + 5f, credits.y + 14f, 20f, 20f), false);
        GUI.Label(new Rect(credits.x + 26f, credits.y + 2f, credits.width - 29f, credits.height - 4f),
            "MOEDAS  +", NexusVisualTheme.Label(12, NexusVisualTheme.DeepYellow, TextAnchor.MiddleCenter));
        if (GUI.Button(credits, GUIContent.none, GUIStyle.none))
        { tab = Tab.Store; if (Application.isMobilePlatform) Handheld.Vibrate(); }
        NexusVisualTheme.DrawAngularPanel(gems, new Color(0.025f, 0.065f, 0.095f, 0.94f),
            new Color(0.12f, 0.48f, 0.65f, 0.78f), 8f);
        DrawCurrencyMark(new Rect(gems.x + 5f, gems.y + 14f, 20f, 20f), true);
        GUI.Label(new Rect(gems.x + 25f, gems.y + 2f, gems.width - 27f, gems.height - 4f),
            "GEMAS  +", NexusVisualTheme.Label(12, NexusVisualTheme.Cyan, TextAnchor.MiddleCenter));
        if (GUI.Button(gems, GUIContent.none, GUIStyle.none))
        { tab = Tab.Store; if (Application.isMobilePlatform) Handheld.Vibrate(); }
        DrawHeaderButton(mail, "✉", "CORREIO", () => notice = "CORREIO  /  Nenhuma mensagem nova.");
        DrawHeaderButton(settings, "⚙", "CONFIG", () => tab = Tab.Settings);
    }
    private void DrawHeaderButton(Rect rect, string icon, string label, System.Action action)
    {
        NexusVisualTheme.DrawAngularPanel(rect, new Color(0.018f, 0.043f, 0.058f, 0.96f),
            new Color(0.38f, 0.48f, 0.52f, 0.75f), 8f);
        DrawHeaderVectorIcon(new Rect(rect.x + 6f, rect.y + 2f, rect.width - 12f, 34f),
            label == "CONFIG");
        GUI.Label(new Rect(rect.x + 1f, rect.yMax - 17f, rect.width - 2f, 13f), label,
            NexusVisualTheme.Label(9, NexusVisualTheme.Muted, TextAnchor.MiddleCenter));
        if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
        {
            action();
            if (Application.isMobilePlatform) Handheld.Vibrate();
        }
    }
    private void DrawTeamColumn(float width, float top, float height, float bottomBarHeight)
    {
        float columnWidth = Mathf.Clamp(width * 0.21f, 148f, 190f);
        float available = height - top - bottomBarHeight - 16f;
        float x = 10f;
        float y = top + 10f;
        float panelHeight = Mathf.Min(available - 8f, 218f);
        panelHeight = Mathf.Max(178f, panelHeight);
        Rect panel = new Rect(x, y, columnWidth, panelHeight);
        NexusVisualTheme.DrawAngularPanel(panel, new Color(0.025f, 0.065f, 0.095f, 0.94f),
            new Color(0.20f, 0.55f, 0.65f, 0.78f), 12f);
        GUI.Label(new Rect(panel.x + 10f, panel.y + 3f, panel.width - 20f, 22f), "EQUIPE",
            NexusVisualTheme.Label(14, NexusVisualTheme.Cyan, TextAnchor.MiddleLeft));

        float inviteHeight = 48f;
        float gridGap = panelHeight < 200f ? 6f : 8f;
        float slotSize = Mathf.Min(58f, (panel.width - 30f) * 0.5f,
            (panel.height - 26f - inviteHeight - gridGap - 2f) * 0.5f);
        slotSize = Mathf.Max(48f, slotSize);
        float gridWidth = slotSize * 2f + gridGap;
        float gridX = panel.x + (panel.width - gridWidth) * 0.5f;
        float gridY = panel.y + 26f;
        for (int i = 0; i < 4; i++)
        {
            int col = i % 2;
            int row = i / 2;
            Rect slot = new Rect(gridX + col * (slotSize + gridGap), gridY + row * (slotSize + gridGap),
                slotSize, slotSize);
            NexusVisualTheme.DrawAngularPanel(slot, new Color(0.035f, 0.09f, 0.12f, 0.94f),
                new Color(0.15f, 0.34f, 0.42f, 0.68f), 7f);
            float avatarSize = Mathf.Min(38f, slotSize - 10f);
            Rect avatar = new Rect(slot.center.x - avatarSize * 0.5f, slot.y + 2f, avatarSize, avatarSize);
            if (avatarFrameTexture == null) avatarFrameTexture = CreateAvatarFrame();
            GUI.DrawTexture(avatar, avatarFrameTexture);
            GUI.Label(avatar, i == 0 ? "1" : "+",
                NexusVisualTheme.Label(i == 0 ? 16 : 21, i == 0 ? Color.white : NexusVisualTheme.Cyan,
                    TextAnchor.MiddleCenter));
            GUI.Label(new Rect(slot.x + 1f, slot.yMax - 15f, slot.width - 2f, 12f),
                i == 0 ? "VOCÊ" : "VAGA",
                NexusVisualTheme.Label(10, i == 0 ? NexusVisualTheme.Text : NexusVisualTheme.Muted,
                    TextAnchor.MiddleCenter));
            if (i > 0 && GUI.Button(slot, GUIContent.none, GUIStyle.none))
            {
                notice = "Convites de equipe  /  EM BREVE";
                if (Application.isMobilePlatform) Handheld.Vibrate();
            }
        }

        Rect invite = new Rect(panel.x + 9f, panel.yMax - inviteHeight - 3f,
            panel.width - 18f, inviteHeight);
        if (GUI.Button(invite, "＋  CONVIDAR AMIGOS", navSelected))
        {
            notice = "Convites de equipe  /  EM BREVE";
            if (Application.isMobilePlatform) Handheld.Vibrate();
        }
        GUI.Label(new Rect(panel.x + 8f, panel.yMax + 5f, panel.width - 16f, 20f),
            "●  OFFLINE", NexusVisualTheme.Label(11, NexusVisualTheme.Red, TextAnchor.MiddleLeft));
    }


    private void DrawBottomStatus(float width, float height, float barHeight)
    {
        Color previous = GUI.color;
        GUI.color = new Color(0.008f, 0.025f, 0.045f, 0.97f);
        GUI.DrawTexture(new Rect(0f, height - barHeight, width, barHeight), Texture2D.whiteTexture);
        GUI.color = previous;

        string[] labels = { "ARMAS", "PERSONAGENS", "LOJA", "EVENTOS", "MISSÕES" };
        Tab[] tabs = { Tab.Weapons, Tab.Characters, Tab.Store, Tab.Events, Tab.Missions };
        float gap = 8f;
        float side = 10f;
        float itemWidth = (width - side * 2f - gap * 4f) / 5f;
        for (int i = 0; i < labels.Length; i++)
        {
            Rect rect = new Rect(side + i * (itemWidth + gap), height - barHeight + 4f,
                itemWidth, barHeight - 8f);
            bool selected = tab == tabs[i];
            Color fill = selected ? new Color(0.13f, 0.10f, 0.07f, 0.98f) :
                new Color(0.025f, 0.065f, 0.095f, 0.92f);
            Color edge = selected ? NexusVisualTheme.Yellow : new Color(0.12f, 0.30f, 0.39f, 0.78f);
            NexusVisualTheme.DrawAngularPanel(rect, fill, edge, 9f);
            Color iconColor = selected ? NexusVisualTheme.Yellow : NexusVisualTheme.Cyan;
            DrawNavIcon(new Rect(rect.center.x - 18f, rect.y + 3f, 36f, 32f), i, iconColor);
            GUI.Label(new Rect(rect.x + 2f, rect.yMax - 23f, rect.width - 4f, 20f), labels[i],
                FitLabel(labels[i], rect.width - 8f, 13, 10,
                    selected ? Color.white : NexusVisualTheme.Muted, TextAnchor.MiddleCenter));
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                tab = tabs[i];
                if (Application.isMobilePlatform) Handheld.Vibrate();
            }
        }
    }

    private static GUIStyle FitLabel(string value, float width, int preferredSize, int minimumSize,
        Color color, TextAnchor anchor)
    {
        for (int size = preferredSize; size >= minimumSize; size--)
        {
            GUIStyle style = NexusVisualTheme.Label(size, color, anchor);
            if (style.CalcSize(new GUIContent(value)).x <= Mathf.Max(1f, width - 4f))
                return style;
        }
        return NexusVisualTheme.Label(minimumSize, color, anchor);
    }
    private void DrawPlay(float top, float bottom, float width)
    {
        float rightWidth = Mathf.Clamp(width * 0.29f, 210f, 320f);
        float rightX = width - rightWidth - 12f;
        float availableHeight = Mathf.Max(150f, bottom - top - 8f);
        float passHeight = Mathf.Clamp(availableHeight * 0.25f, 48f, 62f);
        float cardHeight = Mathf.Clamp(availableHeight * 0.29f, 54f, 70f);
        float playHeight = Mathf.Clamp(availableHeight * 0.37f, 68f, 80f);
        float gap = Mathf.Clamp(availableHeight * 0.025f, 5f, 8f);
        float blockHeight = passHeight + cardHeight + playHeight + gap * 2f;
        float blockY = bottom - blockHeight - 4f;

        Rect pass = new Rect(rightX, blockY, rightWidth, passHeight);
        NexusVisualTheme.DrawAngularPanel(pass, new Color(0.025f, 0.065f, 0.095f, 0.97f),
            new Color(0.18f, 0.48f, 0.58f, 0.88f), 10f);
        GUI.Label(new Rect(pass.x + 10f, pass.y + 4f, rightWidth - 20f, 21f),
            "PASSE DE BATALHA  •  NV " + NexusAccountProgression.Level,
            NexusVisualTheme.Label(14, NexusVisualTheme.Text, TextAnchor.MiddleLeft));
        Rect xp = new Rect(pass.x + 10f, pass.yMax - 15f, pass.width - 20f, 7f);
        GUI.color = new Color(0.10f, 0.18f, 0.22f, 1f);
        GUI.DrawTexture(xp, Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Cyan;
        GUI.DrawTexture(new Rect(xp.x, xp.y,
            xp.width * Mathf.Clamp01(NexusAccountProgression.LevelProgress), xp.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(pass.xMax - 24f, pass.y + 3f, 18f, 18f), "•",
            NexusVisualTheme.Label(18, NexusVisualTheme.Red, TextAnchor.MiddleCenter));
        if (GUI.Button(pass, GUIContent.none, GUIStyle.none))
        {
            tab = Tab.Pass;
            if (Application.isMobilePlatform) Handheld.Vibrate();
        }

        Rect modeCard = new Rect(rightX, pass.yMax + gap, rightWidth, cardHeight);
        NexusVisualTheme.DrawAngularPanel(modeCard, new Color(0.008f, 0.028f, 0.044f, 0.97f),
            new Color(0.25f, 0.70f, 0.76f, 0.90f), 12f);
        GUI.Label(new Rect(modeCard.x + 10f, modeCard.y + 4f, 34f, 30f), "VS",
            NexusVisualTheme.Label(21, NexusVisualTheme.Cyan, TextAnchor.MiddleCenter));
        GUI.Label(new Rect(modeCard.x + 50f, modeCard.y + 3f, modeCard.width - 60f, 22f),
            ModeNames[mode], FitLabel(ModeNames[mode], modeCard.width - 66f, 14, 11,
                NexusVisualTheme.Text, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(modeCard.x + 50f, modeCard.y + 25f, modeCard.width - 60f, 17f),
            mode == 0 ? "CONTRA BOTS" : mode == 1 ? "SQUAD  /  CONTRA IA" : "ONLINE  /  EM BREVE",
            NexusVisualTheme.Label(12, NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false));
        if (cardHeight >= 62f)
            GUI.Label(new Rect(modeCard.x + 10f, modeCard.yMax - 16f, modeCard.width - 20f, 12f),
                "ESCOLHER MODO  ›", NexusVisualTheme.Label(11, NexusVisualTheme.Cyan, TextAnchor.MiddleLeft, false));
        if (GUI.Button(modeCard, GUIContent.none, GUIStyle.none))
            modeSelectionOpen = !modeSelectionOpen;

        Rect play = new Rect(rightX, modeCard.yMax + gap, rightWidth, playHeight);
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.14f) * 0.012f;
        Matrix4x4 oldMatrix = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(pulse, pulse), play.center);
        NexusVisualTheme.DrawAngularPanel(play, new Color(0.94f, 0.42f, 0.12f, 1f),
            new Color(1f, 0.70f, 0.35f, 1f), 14f);
        GUI.color = Color.white;
        GUI.DrawTexture(play, NexusVisualTheme.OrangeGradient);
        float sheenX = Mathf.Lerp(play.x - play.width * 0.55f, play.xMax,
            Mathf.Repeat(Time.unscaledTime * 0.22f, 1f));
        GUI.color = new Color(1f, 1f, 1f, 0.20f);
        GUI.DrawTexture(new Rect(sheenX, play.y + 4f, Mathf.Max(14f, play.width * 0.09f),
            play.height - 8f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(play.x, play.y + 4f, play.width, play.height * 0.52f), "▶  JOGAR",
            NexusVisualTheme.Label(27, Color.white, TextAnchor.MiddleCenter));
        GUI.Label(new Rect(play.x, play.y + play.height * 0.52f, play.width, play.height * 0.30f),
            "BUSCAR PARTIDA", NexusVisualTheme.Label(13,
                new Color(1f, 0.94f, 0.82f, 1f), TextAnchor.MiddleCenter));
        bool pressed = GUI.Button(play, GUIContent.none, GUIStyle.none);
        GUI.matrix = oldMatrix;
        if (pressed)
        {
            if (Application.isMobilePlatform) Handheld.Vibrate();
            StartMatch();
        }
        if (modeSelectionOpen)
            DrawModeSelection(modeCard, width, bottom);
    }
    private void DrawModeSelection(Rect anchor, float width, float bottom)
    {
        float panelWidth = Mathf.Min(300f, width - 24f);
        float panelHeight = 156f;
        Rect panel = new Rect(Mathf.Clamp(anchor.x - 4f, 8f, width - panelWidth - 8f),
            Mathf.Max(8f, anchor.y - panelHeight - 6f), panelWidth, panelHeight);
        NexusVisualTheme.DrawAngularPanel(panel, new Color(0.008f, 0.022f, 0.035f, 0.99f),
            NexusVisualTheme.Cyan, 12f);
        string[] options = { "TEAM DEATHMATCH  /  DM", "COUNTER SQUAD  /  EM BREVE", "ONLINE  /  EM BREVE" };
        for (int i = 0; i < options.Length; i++)
        {
            Rect option = new Rect(panel.x + 8f, panel.y + 6f + i * 49f, panel.width - 16f, 44f);
            bool locked = i > 0;
            NexusVisualTheme.DrawAngularPanel(option,
                new Color(0.035f, 0.08f, 0.11f, locked ? 0.72f : 0.96f),
                locked ? new Color(0.28f, 0.40f, 0.45f, 0.55f) : NexusVisualTheme.Cyan, 8f);
            GUI.Label(new Rect(option.x + 10f, option.y, option.width - 20f, option.height),
                options[i], FitLabel(options[i], option.width - 24f, 13, 10,
                    locked ? NexusVisualTheme.Muted : (mode == i ? NexusVisualTheme.Cyan : NexusVisualTheme.Text),
                    TextAnchor.MiddleLeft));
            if (!locked && GUI.Button(option, GUIContent.none, GUIStyle.none))
            {
                mode = i;
                modeSelectionOpen = false;
                if (Application.isMobilePlatform) Handheld.Vibrate();
            }
        }
    }


    private void DrawMissions(float top, float bottom, float width)
    {
        float cardWidth = Mathf.Min(width - 32f, 620f);
        DrawBigCard(new Rect(16f, top + 8f, cardWidth, bottom * 0.38f),
            "◎", "MISSÕES DIÁRIAS",
            "Complete objetivos de combate para acompanhar sua progressão.", "");
        DrawBigCard(new Rect(16f, top + bottom * 0.42f, cardWidth, bottom * 0.34f),
            "★", "RECOMPENSAS",
            "As missões e recompensas serão exibidas aqui quando o sistema de tarefas estiver conectado.", "");
    }

    private void DrawEvents(float top, float bottom, float width)
    {
        DrawBigCard(new Rect(16f, top + 8f, Mathf.Min(width - 32f, 620f), bottom * 0.40f),
            "✦", "EVENTOS DE OPERAÇÃO",
            "Novas operações, desafios e recompensas serão exibidos aqui.", "");
        DrawBigCard(new Rect(16f, top + bottom * 0.44f, Mathf.Min(width - 32f, 620f), bottom * 0.36f),
            "!", "PRÓXIMO EVENTO",
            "Calendário de eventos  /  EM BREVE", "");
    }

    private void DrawBattlePass(float top, float bottom, float width)
    {
        DrawBigCard(new Rect(16f, top + 8f, Mathf.Min(width - 32f, 620f), bottom * 0.48f),
            "★", "PASSE DE BATALHA",
            "Acompanhe sua progressão, níveis e recompensas da temporada.", "");
        DrawBigCard(new Rect(16f, top + bottom * 0.52f, Mathf.Min(width - 32f, 620f), bottom * 0.30f),
            "LV", "NÍVEL " + NexusAccountProgression.Level,
            NexusAccountProgression.XPIntoLevel + " / " + NexusAccountProgression.XPForNextLevel + " XP para o próximo nível", "");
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
        float x = 16f;
        float cardW = Mathf.Min(w - 32f, 620f);
        DrawBigCard(new Rect(x, top + 8f, cardW, Mathf.Min(bottom * 0.46f, 150f)), "$",
            "LOJA DE OPERAÇÃO",
            "Skins de armas, uniformes e itens cosméticos. Loja em atualização futura.", "");
        DrawBigCard(new Rect(x, top + Mathf.Min(bottom * 0.52f, 170f), cardW, Mathf.Min(bottom * 0.28f, 96f)),
            "◆", "CRÉDITOS",
            "Seus créditos ficam disponíveis aqui quando a loja for ativada.", "");
    }

    private void DrawSettings(float top, float bottom, float w)
    {
        float x = 16f;
        float contentW = Mathf.Max(180f, w - 32f);
        float contentTop = top + 6f;
        float contentHeight = Mathf.Max(120f, bottom - contentTop - 4f);
        bool compact = contentHeight < 350f;
        float buttonHeight = compact ? 34f : 52f;
        float rowHeight = compact ? 30f : 44f;

        NexusVisualTheme.DrawAngularPanel(
            new Rect(x, contentTop, contentW, contentHeight),
            new Color(0.018f, 0.035f, 0.055f, 0.96f), NexusVisualTheme.Yellow, 12f);

        if (!editingHud)
        {
            float y = contentTop + 8f;
            GUI.Label(new Rect(x + 14f, y, contentW - 164f, 28f), "CONFIGURACOES", cardTitle);
            if (GUI.Button(new Rect(x + contentW - 142f, y - 1f, 128f, 34f), "SAIR DA CONTA", nav))
                SignOut();
            y += compact ? 24f : 38f;

            GUI.Label(new Rect(x + 14f, y, contentW - 28f, compact ? 16f : 20f), "SENSIBILIDADE DA MIRA", cardBody);
            y += compact ? 16f : 20f;
            float sensitivity = NexusMobileControls.LookSensitivity;
            sensitivity = GUI.HorizontalSlider(
                new Rect(x + 14f, y, contentW - 28f, compact ? 16f : 30f),
                sensitivity, 0.03f, 0.30f);
            y += compact ? 16f : 30f;
            GUI.Label(new Rect(x + 14f, y, contentW - 28f, compact ? 14f : 18f),
                "MIRA  " + sensitivity.ToString("0.00"), subtitle);
            y += compact ? 14f : 24f;

            if (GUI.Button(new Rect(x + 14f, y, contentW - 28f, buttonHeight),
                "SALVAR SENSIBILIDADE", navSelected))
            {
                NexusMobileControls.SetLookSensitivity(sensitivity);
                PlayerPrefs.SetFloat("NEXUS_TOUCH_SENS", sensitivity);
                PlayerPrefs.Save();
                notice = "Sensibilidade salva.";
            }
            y += buttonHeight + (compact ? 3f : 12f);

            NexusVisualTheme.DrawAngularPanel(
                new Rect(x + 14f, y, contentW - 28f, rowHeight),
                new Color(0.035f, 0.055f, 0.075f, 0.98f), NexusVisualTheme.Cyan, 8f);
            NexusMobileControls.DrawSizeControls(
                new Rect(x + 22f, y + 2f, contentW - 44f, rowHeight - 4f));
            y += rowHeight + (compact ? 3f : 12f);

            float editorButtonHeight = compact ? 32f : 62f;
            if (GUI.Button(new Rect(x + 14f, y, contentW - 28f, editorButtonHeight),
                "PERSONALIZAR HUD  >",
                NexusVisualTheme.Button(Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(w, contentHeight) / 24f), 16, 23))))
            {
                editingHud = true;
                GUI.FocusControl(null);
            }
            if (!compact)
                GUI.Label(new Rect(x + 18f, y + editorButtonHeight + 3f, contentW - 36f, 22f),
                    "Reposicione e redimensione os elementos da partida e os botoes de toque.", subtitle);
            return;
        }

        float headerY = contentTop + 6f;
        GUI.Label(new Rect(x + 14f, headerY, contentW - 170f, 30f), "EDITOR DE HUD", cardTitle);
        if (GUI.Button(new Rect(x + contentW - 150f, headerY, 136f, 38f), "VOLTAR", nav))
            editingHud = false;

        GUI.Label(new Rect(x + 14f, headerY + 32f, contentW - 28f, 22f),
            "TOQUE EM UM ITEM PARA SELECIONAR  •  ARRASTE PARA MOVER  •  USE O CANTO PARA REDIMENSIONAR",
            tiny);

        float actionHeight = compact ? 42f : 50f;
        float actionY = contentTop + contentHeight - actionHeight - 10f;
        float previewY = headerY + (compact ? 58f : 64f);
        float previewHeight = Mathf.Max(compact ? 70f : 92f, actionY - previewY - 8f);
        Rect preview = new Rect(x + 12f, previewY, contentW - 24f, previewHeight);
        NexusHUDLayout.DrawEditor(preview);

        float gap = 7f;
        float actionWidth = (contentW - 28f - gap * 2f) / 3f;
        if (GUI.Button(new Rect(x + 14f, actionY, actionWidth, actionHeight), "PADRAO", nav))
        {
            NexusHUDLayout.Reset();
            notice = "HUD restaurado.";
        }
        if (GUI.Button(new Rect(x + 14f + actionWidth + gap, actionY, actionWidth, actionHeight),
            "VOLTAR", nav))
        {
            editingHud = false;
        }
        if (GUI.Button(new Rect(x + 14f + (actionWidth + gap) * 2f, actionY, actionWidth, actionHeight),
            "SALVAR", navSelected))
        {
            NexusHUDLayout.Save();
            notice = "HUD salvo neste dispositivo.";
            editingHud = false;
        }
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

    private void SignOut()
    {
        if (account != null) account.SignOut();
        Time.timeScale = 1f;
        Destroy(gameObject);
        GameObject gate = new GameObject("NexusAccountGate");
        gate.AddComponent<NexusAccountUI>();
    }

    private string linkEmail = "";
    private string linkPassword = "";
    private string linkNotice = "";
    private bool linkEmailMode;
    private GUIStyle fieldStyle;
    private static Texture2D avatarFrameTexture;
    private static Texture2D iconCircleTexture;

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
