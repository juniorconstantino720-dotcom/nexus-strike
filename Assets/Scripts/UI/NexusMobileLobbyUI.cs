using UnityEngine;

/// <summary>
/// Mobile-first lobby shell inspired by CoD Mobile / Standoff 2 / Free Fire.
/// The 3D operator stays centre screen; the UI is a thin overlay with big mode
/// cards, a large PLAY button and a bottom navigation bar. Login is untouched.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusMobileLobbyUI : MonoBehaviour
{
    private enum Tab { Play, Weapons, Store, Profile, Settings }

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
    private bool showModePicker;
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
    private static readonly string[] NavNames = { "JOGAR", "ARMAS", "LOJA", "PERFIL", "CONFIG." };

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
        Rect safe = Screen.safeArea;
        float safeY = Screen.height - safe.yMax;
        GUI.BeginGroup(new Rect(safe.x, safeY, safe.width, safe.height));
        float w = safe.width, h = safe.height;
        if (h > w) GUI.Label(new Rect(12, 12, w - 24, 40), "NEXUS STRIKE  •  GIRE O DISPOSITIVO", title);
        else
        {
            string playerName = account != null && !string.IsNullOrEmpty(account.Username) ? account.Username : "OPERADOR";
            Color old = GUI.color;
            float margin = Mathf.Clamp(w * 0.018f, 12f, 22f);
            float topH = Mathf.Clamp(h * 0.17f, 66f, 86f);
            float leftW = Mathf.Clamp(w * 0.105f, 76f, 108f);
            float rightW = Mathf.Clamp(w * 0.27f, 220f, 330f);

            // Profile card: compact, inside the device safe area.
            Rect profile = new Rect(margin, margin, Mathf.Clamp(w * 0.29f, 230f, 340f), topH);
            NexusVisualTheme.DrawAngularPanel(profile, new Color(0.012f, 0.025f, 0.04f, 0.91f), new Color(0.32f, 0.39f, 0.43f, 0.9f), 10f);
            float avatarSize = Mathf.Clamp(topH * 0.66f, 44f, 56f);
            Rect avatar = new Rect(profile.x + 9f, profile.y + (topH-avatarSize)*0.5f, avatarSize, avatarSize);
            GUI.color = NexusVisualTheme.Yellow; GUI.DrawTexture(avatar, Texture2D.whiteTexture);
            GUI.color = new Color(0.025f,0.06f,0.08f,1f); GUI.DrawTexture(new Rect(avatar.x+3,avatar.y+3,avatar.width-6,avatar.height-6),Texture2D.whiteTexture);
            GUI.color = NexusVisualTheme.Text;
            GUI.Label(avatar, playerName.Substring(0,1).ToUpperInvariant(), NexusVisualTheme.Label(22,NexusVisualTheme.Text,TextAnchor.MiddleCenter));
            GUI.color = old;
            float tx = avatar.xMax + 10f, tw = profile.xMax - tx - 10f;
            GUI.Label(new Rect(tx, profile.y+7f, tw, 22f), playerName.ToUpperInvariant(), NexusVisualTheme.Label(17,NexusVisualTheme.Text));
            GUI.Label(new Rect(tx, profile.y+29f, tw, 18f), "NÍVEL " + NexusAccountProgression.Level, tiny);
            Rect xp = new Rect(tx, profile.yMax-18f, tw, 5f);
            GUI.color = new Color(0.18f,0.2f,0.22f,1f); GUI.DrawTexture(xp,Texture2D.whiteTexture);
            GUI.color = NexusVisualTheme.Yellow; GUI.DrawTexture(new Rect(xp.x,xp.y,xp.width*NexusAccountProgression.LevelProgress,xp.height),Texture2D.whiteTexture);
            GUI.color = old;

            // Top-right quick actions. Sign-out is deliberately inside Settings.
            float quick = Mathf.Clamp(topH*0.72f,48f,58f), qgap=8f;
            Rect settings = new Rect(w-margin-quick, margin+(topH-quick)*0.5f, quick, quick);
            Rect mail = new Rect(settings.x-quick-qgap, settings.y, quick, quick);
            DrawSmallAction(mail,"✉","CORREIO");
            if (GUI.Button(mail,"✉",NexusVisualTheme.Button(22))) notice="Correio: em breve.";
            DrawSmallAction(settings,"⚙","CONFIG");
            if (GUI.Button(settings,"⚙",NexusVisualTheme.Button(22))) tab=Tab.Settings;

            // Left vertical navigation. Keep touch targets >= 44 points.
            string[] labels={"ARMAS","PERSONAGENS","EVENTOS","LOJA","PASSE DE\nBATALHA"};
            string[] glyphs={"⌁","◉","◆","$","★"};
            float navTop=profile.yMax+12f, navBottom=h-margin-44f;
            float navGap=6f, navH=Mathf.Max(48f,Mathf.Min(66f,(navBottom-navTop-navGap*4f)/5f));
            for(int i=0;i<labels.Length;i++)
            {
                Rect rnav=new Rect(margin,navTop+i*(navH+navGap),leftW,navH);
                bool selected=(i==0&&tab==Tab.Weapons)||(i==3&&tab==Tab.Store);
                NexusVisualTheme.DrawAngularPanel(rnav,new Color(0.008f,0.018f,0.028f,0.82f),
                    selected?NexusVisualTheme.Cyan:new Color(0.35f,0.41f,0.45f,0.78f),7f);
                GUI.Label(new Rect(rnav.x,rnav.y+4,rnav.width,navH*0.48f),glyphs[i],
                    NexusVisualTheme.Label(22,selected?NexusVisualTheme.Cyan:NexusVisualTheme.Text,TextAnchor.MiddleCenter));
                GUI.Label(new Rect(rnav.x+2,rnav.y+navH*0.52f,rnav.width-4,navH*0.40f),labels[i],
                    NexusVisualTheme.Label(Mathf.Clamp(Mathf.RoundToInt(navH*0.18f),9,12),NexusVisualTheme.Text,TextAnchor.MiddleCenter));
                if(GUI.Button(rnav,GUIContent.none,GUIStyle.none))
                {
                    if(i==0) tab=Tab.Weapons;
                    else if(i==3) tab=Tab.Store;
                    else notice=labels[i].Replace("\n"," ")+": EM BREVE.";
                }
            }

            // Secondary pages retain their existing controls; the play lobby stays uncluttered.
            if(tab==Tab.Settings) DrawSettings(topH+margin,h-52f,w);
            else if(tab==Tab.Weapons) DrawWeapons(topH+margin,h-52f,w);
            else if(tab==Tab.Store) DrawStore(topH+margin,h-52f,w);

            // Team strip, centred along the lower edge.
            Rect team=new Rect(w*0.37f,h-40f,w*0.28f,28f);
            NexusVisualTheme.DrawAngularPanel(team,new Color(0.008f,0.018f,0.028f,0.76f),new Color(0.28f,0.36f,0.4f,0.65f),5f);
            GUI.Label(team,"＋  CONVITE DE EQUIPE     •     OFFLINE",NexusVisualTheme.Label(11,NexusVisualTheme.Text,TextAnchor.MiddleCenter));
            if(GUI.Button(team,GUIContent.none,GUIStyle.none)) notice="Convites de equipe: em breve.";

            // Mode and the single primary action, anchored bottom-right.
            float blockW=rightW, blockX=w-margin-blockW, playH=Mathf.Clamp(h*0.16f,58f,74f);
            Rect modeCard=new Rect(blockX,h-margin-playH-82f,blockW,74f);
            NexusVisualTheme.DrawAngularPanel(modeCard,new Color(0.008f,0.025f,0.045f,0.94f),NexusVisualTheme.Cyan,9f);
            GUI.Label(new Rect(modeCard.x+12,modeCard.y+5,modeCard.width-24,15),"VS   MODO DE JOGO",tiny);
            GUI.Label(new Rect(modeCard.x+12,modeCard.y+21,modeCard.width-24,24),"TEAM DEATHMATCH",cardTitle);
            GUI.Label(new Rect(modeCard.x+12,modeCard.y+46,modeCard.width-24,19),"DM  •  SQUAD  •  ONLINE",cardBody);
            if(GUI.Button(modeCard,GUIContent.none,GUIStyle.none)) ShowModePicker();
            if(showModePicker)
            {
                Rect picker=new Rect(w*0.40f,h*0.24f,w*0.34f,h*0.48f);
                NexusVisualTheme.DrawAngularPanel(picker,new Color(0.008f,0.018f,0.03f,0.98f),NexusVisualTheme.Cyan,10f);
                GUI.Label(new Rect(picker.x+14,picker.y+8,picker.width-28,28),"SELECIONE O MODO",cardTitle);
                if(GUI.Button(new Rect(picker.x+12,picker.y+44,picker.width-24,48),"DM  •  DEATHMATCH  •  DISPONÍVEL",navSelected)) { mode=0; showModePicker=false; }
                GUI.enabled=false;
                GUI.Button(new Rect(picker.x+12,picker.y+98,picker.width-24,48),"SQUAD  •  🔒  EM BREVE",nav);
                GUI.Button(new Rect(picker.x+12,picker.y+152,picker.width-24,48),"ONLINE  •  🔒  EM BREVE",nav);
                GUI.enabled=true;
                if(GUI.Button(new Rect(picker.x+12,picker.yMax-48,picker.width-24,38),"FECHAR",nav)) showModePicker=false;
            }
            Rect play=new Rect(blockX,h-margin-playH,blockW,playH);
            float pulse=0.96f+0.04f*(0.5f+0.5f*Mathf.Sin(Time.unscaledTime*2.1f));
            Rect glow=new Rect(play.x-3,play.y-3,play.width+6,play.height+6);
            GUI.color=new Color(1f,0.42f,0.035f,0.18f+0.10f*pulse); GUI.DrawTexture(glow,Texture2D.whiteTexture);
            GUI.color=new Color(0.95f,0.39f,0.035f,1f); GUI.DrawTexture(play,Texture2D.whiteTexture); GUI.color=old;
            if(GUI.Button(play,"▶   JOGAR\nBUSCAR PARTIDA",playStyle)) StartMatch();

            if(!string.IsNullOrEmpty(notice))
                GUI.Label(new Rect(leftW+margin+12,h-42f,w-leftW-rightW-2*margin-24,26f),notice,subtitle);
        }
        GUI.EndGroup();
    }

    private void DrawSmallAction(Rect rect,string icon,string label)
    {
        NexusVisualTheme.DrawAngularPanel(rect,new Color(0.008f,0.018f,0.028f,0.84f),
            new Color(0.35f,0.41f,0.45f,0.8f),6f);
        GUI.Label(new Rect(rect.x,rect.y+2,rect.width,rect.height*0.58f),icon,
            NexusVisualTheme.Label(22,NexusVisualTheme.Text,TextAnchor.MiddleCenter));
        GUI.Label(new Rect(rect.x,rect.yMax-17,rect.width,14),label,
            NexusVisualTheme.Label(9,NexusVisualTheme.Muted,TextAnchor.MiddleCenter));
    }

    private void ShowModePicker()
    {
        // DM is the implemented offline bot mode. Squad/online remain visibly locked.
        showModePicker=true;
    }

        private void DrawPlay(float top, float bottom, float w)
    {
        // Kept as a compatibility entry point; the primary lobby layout is drawn in OnGUI.
        // No gameplay or matchmaking behavior is changed here.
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
            GUI.Label(new Rect(x + 14f, y, contentW - 28f, 24f), "CONFIGURACOES", cardTitle);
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
            Rect signOut = new Rect(x + 14f, contentTop + contentHeight - 48f, contentW - 28f, 40f);
            if (GUI.Button(signOut, "SAIR DA CONTA", nav))
            {
                if (account != null) account.SignOut();
                Time.timeScale = 1f;
                Destroy(gameObject);
                GameObject gate = new GameObject("NexusAccountGate");
                gate.AddComponent<NexusAccountUI>();
            }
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
