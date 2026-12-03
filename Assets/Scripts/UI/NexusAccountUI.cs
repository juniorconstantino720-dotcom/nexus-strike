using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Account gate shown before gameplay: sign in / create account, profile errors and
/// first-run player name selection. Matches the original account flow.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusAccountUI : MonoBehaviour
{
    private readonly List<Behaviour> paused = new List<Behaviour>();
    private bool createMode;
    private string email = "";
    private string password = "";
    private string confirmPassword = "";
    private string proposedName = "";
    private string errorMessage = "";
    private bool working;
    private bool entered;
    private NexusAccountService account;
    private Vector2 scrollPosition;

    private GUIStyle brandStyle;
    private GUIStyle taglineStyle;
    private GUIStyle headingStyle;
    private GUIStyle bodyStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;
    private GUIStyle googleButtonStyle;
    private GUIStyle selectedTabStyle;
    private GUIStyle tabStyle;
    private GUIStyle fieldStyle;
    private GUIStyle errorStyle;
    private GUIStyle footerStyle;
    private GUIStyle panelStyle;

    private static Texture2D backgroundTexture;
    private static Texture2D panelTexture;
    private static Texture2D fieldTexture;
    private static Texture2D fieldFocusTexture;
    private static Texture2D buttonTexture;
    private static Texture2D buttonHoverTexture;
    private static Texture2D googleButtonTexture;
    private static Texture2D googleButtonHoverTexture;
    private static Texture2D selectedTexture;
    private static Texture2D accentTexture;
    private static Texture2D errorTexture;

    private void Awake()
    {
        account = NexusAccountService.Instance;
        account.StateChanged += OnStateChanged;

        // Freeze gameplay while the account gate is visible.
        Behaviour[] behaviours = FindObjectsByType<Behaviour>();
        foreach (Behaviour behaviour in behaviours)
        {
            if (behaviour == this) continue;
            if (behaviour is FPSPlayerController || behaviour is FPSWeapon ||
                behaviour is NexusWeaponSystem || behaviour is NexusBotAI ||
                behaviour is NexusBotMatchSpawner || behaviour is NexusSquadMatchController || behaviour is NexusSquadRoundManager ||
                behaviour is NexusDeathmatchManager || behaviour is NexusMatchTestHUD ||
                behaviour is NexusStandoffHUD)
            {
                if (behaviour.enabled)
                {
                    behaviour.enabled = false;
                    paused.Add(behaviour);
                }
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _ = account.RestoreSession();
    }

    private void OnDestroy()
    {
        if (account != null) account.StateChanged -= OnStateChanged;
    }

    private void OnStateChanged()
    {
        if (!entered && account.IsAuthenticated && account.HasUsername && !account.IsCheckingProfile)
            EnterGame();
    }

    private void Update()
    {
        if (!entered && account.IsAuthenticated && account.HasUsername && !account.IsCheckingProfile)
            EnterGame();
    }

    private void EnterGame()
    {
        if (entered) return;
        entered = true;
        GameObject lobbyObject = new GameObject("NEXUS_Lobby");
        NexusLobbyUI lobby = lobbyObject.AddComponent<NexusLobbyUI>();
        lobby.Initialize(paused.ToArray());
        paused.Clear();
        Destroy(gameObject);
    }

    private static Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private void EnsureStyles()
    {
        if (brandStyle != null) return;

        if (backgroundTexture == null) backgroundTexture = MakeTexture(new Color(0.012f, 0.022f, 0.031f, 0.72f));
        if (panelTexture == null) panelTexture = MakeTexture(new Color(0.035f, 0.055f, 0.067f, 0.98f));
        if (fieldTexture == null) fieldTexture = MakeTexture(new Color(0.018f, 0.033f, 0.043f));
        if (fieldFocusTexture == null) fieldFocusTexture = MakeTexture(new Color(0.025f, 0.065f, 0.075f));
        if (buttonTexture == null) buttonTexture = MakeTexture(new Color(0.055f, 0.105f, 0.12f));
        if (buttonHoverTexture == null) buttonHoverTexture = MakeTexture(new Color(0.075f, 0.16f, 0.17f));
        if (googleButtonTexture == null) googleButtonTexture = MakeTexture(NexusVisualTheme.Yellow);
        if (googleButtonHoverTexture == null) googleButtonHoverTexture = MakeTexture(new Color(1f, 0.90f, 0.30f));
        if (selectedTexture == null) selectedTexture = MakeTexture(NexusVisualTheme.DeepYellow);
        if (accentTexture == null) accentTexture = MakeTexture(NexusVisualTheme.Yellow);
        if (errorTexture == null) errorTexture = MakeTexture(new Color(0.22f, 0.055f, 0.055f));

        int h = Screen.height;
        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        int baseFont = mobile ? Mathf.Clamp(h / 22, 18, 24) : Mathf.Clamp(h / 34, 12, 20);
        Color white = new Color(0.92f, 0.97f, 0.98f);
        Color muted = new Color(0.57f, 0.68f, 0.72f);
        Color cyan = NexusVisualTheme.Yellow;

        brandStyle = new GUIStyle(GUI.skin.label);
        brandStyle.fontSize = mobile ? Mathf.Clamp(h / 18, 26, 38) : Mathf.Clamp(h / 22, 22, 34);
        brandStyle.fontStyle = FontStyle.Bold;
        brandStyle.alignment = TextAnchor.MiddleCenter;
        brandStyle.normal.textColor = white;

        taglineStyle = new GUIStyle(GUI.skin.label);
        taglineStyle.fontSize = mobile ? Mathf.Clamp(h / 55, 12, 15) : Mathf.Clamp(h / 68, 10, 13);
        taglineStyle.fontStyle = FontStyle.Bold;
        taglineStyle.alignment = TextAnchor.MiddleCenter;
        taglineStyle.normal.textColor = cyan;

        headingStyle = new GUIStyle(GUI.skin.label);
        headingStyle.fontSize = mobile ? Mathf.Clamp(h / 30, 18, 24) : Mathf.Clamp(h / 42, 15, 21);
        headingStyle.fontStyle = FontStyle.Bold;
        headingStyle.alignment = TextAnchor.MiddleCenter;
        headingStyle.normal.textColor = white;

        bodyStyle = new GUIStyle(GUI.skin.label);
        bodyStyle.fontSize = mobile ? Mathf.Clamp(h / 55, 13, 16) : Mathf.Clamp(h / 70, 10, 13);
        bodyStyle.alignment = TextAnchor.MiddleCenter;
        bodyStyle.wordWrap = true;
        bodyStyle.normal.textColor = muted;

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = mobile ? Mathf.Clamp(h / 30, 14, 17) : Mathf.Clamp(h / 76, 10, 12);
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = new Color(0.55f, 0.82f, 0.83f);

        fieldStyle = new GUIStyle(GUI.skin.textField);
        fieldStyle.fontSize = baseFont;
        fieldStyle.padding = mobile ? new RectOffset(18, 18, 12, 12) : new RectOffset(14, 14, 7, 7);
        fieldStyle.border = new RectOffset(10, 10, 10, 10);
        fieldStyle.normal.background = fieldTexture;
        fieldStyle.focused.background = fieldFocusTexture;
        fieldStyle.normal.textColor = white;
        fieldStyle.focused.textColor = Color.white;
        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = mobile ? Mathf.Clamp(h / 34, 15, 19) : Mathf.Clamp(h / 48, 12, 16);
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.alignment = TextAnchor.MiddleCenter;
        buttonStyle.padding = new RectOffset(12, 12, 8, 8);
        buttonStyle.normal.background = buttonTexture;
        buttonStyle.hover.background = buttonHoverTexture;
        buttonStyle.active.background = selectedTexture;
        buttonStyle.normal.textColor = white;
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.active.textColor = Color.white;

        googleButtonStyle = new GUIStyle(buttonStyle);
        googleButtonStyle.fontSize = mobile ? Mathf.Clamp(h / 36, 15, 19) : Mathf.Clamp(h / 50, 12, 16);
        googleButtonStyle.normal.background = googleButtonTexture;
        googleButtonStyle.hover.background = googleButtonHoverTexture;
        googleButtonStyle.active.background = googleButtonTexture;
        googleButtonStyle.normal.textColor = new Color(0.07f, 0.09f, 0.11f);
        googleButtonStyle.hover.textColor = Color.black;
        googleButtonStyle.active.textColor = Color.black;

        selectedTabStyle = new GUIStyle(buttonStyle);
        selectedTabStyle.normal.background = selectedTexture;
        selectedTabStyle.hover.background = selectedTexture;
        selectedTabStyle.normal.textColor = Color.white;

        tabStyle = new GUIStyle(buttonStyle);
        tabStyle.normal.textColor = muted;

        errorStyle = new GUIStyle(GUI.skin.label);
        errorStyle.fontSize = mobile ? Mathf.Clamp(h / 55, 13, 16) : Mathf.Clamp(h / 70, 10, 13);
        errorStyle.wordWrap = true;
        errorStyle.padding = new RectOffset(10, 10, 7, 7);
        errorStyle.normal.background = errorTexture;
        errorStyle.normal.textColor = new Color(1f, 0.78f, 0.74f);

        footerStyle = new GUIStyle(GUI.skin.label);
        footerStyle.fontSize = mobile ? Mathf.Clamp(h / 65, 11, 13) : Mathf.Clamp(h / 82, 9, 11);
        footerStyle.alignment = TextAnchor.MiddleCenter;
        footerStyle.normal.textColor = new Color(0.38f, 0.52f, 0.56f);

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = panelTexture;
        panelStyle.border = new RectOffset(18, 18, 18, 18);
    }

    private void OnGUI()
    {
        if (entered) return;
        EnsureStyles();

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), NexusVisualTheme.Sunset);
        GUI.color = new Color(0.02f, 0.02f, 0.02f, 0.55f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = NexusVisualTheme.Yellow;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Mathf.Max(4f, Screen.height * 0.012f)), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, Screen.height - Mathf.Max(4f, Screen.height * 0.012f),
            Screen.width, Mathf.Max(4f, Screen.height * 0.012f)), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, 0.07f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width * 0.24f, Screen.height), NexusVisualTheme.Stripe);
        GUI.color = Color.white;

        GUIStyle watermark = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(Screen.height * 0.30f),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight
        };
        watermark.normal.textColor = new Color(0f, 0f, 0f, 0.16f);
        GUI.Label(new Rect(0f, Screen.height * 0.22f, Screen.width * 0.94f, Screen.height * 0.40f),
            "NEXUS", watermark);

        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        float cardW = Mathf.Min(mobile ? Screen.width * 0.86f : Screen.width * 0.48f, 560f);
        float cardH = Mathf.Min(Screen.height * (mobile ? 0.86f : 0.82f), 600f);
        Rect card = new Rect((Screen.width - cardW) * 0.5f, (Screen.height - cardH) * 0.5f, cardW, cardH);
        NexusVisualTheme.DrawAngularPanel(card, NexusVisualTheme.Ink, NexusVisualTheme.Yellow, 18f);

        float inset = mobile ? Mathf.Clamp(card.width * 0.06f, 14f, 30f) : 30f;
        Rect content = new Rect(card.x + inset, card.y + 10f, card.width - inset * 2f, card.height - 24f);
        GUILayout.BeginArea(content);
        GUILayout.BeginVertical();

        GUILayout.Label("NEXUS  STRIKE", brandStyle,
            GUILayout.Height(mobile ? Mathf.Clamp(Screen.height * 0.10f, 34f, 52f) : Mathf.Clamp(Screen.height * 0.08f, 28f, 40f)));
        GUILayout.Label("OPERACOES TATICAS  /  IDENTIFICACAO", taglineStyle, GUILayout.Height(18f));
        GUILayout.Space(4f);
        GUILayout.FlexibleSpace();

        if (account.IsCheckingSession)
        {
            GUILayout.FlexibleSpace();
            GUILayout.Label("VALIDANDO ACESSO", headingStyle, GUILayout.Height(28f));
            DrawLoadingIndicator("Conectando ao sistema de autenticacao...");
        }
        else if (account.IsAuthenticated && account.IsCheckingProfile)
        {
            GUILayout.FlexibleSpace();
            GUILayout.Label("CARREGANDO PERFIL", headingStyle, GUILayout.Height(28f));
            DrawLoadingIndicator("Sincronizando seus dados de jogador...");
        }
        else if (account.IsAuthenticated && !string.IsNullOrEmpty(account.ProfileError))
        {
            GUILayout.FlexibleSpace();
            GUILayout.Label("FALHA AO CARREGAR O PERFIL", headingStyle);
            GUILayout.Label(account.ProfileError, bodyStyle);
            GUILayout.Space(8f);
            if (GUILayout.Button("TENTAR NOVAMENTE", buttonStyle, GUILayout.Height(mobile ? 44f : 40f)))
                RetryProfile();
        }
        else if (account.IsAuthenticated && !account.HasUsername)
        {
            DrawUsernameSetup();
        }
        else if (!account.IsAuthenticated)
        {
            DrawAccountScreen();
        }

        GUILayout.FlexibleSpace();
        GUILayout.Label("ACESSO PROTEGIDO  -  NEXUS ID", footerStyle, GUILayout.Height(15f));
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }

    /// <summary>
    /// Indeterminate loading feedback for network operations that do not expose
    /// a reliable percentage. Never displays a fabricated progress value.
    /// </summary>
    private void DrawLoadingIndicator(string message)
    {
        GUILayout.Space(10f);
        GUILayout.Label(message, bodyStyle, GUILayout.MinHeight(24f));

        Rect track = GUILayoutUtility.GetRect(1f, 7f, GUILayout.ExpandWidth(true));
        if (track.width > 1f)
        {
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(track, Texture2D.whiteTexture);

            float segmentWidth = Mathf.Clamp(track.width * 0.24f, 34f, 92f);
            float travel = Mathf.Max(0f, track.width - segmentWidth);
            float phase = Mathf.PingPong(Time.realtimeSinceStartup * 0.72f, 1f);
            GUI.color = NexusVisualTheme.Yellow;
            GUI.DrawTexture(
                new Rect(track.x + travel * phase, track.y, segmentWidth, track.height),
                Texture2D.whiteTexture);
            GUI.color = previous;
        }

        GUILayout.Space(12f);
    }

    private void DrawAccountScreen()
    {
        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        GUILayout.Label(createMode ? "CRIE SUA CONTA" : "BEM-VINDO DE VOLTA", headingStyle, GUILayout.Height(24f));
        GUILayout.Label(createMode ? "Cadastre-se para entrar na operacao." : "Entre ou jogue como convidado.", bodyStyle, GUILayout.Height(17f));
        GUILayout.Space(6f);

        if (!createMode)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("ENTRAR", createMode ? tabStyle : selectedTabStyle, GUILayout.Height(mobile ? 42f : 32f)))
            {
                createMode = false;
                errorMessage = "";
            }
            GUILayout.Space(6f);
            if (GUILayout.Button("CRIAR CONTA", createMode ? selectedTabStyle : tabStyle, GUILayout.Height(mobile ? 42f : 32f)))
            {
                createMode = true;
                errorMessage = "";
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
        }

        GUI.enabled = !working;
        if (GUILayout.Button("G   CONTINUAR COM GOOGLE", googleButtonStyle, GUILayout.Height(mobile ? 56f : 44f)))
            SubmitGoogle();
        GUI.enabled = true;
        GUILayout.Space(5f);
        GUILayout.Label("OU ENTRE COM E-MAIL E SENHA", bodyStyle, GUILayout.Height(17f));
        GUILayout.Space(2f);

        GUILayout.Label("E-MAIL", labelStyle);
        email = GUILayout.TextField(email, fieldStyle, GUILayout.Height(mobile ? 54f : 40f));
        GUILayout.Space(5f);

        GUILayout.Label("SENHA", labelStyle);
        password = GUILayout.PasswordField(password, '*', fieldStyle, GUILayout.Height(mobile ? 54f : 40f));

        if (createMode)
        {
            GUILayout.Space(6f);
            GUILayout.Label("CONFIRMAR SENHA", labelStyle);
            confirmPassword = GUILayout.PasswordField(confirmPassword, '*', fieldStyle, GUILayout.Height(mobile ? 54f : 40f));
        }

        GUILayout.Space(6f);
        if (!string.IsNullOrEmpty(errorMessage))
        {
            GUILayout.Label(errorMessage, errorStyle, GUILayout.MinHeight(30f));
            GUILayout.Space(6f);
        }

        GUI.enabled = !working;
        if (GUILayout.Button(working ? "AGUARDE..." : (createMode ? "CRIAR MINHA CONTA" : "ENTRAR NA CONTA"), buttonStyle, GUILayout.Height(mobile ? 54f : 42f)))
            SubmitAccount();
        GUI.enabled = true;

        if (!createMode)
        {
            GUILayout.Space(8f);
            if (GUILayout.Button("JOGAR COMO CONVIDADO", tabStyle, GUILayout.Height(mobile ? 48f : 38f)))
                SubmitGuest();
            GUILayout.Label("Convidado pode vincular Google ou e-mail depois, no Perfil.", bodyStyle);
        }
    }

    private async void RetryProfile()
    {
        if (working) return;
        working = true;
        try { await account.LoadPlayerProfile(); }
        finally { working = false; }
    }

    private async void SubmitGuest()
    {
        if (working) return;
        working = true;
        errorMessage = "";
        string error = "";
        try { error = await account.SignInAsGuest(); }
        catch (System.Exception exception) { error = "Falha no modo convidado: " + exception.Message; }
        finally { working = false; }

        errorMessage = error;
        if (string.IsNullOrEmpty(error) && account.IsAuthenticated && account.HasUsername)
            EnterGame();
    }

    private async void SubmitGoogle()
    {
        if (working) return;

        working = true;
        errorMessage = "";
        string error = "";
        try
        {
            error = await account.SignInWithGoogle();
        }
        catch (System.Exception exception)
        {
            error = "Falha no login Google: " + exception.Message;
        }
        finally
        {
            working = false;
        }

        errorMessage = error;
        if (string.IsNullOrEmpty(error) && account.IsAuthenticated && account.HasUsername)
            EnterGame();
    }

    private async void SubmitAccount()
    {
        if (working) return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            errorMessage = "Preencha e-mail e senha.";
            return;
        }
        if (createMode && password != confirmPassword)
        {
            errorMessage = "As senhas nao coincidem.";
            return;
        }

        working = true;
        errorMessage = "";
        string error = "";
        try
        {
            error = createMode
                ? await account.CreateAccount(email.Trim(), password)
                : await account.SignIn(email.Trim(), password);
        }
        catch (System.Exception exception)
        {
            error = "Falha ao autenticar: " + exception.Message;
        }
        finally
        {
            working = false;
        }

        errorMessage = error;
        if (string.IsNullOrEmpty(error) && account.IsAuthenticated && account.HasUsername)
            EnterGame();
    }

    private void DrawUsernameSetup()
    {
        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        GUILayout.Label("IDENTIDADE DE COMBATE", headingStyle, GUILayout.Height(28f));
        GUILayout.Label("Escolha como voce sera identificado nas partidas.", bodyStyle);
        GUILayout.Space(12f);
        GUILayout.Label("NOME DE JOGADOR", labelStyle);
        proposedName = GUILayout.TextField(proposedName, fieldStyle, GUILayout.Height(mobile ? 56f : 36f));
        GUILayout.Space(7f);
        GUILayout.Label("3 a 16 caracteres: letras, numeros ou _", bodyStyle);
        GUILayout.Space(5f);
        GUILayout.Label("ID PUBLICO  -  NS-XXXXXXXX  -  AUTOMATICO", bodyStyle);
        GUILayout.Space(12f);

        if (!string.IsNullOrEmpty(errorMessage))
        {
            GUILayout.Label(errorMessage, errorStyle, GUILayout.MinHeight(30f));
            GUILayout.Space(8f);
        }

        GUI.enabled = !working;
        if (GUILayout.Button(working ? "VERIFICANDO..." : "CONFIRMAR IDENTIDADE", buttonStyle, GUILayout.Height(mobile ? 58f : 44f)))
            SubmitUsername();
        GUI.enabled = true;
    }

    private async void SubmitUsername()
    {
        if (working) return;
        working = true;
        errorMessage = "";
        try
        {
            bool available = await account.CheckUsernameAvailability(proposedName);
            if (!available)
            {
                errorMessage = string.IsNullOrEmpty(account.LastError) ? "Esse nome ja esta em uso." : account.LastError;
                return;
            }

            errorMessage = await account.ClaimUsername(proposedName);
        }
        catch (System.Exception exception)
        {
            errorMessage = "Falha ao salvar o nome: " + exception.Message;
        }
        finally
        {
            working = false;
        }

        if (string.IsNullOrEmpty(errorMessage) && account.HasUsername)
            EnterGame();
    }
}
