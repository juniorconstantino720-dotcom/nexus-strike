using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Account gate shown before gameplay: sign in / create account, profile errors and
/// first-run player name selection. Matches the original Swift AccountGateView flow.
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

    private GUIStyle title;
    private GUIStyle subtitle;
    private GUIStyle button;
    private GUIStyle field;
    private GUIStyle small;

    private static Texture2D backgroundTexture;

    private void Awake()
    {
        account = NexusAccountService.Instance;
        account.StateChanged += OnStateChanged;

        // Freeze gameplay while the account gate is visible.
        Behaviour[] behaviours = FindObjectsOfType<Behaviour>();
        foreach (Behaviour behaviour in behaviours)
        {
            if (behaviour == this) continue;
            if (behaviour is FPSPlayerController || behaviour is FPSWeapon ||
                behaviour is NexusWeaponSystem || behaviour is NexusBotAI ||
                behaviour is NexusBotMatchSpawner || behaviour is NexusSquadRoundManager ||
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
        foreach (Behaviour behaviour in paused)
            if (behaviour != null) behaviour.enabled = true;
        paused.Clear();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        NexusStandoffHUD.ShowBanner("BEM-VINDO, " + account.Username.ToUpperInvariant(), 2f);
        Destroy(gameObject);
    }

    private void EnsureStyles()
    {
        if (title != null) return;
        int h = Screen.height;
        title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(22, h / 22), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        subtitle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, h / 56), alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 1f, 1f, 0.65f) } };
        small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(11, h / 64), normal = { textColor = new Color(1f, 1f, 1f, 0.8f) } };
        button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Max(13, h / 46), fontStyle = FontStyle.Bold };
        field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.Max(14, h / 42) };
    }

    private void OnGUI()
    {
        if (entered) return;
        EnsureStyles();

        if (backgroundTexture == null) backgroundTexture = MakeTexture(new Color(0.025f, 0.04f, 0.05f));
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), backgroundTexture);

        float width = Mathf.Min(420f, Screen.width * 0.9f);
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height * 0.5f - 230f;
        GUILayout.BeginArea(new Rect(x, y, width, 460f));

        GUILayout.Label("NEXUS  STRIKE", title);
        GUILayout.Label("OPERAÇÕES TÁTICAS", subtitle);
        GUILayout.Space(18f);

        if (account.IsCheckingSession)
        {
            GUILayout.Label("VERIFICANDO CONTA...", title);
        }
        else if (account.IsAuthenticated && account.IsCheckingProfile)
        {
            GUILayout.Label("CARREGANDO PERFIL...", title);
        }
        else if (account.IsAuthenticated && !string.IsNullOrEmpty(account.ProfileError))
        {
            GUILayout.Label("NÃO FOI POSSÍVEL CARREGAR O PERFIL", subtitle);
            GUILayout.Label(account.ProfileError, small);
            GUILayout.Space(10f);
            if (GUILayout.Button("TENTAR NOVAMENTE", button, GUILayout.Height(40f)))
            {
                RetryProfile();
            }
        }
        else if (account.IsAuthenticated && !account.HasUsername)
        {
            DrawUsernameSetup();
        }
        else if (!account.IsAuthenticated)
        {
            DrawAccountScreen();
        }

        GUILayout.EndArea();
    }

    private async void RetryProfile()
    {
        if (working) return;
        working = true;
        try
        {
            await account.LoadPlayerProfile();
        }
        finally
        {
            working = false;
        }
    }

    private void DrawAccountScreen()
    {
        GUILayout.Label(createMode ? "CRIAR CONTA" : "BEM-VINDO DE VOLTA", subtitle);
        GUILayout.Space(6f);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("ENTRAR", button, GUILayout.Height(34f))) { createMode = false; errorMessage = ""; }
        if (GUILayout.Button("CRIAR CONTA", button, GUILayout.Height(34f))) { createMode = true; errorMessage = ""; }
        GUILayout.EndHorizontal();
        GUILayout.Space(8f);

        GUILayout.Label("E-MAIL", small);
        email = GUILayout.TextField(email, field, GUILayout.Height(38f));
        GUILayout.Label("SENHA", small);
        password = GUILayout.PasswordField(password, '*', field, GUILayout.Height(38f));
        if (createMode)
        {
            GUILayout.Label("CONFIRMAR SENHA", small);
            confirmPassword = GUILayout.PasswordField(confirmPassword, '*', field, GUILayout.Height(38f));
        }
        GUILayout.Space(10f);

        if (!string.IsNullOrEmpty(errorMessage))
        {
            GUI.color = new Color(1f, 0.42f, 0.35f);
            GUILayout.Label(errorMessage, small);
            GUI.color = Color.white;
        }

        GUI.enabled = !working;
        if (GUILayout.Button(working ? "AGUARDE..." : (createMode ? "CRIAR" : "ENTRAR"), button, GUILayout.Height(44f)))
            SubmitAccount();
        GUI.enabled = true;
    }

    private async void SubmitAccount()
    {
        if (working) return;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            errorMessage = "Preencha e-mail e senha.";
            return;
        }
        if (createMode && password != confirmPassword)
        {
            errorMessage = "As senhas não coincidem.";
            return;
        }
        working = true;
        errorMessage = "";
        string error = createMode
            ? await account.CreateAccount(email, password)
            : await account.SignIn(email, password);
        working = false;
        errorMessage = error;
        if (string.IsNullOrEmpty(error) && account.IsAuthenticated && account.HasUsername)
            EnterGame();
    }

    private void DrawUsernameSetup()
    {
        GUILayout.Label("ESCOLHA SEU NOME DE JOGADOR", subtitle);
        GUILayout.Label("De 3 a 16 caracteres: letras, números ou _", small);
        GUILayout.Space(8f);
        proposedName = GUILayout.TextField(proposedName, field, GUILayout.Height(38f));
        GUILayout.Space(4f);
        GUILayout.Label("ID público: NS-XXXXXXXX (gerado automaticamente)", small);
        GUILayout.Space(10f);

        if (!string.IsNullOrEmpty(errorMessage))
        {
            GUI.color = new Color(1f, 0.42f, 0.35f);
            GUILayout.Label(errorMessage, small);
            GUI.color = Color.white;
        }

        GUI.enabled = !working;
        if (GUILayout.Button(working ? "AGUARDE..." : "CONFIRMAR", button, GUILayout.Height(44f)))
            SubmitUsername();
        GUI.enabled = true;
    }

    private async void SubmitUsername()
    {
        if (working) return;
        working = true;
        errorMessage = "";
        bool available = await account.CheckUsernameAvailability(proposedName);
        if (!available)
        {
            errorMessage = string.IsNullOrEmpty(account.LastError) ? "Esse nome já está em uso." : account.LastError;
            working = false;
            return;
        }
        errorMessage = await account.ClaimUsername(proposedName);
        working = false;
        if (string.IsNullOrEmpty(errorMessage) && account.HasUsername)
            EnterGame();
    }

    private static Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}
