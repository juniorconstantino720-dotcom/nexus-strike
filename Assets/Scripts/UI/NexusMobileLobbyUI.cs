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
    private int arsenalSelection; // Round 9: previewed weapon in Arsenal
    private GUIStyle sliderTrack;
    private GUIStyle sliderThumb;
    private Tab tab = Tab.Play;
    private int mode = 0; // 0 = Team DM, 1 = Defuse, 2 = Counter Squad
    private string notice = "";
    private bool mailHasNew;
    private bool chatOpen;
    private string chatInput = "";
    private readonly System.Collections.Generic.List<string> chatLog =
        new System.Collections.Generic.List<string>
        { "[SISTEMA] Bem-vindo ao Nexus Strike.",
          "[LOBBY] Boa partida, operador!" };

    private static readonly string[] ModeNames = { "TEAM DM", "DEFUSE", "COUNTER SQUAD", "TREINO" };
    private static readonly string[] ModeDesc =
    {
        "Combate por equipes contra operadores controlados pela IA",
        "Plante ou defuse o dispositivo nos sites A e B",
        "Esquadrao tatico contra IA com economia por round",
        "Estande de treino: alvos com respawn e municao infinita"
    };
    private static readonly string[] ModeKeys = { "deathmatch", "defuse", "squad", "training" };
    private static readonly string[] NavNames = { "ARMAS", "PERSONAGENS", "EVENTOS", "LOJA", "PASSE" };

    public void Initialize(NexusLobbyUI lobby)
    {
        owner = lobby;
        account = NexusAccountService.Instance;
        character = FindAnyObjectByType<NexusLobbyCharacter>();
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
        navSelected.normal.textColor = NexusVisualTheme.Cyan;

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
        // 339: shell do lobby so no lobby. Sem esta trava, painel do
        // lobby podia vazar sobre a partida (retangulo preto no print).
        if (NexusBootstrap.Current != NexusScreenState.Lobby)
            return;
        EnsureStyles();
        if (character != null)
            character.SetPresentationActive(tab == Tab.Play);

        Rect safe = Screen.safeArea;
        float safeY = Screen.height - safe.yMax;
        GUI.BeginGroup(new Rect(safe.x, safeY, safe.width, safe.height));
        float w = safe.width;
        float h = safe.height;
        float uiScale = Mathf.Clamp(Screen.dpi > 0f ? Screen.dpi / 160f :
            (Application.isMobilePlatform ? 2.5f : 1f), 1f, 3f);
        float topH = Mathf.Clamp(h * 0.16f, 58f * uiScale, 72f * uiScale);
        float bottomH = 30f * uiScale;
        string playerName = account != null ? account.Username : "OPERADOR";
        if (string.IsNullOrEmpty(playerName)) playerName = "OPERADOR";

        if (tab == Tab.Play)
        {
            DrawHeader(w, topH, playerName);
            DrawTeamColumn(w, topH, h, bottomH);
            DrawPlay(topH + 6f, h - bottomH - 4f, w);
            DrawBottomStatus(w, h, bottomH); DrawChat(w, h, bottomH, playerName);
        }
        else
        {
            DrawFullScreenPage(w, h, uiScale);
        }

        if (!string.IsNullOrEmpty(notice))
            GUI.Label(new Rect(16f, h - 26f, Mathf.Max(120f, w - 32f), 20f), notice, subtitle);
        GUI.EndGroup();
    }

    private void DrawFullScreenPage(float width, float height, float uiScale)
    {
        Color previous = GUI.color;
        // 307: fundo translucido com profundidade - operador e
        // backdrop aparecem atras dos menus (antes: vazio chapado
        // com operador fantasma). Bandas estaveis, sem animacao.
        GUI.color = new Color(0.010f, 0.038f, 0.052f, 0.86f);
        GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = new Color(0.004f, 0.020f, 0.030f, 0.55f);
        GUI.DrawTexture(new Rect(0f, 0f, width * 0.46f, height), Texture2D.whiteTexture);
        GUI.color = new Color(0.05f, 0.35f, 0.40f, 0.10f);
        for (int band = 0; band < 5; band++)
            DrawVectorLine(new Vector2(width * (0.55f + band * 0.11f), height),
                new Vector2(width * (0.72f + band * 0.11f), 0f),
                14f * uiScale, new Color(0.05f, 0.35f, 0.40f, 0.10f));
        GUI.color = new Color(0.85f, 0.42f, 0.08f, 0.16f);
        GUI.DrawTexture(new Rect(0f, height - 3f * uiScale, width, 3f * uiScale),
            Texture2D.whiteTexture);
        GUI.color = previous;

        float headerHeight = Mathf.Clamp(height * 0.15f, 58f * uiScale, 78f * uiScale);
        GUI.color = new Color(0.020f, 0.062f, 0.080f, 0.98f);
        GUI.DrawTexture(new Rect(0f, 0f, width, headerHeight), Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(new Rect(0f, headerHeight - 2f * uiScale, width, 2f * uiScale), Texture2D.whiteTexture);
        GUI.color = previous;
        GUI.Label(new Rect(width - 170f * uiScale, 0f, 158f * uiScale, headerHeight),
            "NEXUS STRIKE", NexusVisualTheme.Label(Mathf.RoundToInt(11f * uiScale),
                NexusVisualTheme.Muted, TextAnchor.MiddleRight));

        Rect back = new Rect(12f * uiScale, (headerHeight - 42f * uiScale) * 0.5f,
            92f * uiScale, 42f * uiScale);
        NexusVisualTheme.DrawAngularPanel(back, NexusVisualTheme.Panel,
            new Color(0.28f, 0.48f, 0.40f, 0.85f), 7f * uiScale);
        GUI.Label(back, "‹  VOLTAR", NexusVisualTheme.Label(
            Mathf.RoundToInt(13f * uiScale), NexusVisualTheme.Text, TextAnchor.MiddleCenter));
        if (GUI.Button(back, GUIContent.none, GUIStyle.none))
        {
            tab = Tab.Play;
            editingHud = false;
            modeSelectionOpen = false;
            GUI.FocusControl(null);
                        return;
        }

        string pageTitle = tab == Tab.Weapons ? "ARSENAL" :
            tab == Tab.Characters ? "OPERADORES" :
            tab == Tab.Events ? "EVENTOS DE OPERAÇÃO" :
            tab == Tab.Store ? "LOJA" :
            tab == Tab.Pass ? "PASSE DE BATALHA" :
            tab == Tab.Missions ? "MISSÕES" :
            tab == Tab.Profile ? "PERFIL DO OPERADOR" : "CONFIGURAÇÕES";
        GUI.Label(new Rect(back.xMax + 12f * uiScale, 0f,
            Mathf.Max(80f, width - back.xMax - 24f * uiScale), headerHeight),
            pageTitle, NexusVisualTheme.Label(Mathf.Clamp(
                Mathf.RoundToInt(20f * uiScale), 18, 30), NexusVisualTheme.Text, TextAnchor.MiddleLeft));

        float bodyHeight = Mathf.Max(100f, height - headerHeight);
        GUI.BeginGroup(new Rect(0f, headerHeight, width, bodyHeight));
        if (tab == Tab.Weapons) DrawWeapons(0f, bodyHeight, width);
        else if (tab == Tab.Characters) DrawOperators(0f, bodyHeight, width);
        else if (tab == Tab.Events) DrawEvents(0f, bodyHeight, width);
        else if (tab == Tab.Store) DrawStore(0f, bodyHeight, width);
        else if (tab == Tab.Pass) DrawBattlePass(0f, bodyHeight, width);
        else if (tab == Tab.Missions) DrawMissions(0f, bodyHeight, width);
        else if (tab == Tab.Profile) DrawProfile(0f, bodyHeight, width);
        else DrawSettings(0f, bodyHeight, width);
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

    private static void DrawHeaderVectorIcon(Rect rect,bool settings)
    {
        Vector2 c=rect.center;Color color=NexusVisualTheme.Text;float unit=Mathf.Min(rect.width,rect.height)*.38f;float t=Mathf.Max(2f,unit*.14f);
        if(!settings)
        {
            Rect frame=new Rect(c.x-unit*.90f,c.y-unit*.58f,unit*1.80f,unit*1.16f);
            DrawVectorLine(new Vector2(frame.x,frame.y),new Vector2(frame.xMax,frame.y),t,color);
            DrawVectorLine(new Vector2(frame.x,frame.y),new Vector2(frame.x,frame.yMax),t,color);
            DrawVectorLine(new Vector2(frame.xMax,frame.y),new Vector2(frame.xMax,frame.yMax),t,color);
            DrawVectorLine(new Vector2(frame.x,frame.yMax),new Vector2(frame.xMax,frame.yMax),t,color);
            DrawVectorLine(new Vector2(frame.x,frame.y),c,t,color);DrawVectorLine(new Vector2(frame.xMax,frame.y),c,t,color);
        }
        else
        {
            for(int i=0;i<8;i++){float angle=i*45f*Mathf.Deg2Rad;Vector2 d=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));DrawVectorLine(c+d*unit*.53f,c+d*unit,t,color);}
            DrawIconCircle(new Rect(c.x-unit*.53f,c.y-unit*.53f,unit*1.06f,unit*1.06f),color);
            Color old=GUI.color;GUI.color=NexusVisualTheme.Panel;if(iconCircleTexture==null)iconCircleTexture=CreateIconCircleTexture();GUI.DrawTexture(new Rect(c.x-unit*.23f,c.y-unit*.23f,unit*.46f,unit*.46f),iconCircleTexture);GUI.color=old;
        }
    }

        private static void DrawCurrencyMark(Rect rect,bool gem)
    {
        Vector2 c=rect.center;float u=Mathf.Min(rect.width,rect.height)*.48f;float t=Mathf.Max(1.5f,u*.13f);Color color=gem?NexusVisualTheme.Cyan:NexusVisualTheme.DeepYellow;
        if(!gem){DrawIconCircle(new Rect(c.x-u,c.y-u,u*2f,u*2f),color);DrawVectorLine(new Vector2(c.x,c.y-u*.6f),new Vector2(c.x,c.y+u*.6f),t,NexusVisualTheme.Ink);}
        else{DrawVectorLine(new Vector2(c.x,c.y-u),new Vector2(c.x+u*.78f,c.y),t,color);DrawVectorLine(new Vector2(c.x+u*.78f,c.y),new Vector2(c.x,c.y+u),t,color);DrawVectorLine(new Vector2(c.x,c.y+u),new Vector2(c.x-u*.78f,c.y),t,color);DrawVectorLine(new Vector2(c.x-u*.78f,c.y),new Vector2(c.x,c.y-u),t,color);}
    }
        private void DrawHeader(float width,float height,string playerName)
    {
        float z=Mathf.Clamp(Screen.dpi>0f?Screen.dpi/160f:(Application.isMobilePlatform?2.5f:1f),1f,3f);
        Color previous=GUI.color;GUI.color=new Color(.008f,.045f,.058f,.72f);GUI.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture);GUI.color=previous;
        Rect profile=new Rect(8*z,5*z,Mathf.Min(215*z,width*.32f),height-10*z);NexusVisualTheme.DrawAngularPanel(profile,new Color(.012f,.055f,.068f,.88f),new Color(.12f,.62f,.68f,.66f),9*z);
        Rect avatar=new Rect(profile.x+6*z,profile.y+4*z,42*z,42*z);if(avatarFrameTexture==null)avatarFrameTexture=CreateAvatarFrame();GUI.DrawTexture(avatar,avatarFrameTexture);GUI.Label(avatar,playerName.Substring(0,1).ToUpperInvariant(),NexusVisualTheme.Label(Mathf.RoundToInt(18*z),Color.white,TextAnchor.MiddleCenter));
        float tx=avatar.xMax+7*z,tw=Mathf.Max(50*z,profile.xMax-tx-6*z);
        string displayName=playerName.Length>14?playerName.Substring(0,11)+"...":playerName;GUI.Label(new Rect(tx,profile.y+1*z,tw,17*z),displayName.ToUpperInvariant(),FitLabel(displayName.ToUpperInvariant(),tw,Mathf.RoundToInt(14*z),11,NexusVisualTheme.Text,TextAnchor.MiddleLeft));
        GUI.Label(new Rect(tx,profile.y+17*z,tw,13*z),"NÍVEL "+NexusAccountProgression.Level+" / "+NexusAccountProgression.RankName,NexusVisualTheme.Label(Mathf.RoundToInt(11*z),NexusVisualTheme.Muted,TextAnchor.MiddleLeft,false));
        GUI.Label(new Rect(tx,profile.y+29*z,tw,11*z),NexusAccountProgression.XPIntoLevel+" / "+NexusAccountProgression.XPForNextLevel+" XP",NexusVisualTheme.Label(Mathf.RoundToInt(11*z),NexusVisualTheme.Text,TextAnchor.MiddleLeft,false));
        Rect xp=new Rect(tx,profile.yMax-5*z,tw,3*z);GUI.color=new Color(.20f,.30f,.32f,1);GUI.DrawTexture(xp,Texture2D.whiteTexture);GUI.color=NexusVisualTheme.Cyan;GUI.DrawTexture(new Rect(xp.x,xp.y,xp.width*Mathf.Clamp01(NexusAccountProgression.LevelProgress),xp.height),Texture2D.whiteTexture);GUI.color=previous;
        if(GUI.Button(profile,GUIContent.none,GUIStyle.none)){tab=Tab.Profile;}
        float size=48*z,gap=6*z,right=width-8*z;Rect settings=new Rect(right-size,6*z,size,height-12*z),mail=new Rect(settings.x-size-gap,settings.y,size,settings.height);
        float currencyW=Mathf.Min(80*z,Mathf.Max(56*z,(mail.x-profile.xMax-12*z)*.43f));Rect gems=new Rect(mail.x-currencyW-gap,settings.y,currencyW,settings.height);Rect credits=new Rect(gems.x-currencyW-gap,settings.y,currencyW,settings.height);
        { // 349 moedas sempre visiveisNexusVisualTheme.DrawAngularPanel(credits,new Color(.015f,.06f,.075f,.78f),new Color(.42f,.34f,.16f,.55f),7*z);DrawCurrencyMark(new Rect(credits.x+3*z,credits.center.y-8*z,16*z,16*z),false);GUI.Label(new Rect(credits.x+19*z,credits.y,credits.width-20*z,credits.height),NexusAccountProgression.Credits+"  +",FitLabel(NexusAccountProgression.Credits+"  +",credits.width-22*z,Mathf.RoundToInt(12*z),Mathf.RoundToInt(9*z),NexusVisualTheme.Yellow,TextAnchor.MiddleCenter));if(GUI.Button(credits,GUIContent.none,GUIStyle.none))tab=Tab.Store;
        NexusVisualTheme.DrawAngularPanel(gems,new Color(.015f,.06f,.075f,.78f),new Color(.12f,.48f,.65f,.55f),7*z);DrawCurrencyMark(new Rect(gems.x+3*z,gems.center.y-8*z,16*z,16*z),true);GUI.Label(new Rect(gems.x+19*z,gems.y,gems.width-20*z,gems.height),PlayerPrefs.GetInt("NEXUS_GEMS",0)+"  +",FitLabel(PlayerPrefs.GetInt("NEXUS_GEMS",0)+"  +",gems.width-22*z,Mathf.RoundToInt(11*z),Mathf.RoundToInt(8*z),NexusVisualTheme.Cyan,TextAnchor.MiddleCenter));if(GUI.Button(gems,GUIContent.none,GUIStyle.none))tab=Tab.Store;}
        float passW = Mathf.Min(58f*z, currencyW);
        Rect pass = new Rect(credits.x-passW-gap, settings.y, passW, settings.height);
        if (pass.x > profile.xMax + 5f*z)
        {
            NexusVisualTheme.DrawAngularPanel(pass,new Color(.035f,.055f,.065f,.88f),new Color(.72f,.58f,.25f,.78f),7f*z);
            GUI.Label(new Rect(pass.x+2f*z,pass.y,pass.width-4f*z,pass.height),"PASSE "+NexusAccountProgression.PassTier,FitLabel("PASSE "+NexusAccountProgression.PassTier,pass.width-6*z,Mathf.RoundToInt(11*z),Mathf.RoundToInt(8*z),NexusVisualTheme.Yellow,TextAnchor.MiddleCenter));
            if(GUI.Button(pass,GUIContent.none,GUIStyle.none)) tab=Tab.Pass;
        }
        DrawHeaderButton(mail,"MAIL","CORREIO",()=>notice="CORREIO / Nenhuma mensagem nova.");DrawHeaderButton(settings,"SETTINGS","CONFIG",()=>tab=Tab.Settings);
    }
        private void DrawHeaderButton(Rect rect,string icon,string label,System.Action action)
    {
        float z=Mathf.Clamp(Screen.dpi>0f?Screen.dpi/160f:(Application.isMobilePlatform?2.5f:1f),1f,3f);
        NexusVisualTheme.DrawAngularPanel(rect,new Color(.018f,.043f,.058f,.88f),new Color(.38f,.58f,.62f,.65f),8*z);
        DrawHeaderVectorIcon(new Rect(rect.x+6*z,rect.y+2*z,rect.width-12*z,rect.height-17*z),label=="CONFIG");
        GUI.Label(new Rect(rect.x+1*z,rect.yMax-17*z,rect.width-2*z,13*z),label,FitLabel(label,rect.width-4*z,Mathf.RoundToInt(11*z),Mathf.RoundToInt(7*z),NexusVisualTheme.Muted,TextAnchor.MiddleCenter));
        if(label=="CORREIO" && mailHasNew){GUI.color=NexusVisualTheme.Red;GUI.DrawTexture(new Rect(rect.xMax-9*z,rect.y+2*z,7*z,7*z),Texture2D.whiteTexture);GUI.color=Color.white;}
        if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){action();}
    }
        private void DrawTeamColumn(float width,float top,float height,float bottomBarHeight)
    {
        float z=Mathf.Clamp(Screen.dpi>0f?Screen.dpi/160f:(Application.isMobilePlatform?2.5f:1f),1f,3f);
        string[] labels={"ARMAS","PERSONAGENS","EVENTOS","LOJA"};Tab[] tabs={Tab.Weapons,Tab.Characters,Tab.Events,Tab.Store};
        int[] iconKinds={0,1,3,2};
        float bw=80*z,bh=Mathf.Clamp((height-top-bottomBarHeight-22*z)/4f-4*z,40*z,56*z),gap=4*z,x=8*z,y=top+6*z;
        for(int i=0;i<4;i++){Rect r=new Rect(x,y+i*(bh+gap),bw,bh);bool selected=tab==tabs[i];NexusVisualTheme.DrawAngularPanel(r,selected?new Color(.018f,.14f,.16f,.97f):new Color(.008f,.045f,.058f,.88f),selected?NexusVisualTheme.Cyan:new Color(.16f,.43f,.48f,.68f),7*z);DrawNavIcon(new Rect(r.center.x-16*z,r.y+2*z,32*z,32*z),iconKinds[i],selected?NexusVisualTheme.Cyan:NexusVisualTheme.Text);GUI.Label(new Rect(r.x+2*z,r.yMax-20*z,r.width-4*z,17*z),labels[i],FitLabel(labels[i],r.width-8*z,Mathf.RoundToInt(11*z),Mathf.RoundToInt(7*z),selected?Color.white:NexusVisualTheme.Text,TextAnchor.MiddleCenter));if(GUI.Button(r,GUIContent.none,GUIStyle.none)){tab=tabs[i];}}
    }

    // 349: chat do lobby (local; online depende de servidor).
    private void DrawChat(float width,float height,float barHeight,string playerName)
    {
        float z=Mathf.Clamp(Screen.dpi>0f?Screen.dpi/160f:(Application.isMobilePlatform?2.5f:1f),1f,3f);
        Rect btn=new Rect(8*z,height-barHeight-38*z,86*z,32*z);
        NexusVisualTheme.DrawAngularPanel(btn,new Color(.008f,.045f,.058f,.92f),NexusVisualTheme.Cyan,7*z);
        GUI.Label(btn,"CHAT",NexusVisualTheme.Label(Mathf.RoundToInt(12*z),Color.white,TextAnchor.MiddleCenter));
        if(GUI.Button(btn,GUIContent.none,GUIStyle.none))chatOpen=!chatOpen;
        if(!chatOpen)return;
        Rect panel=new Rect(8*z,btn.y-176*z,Mathf.Min(330*z,width*.55f),170*z);
        NexusVisualTheme.DrawAngularPanel(panel,new Color(.006f,.03f,.04f,.96f),new Color(.16f,.55f,.62f,.8f),8*z);
        int start=Mathf.Max(0,chatLog.Count-6);
        for(int i=start;i<chatLog.Count;i++)
            GUI.Label(new Rect(panel.x+8*z,panel.y+6*z+(i-start)*19*z,panel.width-16*z,18*z),
                chatLog[i],FitLabel(chatLog[i],panel.width-16*z,Mathf.RoundToInt(11*z),Mathf.RoundToInt(8*z),NexusVisualTheme.Text,TextAnchor.MiddleLeft));
        Rect field=new Rect(panel.x+8*z,panel.yMax-36*z,panel.width-76*z,28*z);
        chatInput=GUI.TextField(field,chatInput,80);
        Rect send=new Rect(field.xMax+6*z,field.y,62*z,28*z);
        NexusVisualTheme.DrawAngularPanel(send,new Color(.96f,.31f,.045f,1f),new Color(1f,.64f,.25f,1f),6*z);
        GUI.Label(send,"ENVIAR",NexusVisualTheme.Label(Mathf.RoundToInt(11*z),Color.white,TextAnchor.MiddleCenter));
        bool enter=Event.current.type==EventType.KeyDown &&
            (Event.current.keyCode==KeyCode.Return || Event.current.keyCode==KeyCode.KeypadEnter);
        if((GUI.Button(send,GUIContent.none,GUIStyle.none)||enter) &&
           !string.IsNullOrWhiteSpace(chatInput))
        {
            chatLog.Add("["+playerName.ToUpperInvariant()+"] "+chatInput.Trim());
            chatInput="";
            if(chatLog.Count>30)chatLog.RemoveAt(0);
        }
    }

    private void DrawBottomStatus(float width,float height,float barHeight)
    {
        float z=Mathf.Clamp(Screen.dpi>0f?Screen.dpi/160f:(Application.isMobilePlatform?2.5f:1f),1f,3f);Color old=GUI.color;GUI.color=new Color(.008f,.035f,.048f,.64f);GUI.DrawTexture(new Rect(0,height-barHeight,width,barHeight),Texture2D.whiteTexture);GUI.color=old;
        Rect invite=new Rect(82*z,height-barHeight+2*z,Mathf.Min(170*z,width*.32f),barHeight-4*z);DrawNavIcon(new Rect(invite.x+4*z,invite.y+2*z,19*z,19*z),1,NexusVisualTheme.Cyan);GUI.Label(new Rect(invite.x+27*z,invite.y,invite.width-30*z,invite.height),"CONVITE DE EQUIPE",NexusVisualTheme.Label(Mathf.RoundToInt(10*z),NexusVisualTheme.Text,TextAnchor.MiddleLeft));if(GUI.Button(invite,GUIContent.none,GUIStyle.none)){notice="Convites de equipe / EM BREVE";}
        Rect updateBtn=new Rect(width-196*z,height-barHeight+2*z,82*z,barHeight-4*z);GUI.Label(updateBtn,"ATUALIZAR",NexusVisualTheme.Label(Mathf.RoundToInt(10*z),NexusVisualTheme.Cyan,TextAnchor.MiddleCenter));if(GUI.Button(updateBtn,GUIContent.none,GUIStyle.none))NexusUpdater.OpenPanel();
        bool online=Application.internetReachability!=NetworkReachability.NotReachable;Rect dot=new Rect(width-104*z,height-barHeight+(barHeight-8*z)*.5f,8*z,8*z);GUI.color=online?new Color(.20f,.82f,.34f,1f):NexusVisualTheme.Red;GUI.DrawTexture(dot,Texture2D.whiteTexture);GUI.color=old;GUI.Label(new Rect(dot.x+12*z,height-barHeight,85*z,barHeight),online?"ONLINE":"OFFLINE",NexusVisualTheme.Label(Mathf.RoundToInt(10*z),online?new Color(.48f,.94f,.55f,1f):new Color(1f,.48f,.45f,1f),TextAnchor.MiddleLeft));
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
    private void DrawPlay(float top,float bottom,float width)
    {
        float z=Mathf.Clamp(Screen.dpi>0f?Screen.dpi/160f:(Application.isMobilePlatform?2.5f:1f),1f,3f);float rightWidth=Mathf.Clamp(width*.30f,180*z,250*z),rightX=width-rightWidth-8*z;float cardH=58*z,playH=60*z,gap=6*z,blockY=Mathf.Max(top+6*z,bottom-cardH-playH-gap-4*z);
        Rect modeCard=new Rect(rightX,blockY,rightWidth,cardH);NexusVisualTheme.DrawAngularPanel(modeCard,new Color(.008f,.035f,.05f,.94f),new Color(.16f,.68f,.75f,.88f),9*z);
        float arrowW=34*z;DrawVectorLine(new Vector2(modeCard.x+24*z,modeCard.center.y-7*z),new Vector2(modeCard.x+14*z,modeCard.center.y),2.2f*z,NexusVisualTheme.Cyan);DrawVectorLine(new Vector2(modeCard.x+14*z,modeCard.center.y),new Vector2(modeCard.x+24*z,modeCard.center.y+7*z),2.2f*z,NexusVisualTheme.Cyan);
        DrawVectorLine(new Vector2(modeCard.xMax-24*z,modeCard.center.y-7*z),new Vector2(modeCard.xMax-14*z,modeCard.center.y),2.2f*z,NexusVisualTheme.Cyan);DrawVectorLine(new Vector2(modeCard.xMax-14*z,modeCard.center.y),new Vector2(modeCard.xMax-24*z,modeCard.center.y+7*z),2.2f*z,NexusVisualTheme.Cyan);
        GUI.Label(new Rect(modeCard.x+arrowW,modeCard.y+5*z,modeCard.width-arrowW*2,23*z),ModeNames[mode],FitLabel(ModeNames[mode],modeCard.width-arrowW*2-4*z,Mathf.RoundToInt(15*z),14,NexusVisualTheme.Text,TextAnchor.MiddleCenter));GUI.Label(new Rect(modeCard.x+arrowW,modeCard.y+29*z,modeCard.width-arrowW*2,17*z),mode==0?"VIELAS  /  5V5 CONTRA BOTS":mode==1?"SITES A/B  /  PLANTAR E DEFUSAR":mode==3?"ESTANDE  /  MUNICAO INFINITA":"SQUAD TATICO  /  CONTRA IA",NexusVisualTheme.Label(Mathf.RoundToInt(11*z),NexusVisualTheme.Muted,TextAnchor.MiddleCenter,false));
        Rect prev=new Rect(modeCard.x,modeCard.y,arrowW,modeCard.height),next=new Rect(modeCard.xMax-arrowW,modeCard.y,arrowW,modeCard.height);if(GUI.Button(prev,GUIContent.none,GUIStyle.none))mode=(mode+ModeNames.Length-1)%ModeNames.Length;if(GUI.Button(next,GUIContent.none,GUIStyle.none))mode=(mode+1)%ModeNames.Length;if(GUI.Button(new Rect(modeCard.x+arrowW,modeCard.y,modeCard.width-arrowW*2,modeCard.height),GUIContent.none,GUIStyle.none))modeSelectionOpen=!modeSelectionOpen;
        // Round 7: featured-skin showcase (rarity + StatTrak kills).
        Rect showcase=new Rect(96*z,bottom-58*z,Mathf.Min(210*z,width*.30f),52*z);NexusVisualTheme.DrawAngularPanel(showcase,new Color(.02f,.05f,.07f,.90f),new Color(.85f,.65f,.15f,.85f),8*z);GUI.Label(new Rect(showcase.x+8*z,showcase.y+3*z,showcase.width-16*z,18*z),"VITRINE - SKIN EM DESTAQUE",NexusVisualTheme.Label(Mathf.RoundToInt(10*z),NexusVisualTheme.Muted,TextAnchor.MiddleLeft,false));string skinLine=NexusWeaponSystem.CurrentSkinName+" ["+NexusWeaponSystem.CurrentSkinRarity+"]  KILLS "+NexusWeaponSystem.CurrentSkinKills;GUI.Label(new Rect(showcase.x+8*z,showcase.y+20*z,showcase.width-16*z,26*z),skinLine,FitLabel(skinLine,showcase.width-18*z,Mathf.RoundToInt(14*z),Mathf.RoundToInt(10*z),NexusVisualTheme.Yellow,TextAnchor.MiddleLeft));
        Rect play=new Rect(rightX,modeCard.yMax+gap,rightWidth,playH);NexusVisualTheme.DrawAngularPanel(play,new Color(.96f,.31f,.045f,1f),new Color(1f,.64f,.25f,1f),11*z);float playPulse=0.96f+Mathf.Sin(Time.unscaledTime*2.1f)*0.04f;GUI.color=new Color(1f,playPulse,playPulse,1f);GUI.DrawTexture(play,NexusVisualTheme.OrangeGradient);GUI.color=Color.white;GUI.color=new Color(1f,1f,1f,0.16f);GUI.DrawTexture(new Rect(play.x+6f*z,play.y+3f*z,play.width-12f*z,2f*z),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(play.x+4*z,play.y+2*z,play.width-8*z,32*z),"JOGAR",NexusVisualTheme.Label(Mathf.RoundToInt(24*z),Color.white,TextAnchor.MiddleCenter));GUI.Label(new Rect(play.x+4*z,play.y+33*z,play.width-8*z,20*z),"BUSCAR PARTIDA",NexusVisualTheme.Label(Mathf.RoundToInt(12*z),new Color(1f,.94f,.88f,1f),TextAnchor.MiddleCenter));
        if(GUI.Button(play,GUIContent.none,GUIStyle.none)){StartMatch();}if(modeSelectionOpen)DrawModeSelection(modeCard,width,bottom);
    }
        private void DrawModeSelection(Rect anchor, float width, float bottom)
    {
        float z = Mathf.Clamp(Screen.dpi > 0f ? Screen.dpi / 160f : (Application.isMobilePlatform ? 2.5f : 1f), 1f, 3f);
        float panelWidth = Mathf.Min(300f * z, width - 24f * z);
        float panelHeight = 205f * z;
        Rect panel = new Rect(Mathf.Clamp(anchor.x - 4f * z, 8f * z, width - panelWidth - 8f * z),
            Mathf.Max(8f * z, anchor.y - panelHeight - 6f * z), panelWidth, panelHeight);
        NexusVisualTheme.DrawAngularPanel(panel, new Color(0.008f, 0.022f, 0.035f, 0.99f),
            NexusVisualTheme.Cyan, 12f);
        string[] options = { "TEAM DEATHMATCH  /  DM", "DEFUSE  /  SITES A E B", "COUNTER SQUAD  /  TATICO", "TREINO  /  ESTANDE DE TIRO" };
        for (int i = 0; i < options.Length; i++)
        {
            Rect option = new Rect(panel.x + 8f * z, panel.y + 6f * z + i * 49f * z, panel.width - 16f * z, 44f * z);
            bool locked = false;
            NexusVisualTheme.DrawAngularPanel(option,
                new Color(0.035f, 0.08f, 0.11f, locked ? 0.72f : 0.96f),
                locked ? new Color(0.28f, 0.40f, 0.45f, 0.55f) : NexusVisualTheme.Cyan, 8f);
            GUI.Label(new Rect(option.x + 10f, option.y, option.width - 20f, option.height),
                options[i], FitLabel(options[i], option.width - 24f, Mathf.RoundToInt(14*z), Mathf.RoundToInt(11*z),
                    locked ? NexusVisualTheme.Muted : (mode == i ? NexusVisualTheme.Cyan : NexusVisualTheme.Text),
                    TextAnchor.MiddleLeft));
            if (!locked && GUI.Button(option, GUIContent.none, GUIStyle.none))
            {
                mode = i;
                modeSelectionOpen = false;
                            }
        }
    }


    // 307: barra de progresso de jogo pronto (trilho, preenchimento
    // segmentado e rotulo), reusada em Eventos/Perfil/Missoes.
    private void DrawProgress(Rect rect, float fraction, Color color, string label)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.08f, 0.15f, 0.17f, 1f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(rect.x, rect.y,
            rect.width * Mathf.Clamp01(fraction), rect.height),
            Texture2D.whiteTexture);
        GUI.color = new Color(0.01f, 0.04f, 0.05f, 0.85f);
        for (int seg = 1; seg < 10; seg++)
            GUI.DrawTexture(new Rect(rect.x + rect.width * seg / 10f,
                rect.y, 2f, rect.height), Texture2D.whiteTexture);
        GUI.color = old;
        if (!string.IsNullOrEmpty(label))
            GUI.Label(new Rect(rect.x + 8f, rect.y - 1f, rect.width - 16f,
                rect.height + 2f), label,
                FitLabel(label, rect.width - 20f, cardBody.fontSize, 10,
                    Color.white, TextAnchor.MiddleLeft));
    }

    private void DrawStatRow(Rect rect, string label, string value, Color accent)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.020f, 0.065f, 0.080f, 0.92f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = accent;
        GUI.DrawTexture(new Rect(rect.x, rect.y, 4f, rect.height),
            Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(rect.x + 12f, rect.y, rect.width * 0.55f, rect.height),
            label, FitLabel(label, rect.width * 0.55f, cardBody.fontSize, 10,
                NexusVisualTheme.Muted, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(rect.x + rect.width * 0.55f, rect.y,
                rect.width * 0.45f - 10f, rect.height), value,
            FitLabel(value, rect.width * 0.45f - 14f, cardTitle.fontSize, 11,
                Color.white, TextAnchor.MiddleRight));
    }

    private void DrawMissions(float top, float bottom, float width)
    {
        float cardWidth = Mathf.Min(width - 32f, 620f);
        DrawBigCard(new Rect(16f, top + 8f, cardWidth, bottom * 0.30f),
            "M", "MISSAO DIARIA",
            "Elimine " + NexusAccountProgression.DailyKillGoal + " inimigos hoje:  " +
            Mathf.Min(NexusAccountProgression.DailyKills, NexusAccountProgression.DailyKillGoal) +
            "/" + NexusAccountProgression.DailyKillGoal + "   (+200 XP)", "");
        DrawBigCard(new Rect(16f, top + bottom * 0.34f, cardWidth, bottom * 0.30f),
            "S", "MISSAO SEMANAL",
            "Elimine " + NexusAccountProgression.WeeklyKillGoal + " inimigos na semana:  " +
            Mathf.Min(NexusAccountProgression.WeeklyKills, NexusAccountProgression.WeeklyKillGoal) +
            "/" + NexusAccountProgression.WeeklyKillGoal + "   (+500 XP)", "");
        DrawBigCard(new Rect(16f, top + bottom * 0.68f, cardWidth, bottom * 0.26f),
            "R", "PASSE LOCAL  /  TIER " + NexusAccountProgression.PassTier,
            "Tier sobe com seu nivel. Proximo tier no nivel " +
            NexusAccountProgression.NextPassTierLevel + ". Recompensas cosmeticas locais.", "");
    }

    private void DrawEvents(float top, float bottom, float width)
    {
        // 307: eventos com conteudo real (progresso das missoes do
        // jogador) ocupando a tela, operador visivel atras a direita.
        float h = bottom - top;
        float gap = 10f;
        float leftW = Mathf.Min(width * 0.60f, 640f);
        float rightX = 16f + leftW + gap;
        float rightW = Mathf.Max(150f, width - rightX - 16f);
        float cardH = (h - 24f - gap * 2f) / 3f;

        int daily = Mathf.Min(NexusAccountProgression.DailyKills,
            NexusAccountProgression.DailyKillGoal);
        int weekly = Mathf.Min(NexusAccountProgression.WeeklyKills,
            NexusAccountProgression.WeeklyKillGoal);
        int hsGoal = 50;
        int hs = Mathf.Min(NexusAccountProgression.TotalHeadshots, hsGoal);

        string[] heads = { "OPERAÇÃO DIÁRIA", "OPERAÇÃO SEMANAL", "CAÇADOR DE HEADSHOTS" };
        string[] bodies =
        {
            "Elimine " + NexusAccountProgression.DailyKillGoal +
                " inimigos hoje.  Recompensa: 300 créditos + XP",
            "Elimine " + NexusAccountProgression.WeeklyKillGoal +
                " inimigos na semana.  Recompensa: 800 créditos + XP",
            "Acerte " + hsGoal + " headshots no total.  Recompensa: prestígio de operador"
        };
        float[] fracs =
        {
            daily / (float)NexusAccountProgression.DailyKillGoal,
            weekly / (float)NexusAccountProgression.WeeklyKillGoal,
            hs / (float)hsGoal
        };
        string[] counts =
        {
            daily + " / " + NexusAccountProgression.DailyKillGoal,
            weekly + " / " + NexusAccountProgression.WeeklyKillGoal,
            hs + " / " + hsGoal
        };
        Color[] accents = { NexusVisualTheme.Cyan, NexusVisualTheme.Yellow,
            new Color(0.95f, 0.45f, 0.20f, 1f) };

        for (int i = 0; i < 3; i++)
        {
            Rect card = new Rect(16f, top + 8f + i * (cardH + gap), leftW, cardH);
            DrawBigCard(card, "E", heads[i], bodies[i],
                fracs[i] >= 1f ? "CONCLUÍDA" : "");
            DrawProgress(new Rect(card.x + 16f, card.yMax - 30f,
                    card.width - 32f, 16f), fracs[i], accents[i], counts[i]);
        }

        Rect side = new Rect(rightX, top + 8f, rightW, h - 16f);
        NexusVisualTheme.DrawAngularPanel(side,
            new Color(0.014f, 0.050f, 0.066f, 0.96f),
            NexusVisualTheme.Yellow, 12f);
        GUI.Label(new Rect(side.x + 14f, side.y + 8f, side.width - 28f, 30f),
            "OPERAÇÃO ATIVA", FitLabel("OPERAÇÃO ATIVA", side.width - 30f,
                cardTitle.fontSize, 12, NexusVisualTheme.Yellow,
                TextAnchor.MiddleLeft));
        float ry = side.y + 46f;
        float rowH = Mathf.Clamp(h * 0.11f, 34f, 52f);
        DrawStatRow(new Rect(side.x + 12f, ry, side.width - 24f, rowH),
            "NÍVEL", NexusAccountProgression.Level + " / " +
            NexusAccountProgression.RankName, NexusVisualTheme.Cyan);
        ry += rowH + 8f;
        DrawStatRow(new Rect(side.x + 12f, ry, side.width - 24f, rowH),
            "PASSE", "TIER " + NexusAccountProgression.PassTier,
            NexusVisualTheme.Yellow);
        ry += rowH + 8f;
        DrawStatRow(new Rect(side.x + 12f, ry, side.width - 24f, rowH),
            "CRÉDITOS", NexusAccountProgression.Credits + "",
            new Color(0.95f, 0.45f, 0.20f, 1f));
        ry += rowH + 14f;
        GUI.Label(new Rect(side.x + 14f, ry, side.width - 28f, 24f),
            "PROGRESSO DO NÍVEL", tiny);
        DrawProgress(new Rect(side.x + 12f, ry + 24f, side.width - 24f, 16f),
            NexusAccountProgression.LevelProgress, NexusVisualTheme.Cyan,
            NexusAccountProgression.XPIntoLevel + " / " +
            NexusAccountProgression.XPForNextLevel + " XP");
        Rect btn = new Rect(side.x + 12f, side.yMax - 54f, side.width - 24f, 42f);
        NexusVisualTheme.DrawAngularPanel(btn,
            new Color(0.85f, 0.38f, 0.05f, 1f), NexusVisualTheme.Yellow, 10f);
        GUI.Label(btn, "VER MISSÕES",
            NexusVisualTheme.Label(cardTitle.fontSize, Color.white,
                TextAnchor.MiddleCenter));
        if (GUI.Button(btn, GUIContent.none, GUIStyle.none))
            tab = Tab.Missions;
    }

    private void DrawBattlePass(float top, float bottom, float width)
    {
        DrawBigCard(new Rect(16f, top + 8f, Mathf.Min(width - 32f, 620f), bottom * 0.48f),
            "P", "PASSE",
            "Acompanhe sua progressão, níveis e recompensas da temporada.", "");
        DrawBigCard(new Rect(16f, top + bottom * 0.52f, Mathf.Min(width - 32f, 620f), bottom * 0.30f),
            "LV", "NÍVEL " + NexusAccountProgression.Level,
            NexusAccountProgression.XPIntoLevel + " / " + NexusAccountProgression.XPForNextLevel + " XP para o próximo nível", "");
    }

    /// <summary>Large card with icon, title, description and an optional action button.</summary>
    private void DrawBigCard(Rect rect, string icon, string heading, string body, string action = "", System.Action onClick = null)
    {
        // 307: card opaco de jogo pronto (antes translucido/marrom
        // vazio): fundo solido, faixa superior, acento lateral e
        // icone em circulo.
        NexusVisualTheme.DrawAngularPanel(rect,
            new Color(0.016f, 0.055f, 0.070f, 1f),
            new Color(0.16f, 0.48f, 0.54f, 0.90f), 12f);
        Color old = GUI.color;
        GUI.color = new Color(0.030f, 0.10f, 0.12f, 1f);
        GUI.DrawTexture(new Rect(rect.x + 3f, rect.y + 3f,
            rect.width - 6f, Mathf.Min(44f, rect.height * 0.34f)),
            Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(new Rect(rect.x + 3f, rect.y + 3f, 5f,
            rect.height - 6f), Texture2D.whiteTexture);
        GUI.color = old;

        float iconSize = Mathf.Min(rect.height * 0.46f, 40f);
        Rect iconRect = new Rect(rect.x + 16f,
            rect.y + (Mathf.Min(44f, rect.height * 0.34f) - iconSize) * 0.5f + 3f,
            iconSize, iconSize);
        DrawIconCircle(iconRect, new Color(0.04f, 0.20f, 0.24f, 1f));
        int iconKind = heading.Contains("EVENT") || heading.Contains("MISS") ||
                heading.Contains("OPERA") || heading.Contains("CAÇADOR") ? 3 :
            heading.Contains("PASSE") || heading.Contains("RECOMP") ? 4 :
            heading.Contains("LOJA") ? 2 :
            heading.Contains("ARMA") || heading.Contains("AKM") ||
                heading.Contains("PISTOLA") ? 0 : 1;
        DrawNavIcon(new Rect(iconRect.x + iconSize * 0.18f,
            iconRect.y + iconSize * 0.18f, iconSize * 0.64f, iconSize * 0.64f),
            iconKind, NexusVisualTheme.Cyan);

        float textX = iconRect.xMax + 14f;
        float textW = rect.width - (textX - rect.x) - 14f;
        GUI.Label(new Rect(textX, rect.y + 6f, textW, 34f), heading,
            FitLabel(heading, textW, cardTitle.fontSize, 14,
                Color.white, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(rect.x + 16f, rect.y + Mathf.Min(50f, rect.height * 0.40f),
                rect.width - 32f, rect.height * 0.42f), body, cardBody);

        if (!string.IsNullOrEmpty(action))
        {
            Rect actionRect = new Rect(rect.xMax - 140f, rect.y + 8f, 128f, 32f);
            NexusVisualTheme.DrawAngularPanel(actionRect,
                new Color(0.05f, 0.30f, 0.16f, 1f),
                new Color(0.25f, 0.85f, 0.45f, 1f), 8f);
            GUI.Label(actionRect, action,
                NexusVisualTheme.Label(cardBody.fontSize, Color.white,
                    TextAnchor.MiddleCenter));
            if (onClick != null && GUI.Button(actionRect, GUIContent.none, GUIStyle.none))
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

    // Round 9 (prints build 273): Arsenal was a left column with the right
    // half empty and action buttons clipped by the card edge. Now: weapon
    // list on the left, big preview + stat bars + actions on the right,
    // every button fully inside its panel.
    private static readonly string[] ArsenalNames =
        { "RIFLE", "PISTOLA", "SNIPER", "FACA", "SMG", "SHOTGUN" };
    private static readonly string[] ArsenalDesc =
    {
        "34 dano / 30 tiros / medio alcance",
        "40 dano / 15 tiros / curta distancia",
        "100 dano / 5 tiros / longo alcance",
        "55 dano / corpo a corpo",
        "22 dano / 32 tiros / tiro rapido",
        "8 projeteis / 6 tiros / de perto"
    };
    // dano, cadencia, alcance (0..1) for the preview bars
    private static readonly float[,] ArsenalStats =
    {
        { 0.55f, 0.75f, 0.70f }, { 0.45f, 0.45f, 0.35f },
        { 1.00f, 0.15f, 1.00f }, { 0.65f, 0.35f, 0.05f },
        { 0.35f, 1.00f, 0.40f }, { 0.90f, 0.25f, 0.20f }
    };

    private void DrawWeapons(float top, float bottom, float w)
    {
        float h = bottom - top;
        float gap = 10f;
        float listW = Mathf.Clamp(w * 0.36f, 220f, 430f);
        float cardH = (h - 12f - gap * 5f) / 6f;
        arsenalSelection = Mathf.Clamp(arsenalSelection, 0, 5);

        for (int i = 0; i < 6; i++)
        {
            Rect card = new Rect(16f, top + 6f + i * (cardH + gap), listW, cardH);
            bool selected = i == arsenalSelection;
            NexusVisualTheme.DrawAngularPanel(card,
                selected ? new Color(0.020f, 0.10f, 0.12f, 0.97f)
                         : new Color(0.02f, 0.04f, 0.05f, 0.88f),
                selected ? NexusVisualTheme.Cyan : NexusVisualTheme.Yellow, 10f);
            DrawWeaponSilhouette(new Rect(card.x + 8f, card.y + 6f,
                Mathf.Min(92f, listW * 0.34f), cardH - 12f), i,
                selected ? NexusVisualTheme.Cyan : NexusVisualTheme.Muted);
            float tx = card.x + Mathf.Min(104f, listW * 0.38f);
            GUI.Label(new Rect(tx, card.y + 4f, card.xMax - tx - 10f, cardH * 0.52f),
                ArsenalNames[i], FitLabel(ArsenalNames[i], card.xMax - tx - 10f,
                    cardTitle.fontSize, 13,
                    selected ? Color.white : NexusVisualTheme.Cyan,
                    TextAnchor.MiddleLeft));
            GUI.Label(new Rect(tx, card.y + cardH * 0.52f, card.xMax - tx - 10f,
                cardH * 0.44f), ArsenalDesc[i],
                FitLabel(ArsenalDesc[i], card.xMax - tx - 10f,
                    cardBody.fontSize, 10, NexusVisualTheme.Muted,
                    TextAnchor.MiddleLeft));
            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
            {
                arsenalSelection = i;
                            }
        }

        // Preview panel (right half, previously empty)
        float px = 16f + listW + gap;
        Rect panel = new Rect(px, top + 6f, w - px - 16f, h - 12f);
        NexusVisualTheme.DrawAngularPanel(panel,
            new Color(0.012f, 0.035f, 0.045f, 0.96f), NexusVisualTheme.Cyan, 12f);
        int sel = arsenalSelection;
        GUI.Label(new Rect(panel.x + 16f, panel.y + 8f, panel.width - 32f, 34f),
            ArsenalNames[sel], title);
        string sub = sel == 0
            ? "SKIN: " + NexusWeaponSystem.CurrentSkinName + " [" +
              NexusWeaponSystem.CurrentSkinRarity + "]  KILLS " +
              NexusWeaponSystem.CurrentSkinKills
            : sel == 1 ? "ADESIVO: " + NexusWeaponSystem.CurrentStickerName
            : sel == 2 ? "AMULETO: " + NexusWeaponSystem.CurrentCharmName +
                         "  /  escopo dedicado"
            : sel == 4 ? "SILENCIADOR " +
                         (PlayerPrefs.GetInt("NEXUS_SILENCER", 0) == 1 ? "ON" : "OFF")
            : ArsenalDesc[sel];
        GUI.Label(new Rect(panel.x + 16f, panel.y + 42f, panel.width - 32f, 26f),
            sub, FitLabel(sub, panel.width - 32f, cardTitle.fontSize, 12,
                NexusVisualTheme.Cyan, TextAnchor.MiddleLeft));

        // Round 299: palco de hangar (grade, halo, chao) + arma
        // preenchida na cor da skin/acento, nao linha branca no vazio.
        Rect stage = new Rect(panel.x + 16f, panel.y + 74f,
            panel.width - 32f,
            Mathf.Clamp(panel.height - 240f, 64f, panel.height * 0.42f));
        Color old = GUI.color;
        Color skinCol = NexusWeaponSystem.SkinColorAt(
            NexusWeaponSystem.CurrentSkinIndex);
        GUI.color = new Color(0.016f, 0.045f, 0.060f, 1f);
        GUI.DrawTexture(stage, Texture2D.whiteTexture);
        GUI.color = new Color(skinCol.r, skinCol.g, skinCol.b, 0.20f);
        GUI.DrawTexture(new Rect(stage.x, stage.y, stage.width, stage.height * 0.55f),
            Texture2D.whiteTexture);
        GUI.color = new Color(0.35f, 0.75f, 0.82f, 0.10f);
        for (int gx = 1; gx < 8; gx++)
            GUI.DrawTexture(new Rect(stage.x + stage.width * gx / 8f, stage.y,
                1f, stage.height), Texture2D.whiteTexture);
        for (int gy = 1; gy < 4; gy++)
            GUI.DrawTexture(new Rect(stage.x, stage.y + stage.height * gy / 4f,
                stage.width, 1f), Texture2D.whiteTexture);
        GUI.color = new Color(0f, 0f, 0f, 0.38f);
        GUI.DrawTexture(new Rect(stage.x, stage.yMax - stage.height * 0.16f,
            stage.width, stage.height * 0.16f), Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(new Rect(stage.x, stage.y, 4f, stage.height),
            Texture2D.whiteTexture);
        GUI.color = old;
        DrawWeaponSilhouette(stage, sel,
            sel == 0 ? skinCol : NexusVisualTheme.Cyan);

        // Stat bars
        string[] statNames = { "DANO", "CADENCIA", "ALCANCE" };
        float barY = stage.yMax + 12f;
        float barH = Mathf.Clamp(panel.height * 0.055f, 14f, 22f);
        for (int i = 0; i < 3; i++)
        {
            GUI.Label(new Rect(panel.x + 16f, barY, 110f, barH), statNames[i],
                cardBody);
            Rect track = new Rect(panel.x + 126f, barY + barH * 0.22f,
                panel.width - 126f - 70f, barH * 0.56f);
            GUI.color = new Color(0.10f, 0.16f, 0.18f, 1f);
            GUI.DrawTexture(track, Texture2D.whiteTexture);
            GUI.color = NexusVisualTheme.Yellow;
            float fillW = track.width * ArsenalStats[sel, i];
            GUI.DrawTexture(new Rect(track.x, track.y, fillW, track.height),
                Texture2D.whiteTexture);
            GUI.color = new Color(0.02f, 0.05f, 0.06f, 0.9f);
            for (int seg = 1; seg < 10; seg++)
                GUI.DrawTexture(new Rect(track.x + track.width * seg / 10f,
                    track.y, 2f, track.height), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(track.xMax + 8f, barY, 54f, barH),
                Mathf.RoundToInt(ArsenalStats[sel, i] * 100f) + "", cardBody);
            barY += barH + 6f;
        }

        // Actions, fully inside the panel
        float btnH = Mathf.Clamp(panel.height * 0.13f, 36f, 52f);
        Rect btn = new Rect(panel.x + 16f, panel.yMax - btnH - 14f,
            panel.width - 32f, btnH);
        NexusVisualTheme.DrawAngularPanel(btn,
            new Color(0.55f, 0.20f, 0.03f, 0.97f), NexusVisualTheme.Yellow, 10f);
        if (sel == 0)
        {
            GUI.Label(btn, "TROCAR SKIN (suas skins)",
                NexusVisualTheme.Label(cardTitle.fontSize, Color.white,
                    TextAnchor.MiddleCenter));
            if (GUI.Button(btn, GUIContent.none, GUIStyle.none))
                NexusWeaponSystem.CycleSkin();
        }
        else if (sel == 1)
        {
            GUI.Label(btn, "TROCAR ADESIVO",
                NexusVisualTheme.Label(cardTitle.fontSize, Color.white,
                    TextAnchor.MiddleCenter));
            if (GUI.Button(btn, GUIContent.none, GUIStyle.none))
                NexusWeaponSystem.CycleSticker();
        }
        else if (sel == 2)
        {
            GUI.Label(btn, "TROCAR AMULETO",
                NexusVisualTheme.Label(cardTitle.fontSize, Color.white,
                    TextAnchor.MiddleCenter));
            if (GUI.Button(btn, GUIContent.none, GUIStyle.none))
                NexusWeaponSystem.CycleCharm();
        }
        else if (sel == 4)
        {
            GUI.Label(btn, "SILENCIADOR: " +
                    (PlayerPrefs.GetInt("NEXUS_SILENCER", 0) == 1 ? "ON" : "OFF"),
                NexusVisualTheme.Label(cardTitle.fontSize, Color.white,
                    TextAnchor.MiddleCenter));
            if (GUI.Button(btn, GUIContent.none, GUIStyle.none))
            {
                PlayerPrefs.SetInt("NEXUS_SILENCER",
                    PlayerPrefs.GetInt("NEXUS_SILENCER", 0) == 1 ? 0 : 1);
                PlayerPrefs.Save();
            }
        }
        else
        {
            GUI.Label(btn, ArsenalDesc[sel], subtitle);
        }
        Rect shopBtn = new Rect(panel.x + 16f, btn.y - btnH - 8f,
            panel.width - 32f, btnH);
        NexusVisualTheme.DrawAngularPanel(shopBtn,
            new Color(0.020f, 0.09f, 0.11f, 0.97f), NexusVisualTheme.Cyan, 10f);
        GUI.Label(shopBtn, "LOJA DE SKINS  /  SALDO " +
                NexusAccountProgression.Credits,
            NexusVisualTheme.Label(cardTitle.fontSize, NexusVisualTheme.Text,
                TextAnchor.MiddleCenter));
        if (GUI.Button(shopBtn, GUIContent.none, GUIStyle.none))
            tab = Tab.Store;
    }

    // Round 299: arma preenchida e detalhada (corpo grafite, detalhes na
    // cor da skin/acento, realce superior) em vez da linha branca dos
    // prints da 298. Tudo com barras grossas do DrawVectorLine, sem custo
    // de textura e sem copiar asset/IP.
    private static void Bar(Vector2 c, float x1, float y1, float x2, float y2,
        float thickness, Color color)
    {
        DrawVectorLine(c + new Vector2(x1, y1), c + new Vector2(x2, y2),
            thickness, color);
    }

    private static void DrawWeaponSilhouette(Rect rect, int weapon, Color color)
    {
        Vector2 c = rect.center;
        // 307: preview grande de verdade - espessura pela altura do
        // palco, nao pelo menor lado (rifle cru/fino no print).
        float u = Mathf.Clamp(rect.height, 36f, 240f);
        float len = rect.width * 0.44f;
        float t = Mathf.Max(2.5f, u * 0.075f);
        Color body = Color.Lerp(new Color(0.10f, 0.11f, 0.12f), color, 0.38f);
        Color dark = Color.Lerp(new Color(0.05f, 0.055f, 0.06f), color, 0.18f);
        Color accent = color;
        Color hi = new Color(1f, 1f, 1f, 0.55f);
        // Sombra no chao do palco.
        Bar(c, -len * 0.80f, u * 0.46f, len * 0.85f, u * 0.46f, t * 0.7f,
            new Color(0f, 0f, 0f, 0.35f));

        switch (weapon)
        {
            case 1: // pistola: slide, frame, empunhadura, gatilho, mira
                Bar(c, -len * 0.52f, -u * 0.16f, len * 0.58f, -u * 0.16f, t * 2.6f, body);
                Bar(c, -len * 0.52f, -u * 0.24f, len * 0.58f, -u * 0.24f, t * 0.8f, hi);
                Bar(c, len * 0.58f, -u * 0.16f, len * 0.66f, -u * 0.16f, t * 1.6f, dark);
                Bar(c, -len * 0.46f, -u * 0.02f, len * 0.40f, -u * 0.02f, t * 1.5f, dark);
                Bar(c, -len * 0.30f, -u * 0.02f, -len * 0.46f, u * 0.40f, t * 2.4f, body);
                Bar(c, -len * 0.34f, u * 0.10f, -len * 0.46f, u * 0.36f, t * 0.9f, accent);
                Bar(c, -len * 0.46f, u * 0.42f, -len * 0.30f, u * 0.42f, t * 1.1f, dark);
                Bar(c, -len * 0.05f, -u * 0.02f, len * 0.12f, u * 0.10f, t * 0.8f, dark);
                Bar(c, len * 0.48f, -u * 0.30f, len * 0.48f, -u * 0.20f, t * 0.9f, accent);
                Bar(c, -len * 0.44f, -u * 0.30f, -len * 0.44f, -u * 0.20f, t * 0.9f, accent);
                break;

            case 3: // faca: lamina afilada com fio, guarda, cabo
                Bar(c, -len * 0.18f, u * 0.10f, len * 0.55f, -u * 0.22f, t * 2.2f, body);
                Bar(c, len * 0.30f, -u * 0.12f, len * 0.72f, -u * 0.34f, t * 1.2f, body);
                Bar(c, -len * 0.12f, u * 0.16f, len * 0.62f, -u * 0.24f, t * 0.7f, hi);
                Bar(c, -len * 0.24f, u * 0.02f, -len * 0.10f, u * 0.24f, t * 1.4f, accent);
                Bar(c, -len * 0.20f, u * 0.14f, -len * 0.62f, u * 0.34f, t * 2.0f, dark);
                Bar(c, -len * 0.34f, u * 0.20f, -len * 0.52f, u * 0.29f, t * 0.8f, accent);
                Bar(c, -len * 0.62f, u * 0.34f, -len * 0.70f, u * 0.38f, t * 1.6f, body);
                break;

            case 4: // SMG: corpo curto, carregador longo, red dot, coronha
                Bar(c, -len * 0.62f, -u * 0.10f, len * 0.62f, -u * 0.10f, t * 2.8f, body);
                Bar(c, -len * 0.62f, -u * 0.19f, len * 0.62f, -u * 0.19f, t * 0.7f, hi);
                Bar(c, len * 0.62f, -u * 0.10f, len * 0.82f, -u * 0.10f, t * 1.7f, dark);
                Bar(c, -len * 0.62f, -u * 0.10f, -len * 0.86f, u * 0.06f, t * 1.8f, dark);
                Bar(c, len * 0.02f, -u * 0.02f, -len * 0.06f, u * 0.40f, t * 2.0f, body);
                Bar(c, -len * 0.01f, u * 0.12f, -len * 0.04f, u * 0.34f, t * 0.8f, accent);
                Bar(c, -len * 0.38f, -u * 0.02f, -len * 0.50f, u * 0.26f, t * 1.7f, dark);
                Bar(c, len * 0.18f, -u * 0.28f, len * 0.38f, -u * 0.28f, t * 1.5f, dark);
                Bar(c, len * 0.28f, -u * 0.28f, len * 0.28f, -u * 0.18f, t * 0.9f, accent);
                break;

            case 5: // shotgun: tubo longo, pump de madeira, coronha
                Bar(c, -len * 0.55f, -u * 0.14f, len * 0.88f, -u * 0.14f, t * 1.9f, body);
                Bar(c, -len * 0.55f, -u * 0.20f, len * 0.88f, -u * 0.20f, t * 0.6f, hi);
                Bar(c, -len * 0.55f, u * 0.02f, len * 0.72f, u * 0.02f, t * 1.3f, dark);
                Bar(c, len * 0.18f, u * 0.02f, len * 0.52f, u * 0.02f, t * 2.2f,
                    Color.Lerp(new Color(0.45f, 0.30f, 0.16f), accent, 0.35f));
                Bar(c, -len * 0.55f, -u * 0.08f, -len * 0.88f, u * 0.14f, t * 2.2f, body);
                Bar(c, -len * 0.30f, -u * 0.02f, -len * 0.42f, u * 0.24f, t * 1.6f, dark);
                Bar(c, len * 0.80f, -u * 0.22f, len * 0.80f, -u * 0.14f, t * 0.8f, accent);
                break;

            case 2: // sniper: cano longo, luneta, coronha, bipé
                Bar(c, -len * 0.60f, -u * 0.04f, len * 0.92f, -u * 0.04f, t * 1.5f, body);
                Bar(c, len * 0.55f, -u * 0.04f, len * 0.92f, -u * 0.04f, t * 0.9f, dark);
                Bar(c, -len * 0.60f, -u * 0.04f, -len * 0.88f, u * 0.14f, t * 2.4f, body);
                Bar(c, -len * 0.18f, -u * 0.22f, len * 0.34f, -u * 0.22f, t * 1.9f, dark);
                Bar(c, len * 0.34f, -u * 0.22f, len * 0.42f, -u * 0.22f, t * 2.3f, body);
                Bar(c, len * 0.40f, -u * 0.22f, len * 0.40f, -u * 0.22f, t * 1.2f, accent);
                Bar(c, -len * 0.05f, -u * 0.14f, -len * 0.05f, -u * 0.06f, t * 0.9f, dark);
                Bar(c, len * 0.22f, -u * 0.14f, len * 0.22f, -u * 0.06f, t * 0.9f, dark);
                Bar(c, -len * 0.28f, u * 0.02f, -len * 0.40f, u * 0.26f, t * 1.6f, dark);
                Bar(c, len * 0.48f, u * 0.02f, len * 0.62f, u * 0.34f, t * 0.9f, dark);
                Bar(c, len * 0.48f, u * 0.02f, len * 0.36f, u * 0.34f, t * 0.9f, dark);
                break;

            default: // rifle: receptor, guarda-mao, cano, mag curvo, coronha
                Bar(c, -len * 0.58f, -u * 0.10f, len * 0.30f, -u * 0.10f, t * 2.8f, body);
                Bar(c, len * 0.30f, -u * 0.10f, len * 0.72f, -u * 0.10f, t * 2.1f, dark);
                Bar(c, len * 0.72f, -u * 0.10f, len * 0.92f, -u * 0.10f, t * 1.3f, body);
                Bar(c, -len * 0.58f, -u * 0.19f, len * 0.72f, -u * 0.19f, t * 0.7f, hi);
                Bar(c, len * 0.36f, -u * 0.10f, len * 0.66f, -u * 0.10f, t * 0.9f, accent);
                Bar(c, -len * 0.58f, -u * 0.10f, -len * 0.88f, u * 0.08f, t * 2.0f, body);
                Bar(c, -len * 0.02f, -u * 0.02f, -len * 0.10f, u * 0.20f, t * 1.9f, body);
                Bar(c, -len * 0.10f, u * 0.20f, -len * 0.20f, u * 0.38f, t * 1.7f, body);
                Bar(c, -len * 0.06f, u * 0.08f, -len * 0.15f, u * 0.30f, t * 0.8f, accent);
                Bar(c, -len * 0.38f, -u * 0.02f, -len * 0.50f, u * 0.24f, t * 1.7f, dark);
                Bar(c, len * 0.02f, -u * 0.26f, len * 0.24f, -u * 0.26f, t * 1.4f, dark);
                Bar(c, len * 0.13f, -u * 0.26f, len * 0.13f, -u * 0.26f, t * 1.0f, accent);
                Bar(c, len * 0.80f, -u * 0.20f, len * 0.80f, -u * 0.12f, t * 0.8f, dark);
                // 307: detalhes do rifle - trilho segmentado, camuflagem
                // da skin, freio de boca, coronha e textura do grip.
                for (int rail = 0; rail < 6; rail++)
                    Bar(c, -len * 0.50f + rail * len * 0.17f, -u * 0.20f,
                        -len * 0.50f + rail * len * 0.17f, -u * 0.13f,
                        t * 0.55f, dark);
                for (int patch = 0; patch < 5; patch++)
                    Bar(c, -len * 0.52f + patch * len * 0.26f, -u * 0.10f,
                        -len * 0.34f + patch * len * 0.26f, -u * 0.10f,
                        t * 1.1f, accent);
                Bar(c, len * 0.86f, -u * 0.16f, len * 0.86f, -u * 0.04f, t * 0.6f, dark);
                Bar(c, len * 0.92f, -u * 0.16f, len * 0.92f, -u * 0.04f, t * 0.6f, dark);
                Bar(c, -len * 0.88f, u * 0.08f, -len * 0.88f, u * 0.20f, t * 1.5f, dark);
                Bar(c, -len * 0.44f, u * 0.06f, -len * 0.52f, u * 0.20f, t * 0.6f, accent);
                Bar(c, len * 0.34f, -u * 0.02f, len * 0.68f, -u * 0.02f, t * 0.7f, accent);
                break;
        }
    }

    // Round 9: functional local store. Credits are earned in matches and
    // missions (NexusAccountProgression), never real money. Tap a card to
    // buy (if affordable) or equip (if owned).
    private void DrawStore(float top, float bottom, float w)
    {
        float h = bottom - top;
        float headerH = Mathf.Clamp(h * 0.14f, 44f, 64f);
        Rect header = new Rect(16f, top + 6f, w - 32f, headerH);
        NexusVisualTheme.DrawAngularPanel(header,
            new Color(0.02f, 0.05f, 0.06f, 0.96f), NexusVisualTheme.Yellow, 10f);
        GUI.Label(new Rect(header.x + 16f, header.y, header.width * 0.55f, headerH),
            "LOJA DE OPERACAO", title);
        GUI.Label(new Rect(header.x + header.width * 0.55f, header.y,
                header.width * 0.45f - 16f, headerH),
            "SALDO: " + NexusAccountProgression.Credits + " CREDITOS",
            FitLabel("SALDO: " + NexusAccountProgression.Credits + " CREDITOS",
                header.width * 0.45f - 16f, cardTitle.fontSize, 12,
                NexusVisualTheme.Cyan, TextAnchor.MiddleRight));

        // Items: 9 skins + 4 stickers + 4 charms = 17 cards, 4 columns.
        int total = NexusWeaponSystem.SkinCount +
                    (NexusWeaponSystem.StickerCount - 1) +
                    (NexusWeaponSystem.CharmCount - 1);
        int cols = w >= 900f ? 5 : 4;
        int rows = Mathf.CeilToInt(total / (float)cols);
        float gap = 8f;
        float gridTop = top + 6f + headerH + gap;
        float cardW = (w - 32f - gap * (cols - 1)) / cols;
        float cardH = (bottom - gridTop - 6f - gap * (rows - 1)) / rows;

        for (int n = 0; n < total; n++)
        {
            int col = n % cols;
            int row = n / cols;
            Rect card = new Rect(16f + col * (cardW + gap),
                gridTop + row * (cardH + gap), cardW, cardH);
            DrawStoreCard(card, n);
        }
    }

    private void DrawStoreCard(Rect card, int n)
    {
        int skinCount = NexusWeaponSystem.SkinCount;
        int stickerCount = NexusWeaponSystem.StickerCount - 1;
        string kind;
        string name;
        string rarity;
        Color swatch;
        int price;
        bool owned;
        bool equipped;
        System.Action onTap;

        if (n < skinCount)
        {
            int i = n;
            kind = "SKIN RIFLE";
            name = NexusWeaponSystem.SkinNameAt(i);
            rarity = NexusWeaponSystem.SkinRarityAt(i);
            swatch = NexusWeaponSystem.SkinColorAt(i);
            price = NexusWeaponSystem.SkinPriceAt(i);
            owned = NexusWeaponSystem.IsSkinOwned(i);
            equipped = NexusWeaponSystem.CurrentSkinIndex == i;
            onTap = () =>
            {
                if (NexusWeaponSystem.IsSkinOwned(i))
                    NexusWeaponSystem.EquipSkin(i);
                else if (NexusAccountProgression.SpendCredits(
                             NexusWeaponSystem.SkinPriceAt(i)))
                {
                    NexusWeaponSystem.UnlockSkin(i);
                    NexusWeaponSystem.EquipSkin(i);
                    notice = "Skin " + NexusWeaponSystem.SkinNameAt(i) + " comprada!";
                }
                else notice = "Creditos insuficientes. Jogue partidas e missoes.";
            };
        }
        else if (n < skinCount + stickerCount)
        {
            int i = n - skinCount + 1;
            kind = "ADESIVO";
            name = NexusWeaponSystem.StickerNameAt(i);
            rarity = "RARA";
            swatch = NexusWeaponSystem.StickerColorAt(i);
            price = NexusWeaponSystem.StickerPriceAt(i);
            owned = NexusWeaponSystem.IsStickerOwned(i);
            equipped = NexusWeaponSystem.CurrentStickerIndex == i;
            onTap = () =>
            {
                if (NexusWeaponSystem.IsStickerOwned(i))
                    NexusWeaponSystem.EquipSticker(i);
                else if (NexusAccountProgression.SpendCredits(
                             NexusWeaponSystem.StickerPriceAt(i)))
                {
                    NexusWeaponSystem.UnlockSticker(i);
                    NexusWeaponSystem.EquipSticker(i);
                    notice = "Adesivo " + NexusWeaponSystem.StickerNameAt(i) + " comprado!";
                }
                else notice = "Creditos insuficientes. Jogue partidas e missoes.";
            };
        }
        else
        {
            int i = n - skinCount - stickerCount + 1;
            kind = "AMULETO";
            name = NexusWeaponSystem.CharmNameAt(i);
            rarity = "EPICA";
            swatch = NexusWeaponSystem.CharmColorAt(i);
            price = NexusWeaponSystem.CharmPriceAt(i);
            owned = NexusWeaponSystem.IsCharmOwned(i);
            equipped = NexusWeaponSystem.CurrentCharmIndex == i;
            onTap = () =>
            {
                if (NexusWeaponSystem.IsCharmOwned(i))
                    NexusWeaponSystem.EquipCharm(i);
                else if (NexusAccountProgression.SpendCredits(
                             NexusWeaponSystem.CharmPriceAt(i)))
                {
                    NexusWeaponSystem.UnlockCharm(i);
                    NexusWeaponSystem.EquipCharm(i);
                    notice = "Amuleto " + NexusWeaponSystem.CharmNameAt(i) + " comprado!";
                }
                else notice = "Creditos insuficientes. Jogue partidas e missoes.";
            };
        }

        Color edge = equipped ? NexusVisualTheme.Cyan
            : rarity == "LENDARIA" ? new Color(0.95f, 0.72f, 0.20f)
            : rarity == "EPICA" ? new Color(0.62f, 0.35f, 0.95f)
            : rarity == "RARA" ? new Color(0.25f, 0.55f, 0.95f)
            : NexusVisualTheme.Yellow;
        NexusVisualTheme.DrawAngularPanel(card,
            new Color(0.02f, 0.04f, 0.05f, 0.94f), edge, 8f);

        Color old = GUI.color;
        Rect sw = new Rect(card.x + 8f, card.y + 8f,
            card.width - 16f, Mathf.Max(14f, card.height * 0.36f));
        GUI.color = new Color(swatch.r * 0.45f, swatch.g * 0.45f,
            swatch.b * 0.45f, 1f);
        GUI.DrawTexture(sw, Texture2D.whiteTexture);
        GUI.color = new Color(swatch.r, swatch.g, swatch.b, 0.85f);
        GUI.DrawTexture(new Rect(sw.x, sw.y, sw.width, sw.height * 0.55f),
            Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, 0.16f);
        for (int stripe = 0; stripe < 4; stripe++)
            DrawVectorLine(new Vector2(sw.x + sw.width * (0.12f + stripe * 0.24f), sw.yMax),
                new Vector2(sw.x + sw.width * (0.30f + stripe * 0.24f), sw.y),
                3f, new Color(1f, 1f, 1f, 0.16f));
        GUI.color = edge;
        GUI.DrawTexture(new Rect(card.x + 8f, card.y + 4f, card.width - 16f, 3f),
            Texture2D.whiteTexture);
        GUI.color = old;
        DrawWeaponSilhouette(new Rect(card.x + 8f, card.y + 8f,
            card.width - 16f, Mathf.Max(14f, card.height * 0.36f)),
            kind == "SKIN RIFLE" ? 0 : kind == "ADESIVO" ? 3 : 1, swatch);
        if (equipped)
        {
            Color prev = GUI.color;
            GUI.color = NexusVisualTheme.Cyan;
            GUI.DrawTexture(new Rect(card.x + 8f, card.y + 8f, 4f,
                card.height - 16f), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        float ty = card.y + card.height * 0.36f;
        GUI.Label(new Rect(card.x + 8f, ty, card.width - 16f, card.height * 0.24f),
            name, FitLabel(name, card.width - 16f, cardTitle.fontSize, 11,
                Color.white, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(card.x + 8f, ty + card.height * 0.24f,
                card.width - 16f, card.height * 0.20f),
            kind + " / " + rarity,
            FitLabel(kind + " / " + rarity, card.width - 16f,
                cardBody.fontSize, 9, edge, TextAnchor.MiddleLeft));
        string action = equipped ? "EQUIPADO"
            : owned ? "EQUIPAR"
            : price + " CREDITOS";
        GUI.color = equipped ? new Color(0.02f, 0.30f, 0.34f, 0.95f)
            : owned ? new Color(0.05f, 0.22f, 0.10f, 0.95f)
            : new Color(0.42f, 0.20f, 0.03f, 0.95f);
        GUI.DrawTexture(new Rect(card.x + 8f, card.yMax - card.height * 0.25f,
            card.width - 16f, card.height * 0.23f), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(card.x + 8f, card.yMax - card.height * 0.24f,
                card.width - 16f, card.height * 0.22f), action,
            FitLabel(action, card.width - 16f, cardBody.fontSize, 10,
                equipped ? NexusVisualTheme.Cyan : NexusVisualTheme.Text,
                TextAnchor.MiddleCenter));
        if (GUI.Button(card, GUIContent.none, GUIStyle.none))
        {
            onTap();
                    }
    }

    // Round 298: configuracoes estilo referencia - dois cards (mira /
    // jogo), toggles com pill, FPS e graficos segmentados, tudo escalado
    // pelo DPI e preenchendo a tela (antes unit travava em 72px e sobrava
    // metade da tela vazia no iPhone, com titulo duplicado).
    private void DrawSettings(float top, float bottom, float w)
    {
        float z = Mathf.Clamp(Screen.dpi > 0f ? Screen.dpi / 160f :
            (Application.isMobilePlatform ? 2.5f : 1f), 1f, 3f);
        float x = 14f * z;
        float contentW = Mathf.Max(180f, w - 28f * z);
        float contentTop = top + 8f * z;
        float contentHeight = Mathf.Max(120f, bottom - contentTop - 8f * z);
        bool compact = contentHeight < 350f;

        NexusVisualTheme.DrawAngularPanel(
            new Rect(x, contentTop, contentW, contentHeight),
            new Color(0.016f, 0.045f, 0.062f, 0.97f),
            new Color(0.16f, 0.42f, 0.50f, 0.80f), 12f);

        if (!editingHud)
        {
            DrawSettingsContent(x, contentTop, contentW, contentHeight, z);
            return;
        }

        float headerY = contentTop + 6f * z;
        GUI.Label(new Rect(x + 14f * z, headerY, contentW - 170f * z, 30f * z),
            "EDITOR DE HUD", cardTitle);
        if (GUI.Button(new Rect(x + contentW - 150f * z, headerY, 136f * z, 38f * z),
                "VOLTAR", nav))
            editingHud = false;

        GUI.Label(new Rect(x + 14f * z, headerY + 32f * z, contentW - 28f * z, 22f * z),
            "TOQUE EM UM ITEM PARA SELECIONAR  /  ARRASTE PARA MOVER  /  USE O CANTO PARA REDIMENSIONAR",
            tiny);

        float actionHeight = compact ? 42f * z : 50f * z;
        float actionY = contentTop + contentHeight - actionHeight - 10f * z;
        float previewY = headerY + (compact ? 58f * z : 64f * z);
        float previewHeight = Mathf.Max(compact ? 70f * z : 92f * z,
            actionY - previewY - 8f * z);
        Rect preview = new Rect(x + 12f * z, previewY, contentW - 24f * z, previewHeight);
        NexusHUDLayout.DrawEditor(preview);

        float gap = 7f * z;
        float actionWidth = (contentW - 28f * z - gap * 2f) / 3f;
        if (GUI.Button(new Rect(x + 14f * z, actionY, actionWidth, actionHeight),
                "PADRAO", nav))
        {
            NexusHUDLayout.Reset();
            notice = "HUD restaurado.";
        }
        if (GUI.Button(new Rect(x + 14f * z + actionWidth + gap, actionY,
                actionWidth, actionHeight), "VOLTAR", nav))
        {
            editingHud = false;
        }
        if (GUI.Button(new Rect(x + 14f * z + (actionWidth + gap) * 2f, actionY,
                actionWidth, actionHeight), "SALVAR", navSelected))
        {
            NexusHUDLayout.Save();
            notice = "HUD salvo neste dispositivo.";
            editingHud = false;
        }
    }

    private void DrawSettingsCard(Rect card, string title, float z)
    {
        NexusVisualTheme.DrawAngularPanel(card,
            new Color(0.022f, 0.058f, 0.078f, 0.98f),
            new Color(0.14f, 0.38f, 0.46f, 0.75f), 10f);
        Color old = GUI.color;
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(new Rect(card.x + 12f * z, card.y + 12f * z, 4f * z, 18f * z),
            Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(card.x + 24f * z, card.y + 6f * z,
                card.width - 36f * z, 30f * z), title,
            FitLabel(title, card.width - 40f * z, Mathf.RoundToInt(14f * z),
                Mathf.RoundToInt(10f * z), NexusVisualTheme.Text, TextAnchor.MiddleLeft));
    }

    // Settings apply immediately on change (no separate save buttons).
    private void DrawSettingsContent(float x, float contentTop, float contentW,
        float contentHeight, float z)
    {
        float unit = Mathf.Clamp(contentHeight / 8.95f, 30f * z, 56f * z);
        bool twoColumns = contentW >= 620f;
        float colW = twoColumns ? (contentW - 42f * z) * 0.5f : contentW - 28f * z;
        float leftX = x + 14f * z;
        float rightX = twoColumns ? leftX + colW + 14f * z : leftX;
        float cardsY = contentTop + 10f * z;
        float cardsH = twoColumns ? unit * 5.55f : unit * 9.6f;

        DrawSettingsCard(new Rect(leftX, cardsY, colW, cardsH),
            "MIRA E CONTROLES", z);
        if (twoColumns)
            DrawSettingsCard(new Rect(rightX, cardsY, colW, cardsH),
                "JOGO E GRAFICOS", z);

        float leftY = cardsY + unit * 0.78f;
        float sensitivity = DrawSettingsSlider(leftX + 14f * z, leftY,
            colW - 28f * z, unit, z,
            "SENSIBILIDADE DA MIRA", NexusMobileControls.LookSensitivity,
            0.03f, 0.30f, "0.00");
        if (Mathf.Abs(sensitivity - NexusMobileControls.LookSensitivity) > 0.0005f)
        {
            NexusMobileControls.SetLookSensitivity(sensitivity);
            PlayerPrefs.SetFloat("NEXUS_TOUCH_SENS", sensitivity);
            PlayerPrefs.Save();
        }
        leftY += unit * 1.15f;

        float ads = DrawSettingsSlider(leftX + 14f * z, leftY, colW - 28f * z,
            unit, z, "SENSIBILIDADE ADS",
            NexusMobileControls.AimLookSensitivity, 0.02f, 0.25f, "0.00");
        if (Mathf.Abs(ads - NexusMobileControls.AimLookSensitivity) > 0.0005f)
        {
            NexusMobileControls.SetAimLookSensitivity(ads);
            PlayerPrefs.SetFloat("NEXUS_TOUCH_ADS_SENS", ads);
            PlayerPrefs.Save();
        }
        leftY += unit * 1.15f;

        float gyroSens = DrawSettingsSlider(leftX + 14f * z, leftY,
            colW - 28f * z, unit, z, "SENSIBILIDADE GIROSCÓPIO",
            NexusMobileControls.GyroSensitivity, 0.2f, 3f, "0.0");
        if (Mathf.Abs(gyroSens - NexusMobileControls.GyroSensitivity) > 0.005f)
            NexusMobileControls.SetGyroSensitivity(gyroSens);
        leftY += unit * 1.15f;

        float volume = DrawSettingsSlider(leftX + 14f * z, leftY,
            colW - 28f * z, unit, z, "VOLUME",
            PlayerPrefs.GetFloat(NexusMobilePerformance.MasterVolumeKey, 1f),
            0f, 1f, "0%");
        if (Mathf.Abs(volume - AudioListener.volume) > 0.005f)
            NexusMobilePerformance.SetMasterVolume(volume);

        float rightY = twoColumns ? cardsY + unit * 0.78f
            : cardsY + unit * 5.55f;
        if (!twoColumns)
            DrawSettingsCard(new Rect(rightX, rightY - unit * 0.55f, colW,
                unit * 5.55f), "JOGO E GRAFICOS", z);

        if (DrawSettingsToggle(rightX + 14f * z, rightY, colW - 28f * z,
                unit, z, "GIROSCÓPIO", NexusMobileControls.GyroEnabled))
            NexusMobileControls.SetGyroEnabled(!NexusMobileControls.GyroEnabled);
        rightY += unit;

        if (DrawSettingsToggle(rightX + 14f * z, rightY, colW - 28f * z,
                unit, z, "AIM ASSIST", NexusMobileControls.AimAssistEnabled))
            NexusMobileControls.SetAimAssistEnabled(
                !NexusMobileControls.AimAssistEnabled);
        rightY += unit;

        int[] fpsOptions = { 30, 60, 90, 120 };
        int targetFps = PlayerPrefs.GetInt(NexusMobilePerformance.TargetFpsKey, 60);
        int fpsIndex = 1;
        for (int i = 0; i < fpsOptions.Length; i++)
            if (fpsOptions[i] == targetFps)
                fpsIndex = i;
        int pickedFps = DrawSettingsSegmented(rightX + 14f * z, rightY,
            colW - 28f * z, unit, z, "FPS ALVO",
            new[] { "30", "60", "90", "120" }, fpsIndex);
        if (pickedFps >= 0 && fpsOptions[pickedFps] != targetFps)
        {
            NexusMobilePerformance.SetTargetFrameRate(fpsOptions[pickedFps]);
            notice = "FPS alvo: " + NexusMobilePerformance.TargetFrameRate +
                " (limitado pela tela).";
        }
        rightY += unit;

        int quality = NexusMobilePerformance.QualityPreset;
        int pickedQuality = DrawSettingsSegmented(rightX + 14f * z, rightY,
            colW - 28f * z, unit, z, "GRÁFICOS",
            new[] { "PERFORMANCE", "EQUILIBRADO", "QUALIDADE" }, quality);
        if (pickedQuality >= 0 && pickedQuality != quality)
            NexusMobilePerformance.SetQualityPreset(pickedQuality);
        rightY += unit;

        bool showFps = PlayerPrefs.GetInt("NEXUS_SHOW_FPS", 0) == 1;
        if (DrawSettingsToggle(rightX + 14f * z, rightY, colW - 28f * z,
                unit, z, "CONTADOR DE FPS", showFps))
        {
            PlayerPrefs.SetInt("NEXUS_SHOW_FPS", showFps ? 0 : 1);
            PlayerPrefs.Save();
        }

        float bottomY = cardsY + cardsH + 8f * z;
        NexusVisualTheme.DrawAngularPanel(
            new Rect(x + 14f * z, bottomY, contentW - 28f * z, unit * 0.92f),
            new Color(0.022f, 0.058f, 0.078f, 0.98f),
            new Color(0.14f, 0.38f, 0.46f, 0.75f), 8f);
        NexusMobileControls.DrawSizeControls(
            new Rect(x + 22f * z, bottomY + 2f * z,
                contentW - 44f * z, unit * 0.92f - 4f * z));
        bottomY += unit + 4f * z;

        float rowH = unit * 0.92f;
        float hudW = (contentW - 28f * z) * 0.27f;
        float signW = (contentW - 28f * z) * 0.22f;
        float updateW = contentW - 28f * z - hudW - signW - 16f * z;
        Rect hudBtn = new Rect(x + 14f * z, bottomY, hudW, rowH);
        NexusVisualTheme.DrawAngularPanel(hudBtn,
            new Color(0.022f, 0.058f, 0.078f, 0.98f), NexusVisualTheme.Cyan, 8f);
        GUI.Label(hudBtn, "PERSONALIZAR HUD  >",
            FitLabel("PERSONALIZAR HUD  >", hudW - 12f * z,
                Mathf.RoundToInt(12f * z), Mathf.RoundToInt(9f * z),
                NexusVisualTheme.Cyan, TextAnchor.MiddleCenter));
        if (GUI.Button(hudBtn, GUIContent.none, GUIStyle.none))
        {
            editingHud = true;
            GUI.FocusControl(null);
        }

        Rect updatePanel = new Rect(hudBtn.xMax + 8f * z, bottomY, updateW, rowH);
        NexusVisualTheme.DrawAngularPanel(updatePanel,
            new Color(0.022f, 0.058f, 0.078f, 0.98f),
            new Color(0.14f, 0.38f, 0.46f, 0.75f), 8f);
        NexusUpdater.DrawSettingsRow(
            new Rect(updatePanel.x + 12f * z, bottomY + 4f * z,
                updateW - 24f * z, rowH - 8f * z), nav);

        Rect signBtn = new Rect(updatePanel.xMax + 8f * z, bottomY, signW, rowH);
        NexusVisualTheme.DrawAngularPanel(signBtn,
            new Color(0.05f, 0.03f, 0.035f, 0.98f),
            new Color(0.55f, 0.25f, 0.25f, 0.80f), 8f);
        GUI.Label(signBtn, "SAIR DA CONTA",
            FitLabel("SAIR DA CONTA", signW - 12f * z,
                Mathf.RoundToInt(12f * z), Mathf.RoundToInt(9f * z),
                new Color(1f, 0.55f, 0.50f, 1f), TextAnchor.MiddleCenter));
        if (GUI.Button(signBtn, GUIContent.none, GUIStyle.none))
            SignOut();

        // 354 creditos dos assets livres usados no jogo.
        string creditsLine =
            "CRÉDITOS: Meshy CC BY 4.0  •  Polyy.AI armas CC0  •  " +
            "Drillimpact mãos CC0  •  vinish.dev soldado CC BY 4.0  •  @junior9yz";
        GUI.Label(new Rect(x + 14f * z, bottomY + rowH + 5f * z,
                contentW - 28f * z, 18f * z), creditsLine,
            FitLabel(creditsLine, contentW - 28f * z,
                Mathf.RoundToInt(10f * z), Mathf.RoundToInt(7f * z),
                new Color(0.62f, 0.72f, 0.76f, 0.95f),
                TextAnchor.MiddleCenter));
    }

    private float DrawSettingsSlider(float x, float y, float w, float unit,
        float z, string label, float value, float min, float max, string format)
    {
        string shown = format == "0%"
            ? Mathf.RoundToInt(value * 100f) + "%"
            : value.ToString(format);
        GUI.Label(new Rect(x, y, w * 0.78f, unit * 0.42f), label,
            FitLabel(label, w * 0.78f, Mathf.RoundToInt(12f * z),
                Mathf.RoundToInt(9f * z), NexusVisualTheme.Text,
                TextAnchor.MiddleLeft));
        GUI.Label(new Rect(x + w * 0.78f, y, w * 0.22f, unit * 0.42f), shown,
            NexusVisualTheme.Label(Mathf.RoundToInt(12f * z),
                NexusVisualTheme.Yellow, TextAnchor.MiddleRight));
        if (sliderTrack == null)
        {
            sliderTrack = new GUIStyle(GUI.skin.horizontalSlider)
            {
                fixedHeight = 14f
            };
            sliderThumb = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                fixedWidth = 30f,
                fixedHeight = 30f
            };
        }
        sliderThumb.fixedWidth = 15f * z;
        sliderThumb.fixedHeight = 15f * z;
        Rect track = new Rect(x, y + unit * 0.50f, w, unit * 0.52f);
        Color oldColor = GUI.color;
        float barH = Mathf.Max(5f, unit * 0.13f);
        GUI.color = new Color(0.10f, 0.20f, 0.24f, 1f);
        GUI.DrawTexture(new Rect(track.x, track.center.y - barH * 0.5f,
            track.width, barH), Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Yellow;
        float frac = max > min ? Mathf.Clamp01((value - min) / (max - min)) : 0f;
        GUI.DrawTexture(new Rect(track.x, track.center.y - barH * 0.5f,
            track.width * frac, barH), Texture2D.whiteTexture);
        GUI.color = oldColor;
        return GUI.HorizontalSlider(track, value, min, max,
            sliderTrack, sliderThumb);
    }

    private bool DrawSettingsToggle(float x, float y, float w, float unit,
        float z, string label, bool on)
    {
        Rect row = new Rect(x, y, w, unit * 0.92f);
        GUI.Label(new Rect(row.x, row.y, row.width * 0.62f, row.height), label,
            FitLabel(label, row.width * 0.62f, Mathf.RoundToInt(12f * z),
                Mathf.RoundToInt(9f * z), NexusVisualTheme.Text,
                TextAnchor.MiddleLeft));
        float pillW = 92f * z;
        float pillH = unit * 0.60f;
        Rect pill = new Rect(row.xMax - pillW, row.center.y - pillH * 0.5f,
            pillW, pillH);
        NexusVisualTheme.DrawAngularPanel(pill,
            on ? new Color(0.05f, 0.35f, 0.38f, 1f)
               : new Color(0.10f, 0.16f, 0.19f, 1f),
            on ? NexusVisualTheme.Cyan
               : new Color(0.30f, 0.42f, 0.46f, 0.80f), 8f);
        GUI.Label(pill, on ? "LIGADO" : "DESLIGADO",
            NexusVisualTheme.Label(Mathf.RoundToInt(10f * z),
                on ? Color.white : NexusVisualTheme.Muted, TextAnchor.MiddleCenter));
        float knob = pillH * 0.72f;
        DrawIconCircle(new Rect(
            on ? pill.xMax - knob - 4f * z : pill.x + 4f * z,
            pill.center.y - knob * 0.5f, knob, knob), Color.white);
        return GUI.Button(row, GUIContent.none, GUIStyle.none);
    }

    private int DrawSettingsSegmented(float x, float y, float w, float unit,
        float z, string label, string[] options, int selected)
    {
        Rect row = new Rect(x, y, w, unit * 0.92f);
        GUI.Label(new Rect(row.x, row.y, row.width * 0.30f, row.height), label,
            FitLabel(label, row.width * 0.30f, Mathf.RoundToInt(12f * z),
                Mathf.RoundToInt(9f * z), NexusVisualTheme.Text,
                TextAnchor.MiddleLeft));
        float segX = row.x + row.width * 0.32f;
        float segW = (row.xMax - segX) / options.Length;
        int picked = -1;
        for (int i = 0; i < options.Length; i++)
        {
            Rect seg = new Rect(segX + i * segW + 2f * z,
                row.center.y - unit * 0.30f, segW - 4f * z, unit * 0.60f);
            bool isSelected = i == selected;
            NexusVisualTheme.DrawAngularPanel(seg,
                isSelected ? new Color(0.85f, 0.42f, 0.06f, 1f)
                           : new Color(0.08f, 0.15f, 0.19f, 1f),
                isSelected ? NexusVisualTheme.Yellow
                           : new Color(0.28f, 0.42f, 0.48f, 0.75f), 7f);
            GUI.Label(seg, options[i],
                FitLabel(options[i], seg.width - 6f * z,
                    Mathf.RoundToInt(11f * z), Mathf.RoundToInt(7f * z),
                    isSelected ? Color.white : NexusVisualTheme.Muted,
                    TextAnchor.MiddleCenter));
            if (GUI.Button(seg, GUIContent.none, GUIStyle.none))
                picked = i;
        }
        return picked;
    }

    private void DrawProfile(float top, float bottom, float w)
    {
        // 307: perfil com stats reais a direita e operador visivel
        // atras; cards opacos ocupando a tela.
        float h = bottom - top;
        float gap = 10f;
        float leftW = Mathf.Min(w * 0.56f, 600f);
        float rightX = 16f + leftW + gap;
        float rightW = Mathf.Max(150f, w - rightX - 16f);
        string id = account != null ? account.ShortPlayerID : "--";
        string status = account != null && account.IsGuest ? "CONVIDADO" : "CONTA VINCULADA";
        DrawBigCard(new Rect(16f, top + 8f, leftW, h * 0.30f), "@",
            "PERFIL DO OPERADOR",
            (account != null ? account.Username : "OPERADOR") +
            "   /   ID " + id + "   /   " + status, "");
        DrawBigCard(new Rect(16f, top + 12f + h * 0.30f, leftW, h * 0.26f),
            "LV", "CARREIRA",
            "NÍVEL " + NexusAccountProgression.Level + "  /  " +
            NexusAccountProgression.RankName + "  /  CLASSE " +
            NexusAccountProgression.OperatorClass, "");
        DrawProgress(new Rect(32f, top + 12f + h * 0.56f - 30f, leftW - 32f, 16f),
            NexusAccountProgression.LevelProgress, NexusVisualTheme.Cyan,
            NexusAccountProgression.XPIntoLevel + " / " +
            NexusAccountProgression.XPForNextLevel + " XP");

        Rect side = new Rect(rightX, top + 8f, rightW, h * 0.56f + 4f);
        NexusVisualTheme.DrawAngularPanel(side,
            new Color(0.014f, 0.050f, 0.066f, 0.96f),
            NexusVisualTheme.Cyan, 12f);
        GUI.Label(new Rect(side.x + 14f, side.y + 8f, side.width - 28f, 30f),
            "ESTATÍSTICAS", FitLabel("ESTATÍSTICAS", side.width - 30f,
                cardTitle.fontSize, 12, NexusVisualTheme.Cyan,
                TextAnchor.MiddleLeft));
        int kills = NexusAccountProgression.TotalKills;
        int hs = NexusAccountProgression.TotalHeadshots;
        float hsPct = kills > 0 ? hs * 100f / kills : 0f;
        string[] labels = { "KILLS", "HEADSHOTS", "HEADSHOT %", "RANK",
            "PONTOS", "CRÉDITOS" };
        string[] values =
        {
            kills + "", hs + "", hsPct.ToString("0") + "%",
            NexusAccountProgression.CompetitiveRank,
            NexusAccountProgression.RankPoints + "",
            NexusAccountProgression.Credits + ""
        };
        float rowH = Mathf.Clamp((side.height - 52f) / 6f - 6f, 26f, 48f);
        for (int i = 0; i < labels.Length; i++)
            DrawStatRow(new Rect(side.x + 12f, side.y + 44f + i * (rowH + 6f),
                    side.width - 24f, rowH), labels[i], values[i],
                i % 2 == 0 ? NexusVisualTheme.Cyan : NexusVisualTheme.Yellow);

        float y = top + 20f + h * 0.58f;
        float cardW = leftW;
        float x = 16f;
        if (account != null && account.IsGuest)
        {
            NexusVisualTheme.DrawAngularPanel(new Rect(x, y, cardW, h * 0.26f),
                new Color(0.016f, 0.055f, 0.070f, 1f), NexusVisualTheme.Yellow, 10f);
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
        NexusVisualTheme.DrawAngularPanel(new Rect(16f, bottom - 60f, w - 32f, 46f),
            new Color(0.016f, 0.055f, 0.070f, 1f), NexusVisualTheme.Yellow, 8f);
        NexusMobileControls.DrawSizeControls(new Rect(26f, bottom - 54f, w - 52f, 34f));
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
        PlayerPrefs.SetString("NEXUS_MODE", ModeKeys[Mathf.Clamp(mode, 0, ModeKeys.Length - 1)]);
        PlayerPrefs.Save();
        if (mode == 1)
        {
            NexusDefuseObjective objective = FindAnyObjectByType<NexusDefuseObjective>();
            if (objective != null)
                objective.ActivateIfSelected();
        }
        if (owner != null)
            // 342: cada modo e um modo (antes Defuse=Squad, Treino=DM).
            owner.LaunchMode(mode);
    }
}
