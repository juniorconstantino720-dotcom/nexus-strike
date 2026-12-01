using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// C# port of the original Swift AccountService. Firebase Auth + Firestore over REST,
/// refresh token persisted in the iOS Keychain through NexusSecureStore.
/// </summary>
public sealed class NexusAccountService
{
    public static readonly NexusAccountService Instance = new NexusAccountService();

    private const string RefreshTokenKey = "firebase.refreshToken";
    private const string UserIDKey = "firebase.userID";
    private const string GuestFlagKey = "firebase.isGuest";
    private const string ShortIdAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private string apiKey { get { return NexusFirebaseConfig.ApiKey; } }
    private string projectId { get { return NexusFirebaseConfig.ProjectId; } }
    private string DocumentsRoot { get { return "https://firestore.googleapis.com/v1/projects/" + projectId + "/databases/(default)/documents"; } }
    private string DocumentResourceRoot { get { return "projects/" + projectId + "/databases/(default)/documents"; } }

    [Serializable] private class AuthResponse { public string idToken; public string email; public string refreshToken; public string localId; }
    [Serializable] private class RefreshResponse { public string id_token; public string refresh_token; public string user_id; public string user_email; }
    [Serializable] private class StringField { public string stringValue; }
    [Serializable] private class UserFields { public StringField username; public StringField usernameKey; public StringField playerID; public StringField uid; }
    [Serializable] private class FirestoreDoc { public UserFields fields; }
    [Serializable] private class ErrorBody { public ErrorDetail error; }
    [Serializable] private class ErrorDetail { public string message; public string status; }

    private struct WebResponse
    {
        public string body;
        public long status;
        public string error;
    }

    public bool IsAuthenticated { get; private set; }
    public bool IsGuest { get; private set; }
    public bool IsCheckingSession { get; private set; }
    public bool IsCheckingProfile { get; private set; }
    public bool HasUsername { get; private set; }
    public string Email { get; private set; } = "";
    public string UserID { get; private set; } = "";
    public string IdToken { get; private set; } = "";
    public string Username { get; private set; } = "";
    public string ShortPlayerID { get; private set; } = "";
    public string ProfileError { get; private set; } = "";
    public string LastError { get; private set; } = "";

    public event Action StateChanged;

    private NexusAccountService() { }

    private void Notify()
    {
        StateChanged?.Invoke();
    }

    public async Task<string> CreateAccount(string email, string password)
    {
        return await Authenticate("accounts:signUp", email, password);
    }

    public async Task<string> SignIn(string email, string password)
    {
        return await Authenticate("accounts:signInWithPassword", email, password);
    }

    /// <summary>Anonymous Firebase session so guests can play and keep local progress.</summary>
    public async Task<string> SignInAsGuest()
    {
        if (!ValidateAuthConfig())
            return "O modo convidado precisa da configuração do Firebase.";

        string url = "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + apiKey;
        WebResponse response = await SendJson("POST", url, "{\"returnSecureToken\":true}");
        if (!Success(response)) return FriendlyAuthError(ParseFirebaseError(response.body, response.status, response.error));

        AuthResponse auth = JsonUtility.FromJson<AuthResponse>(response.body);
        if (auth == null || string.IsNullOrEmpty(auth.idToken)) return "Não foi possível iniciar o modo convidado.";

        ApplySession(auth.idToken, auth.refreshToken, auth.localId, "", true);
        await LoadPlayerProfile();
        return "";
    }

    /// <summary>Links the current anonymous account to an e-mail/password, keeping its UID.</summary>
    public async Task<string> LinkEmailPassword(string newEmail, string newPassword)
    {
        if (!IsAuthenticated || !IsGuest)
            return "Entre como convidado para vincular uma conta.";
        if (string.IsNullOrWhiteSpace(newEmail) || string.IsNullOrEmpty(newPassword))
            return "Preencha e-mail e senha.";
        if (newPassword.Length < 6)
            return "A senha precisa ter pelo menos 6 caracteres.";
        if (!ValidateAuthConfig())
            return "A autenticação online ainda precisa ser configurada no Firebase.";

        string url = "https://identitytoolkit.googleapis.com/v1/accounts:update?key=" + apiKey;
        string json = "{\"idToken\":" + Quote(IdToken) + ",\"email\":" + Quote(newEmail.Trim()) +
                      ",\"password\":" + Quote(newPassword) + ",\"returnSecureToken\":true}";
        WebResponse response = await SendJson("POST", url, json);
        if (!Success(response)) return FriendlyAuthError(ParseFirebaseError(response.body, response.status, response.error));

        AuthResponse auth = JsonUtility.FromJson<AuthResponse>(response.body);
        if (auth == null || string.IsNullOrEmpty(auth.idToken)) return "O Firebase não retornou a sessão vinculada.";

        // Same anonymous UID is upgraded, so local progress key survives automatically.
        ApplySession(auth.idToken, auth.refreshToken, UserID, auth.email ?? newEmail.Trim(), false, true);
        return "";
    }

    /// <summary>Links the current anonymous account to Google, keeping its UID.</summary>
    public async Task<string> LinkGoogle()
    {
        if (!IsAuthenticated || !IsGuest)
            return "Entre como convidado para vincular o Google.";
        if (!ValidateAuthConfig())
            return "A autenticação online ainda precisa ser configurada no Firebase.";

        string googleIdToken = await NexusGoogleOAuth.GetIdToken();
        if (string.IsNullOrEmpty(googleIdToken) || googleIdToken.IndexOf('.') < 0)
            return string.IsNullOrEmpty(googleIdToken) ? "O Google não retornou um token de identidade." : googleIdToken;

        string requestUri = !string.IsNullOrEmpty(projectId)
            ? "https://" + projectId + ".firebaseapp.com/__/auth/handler"
            : "http://localhost";
        string postBody = "id_token=" + Uri.EscapeDataString(googleIdToken) + "&providerId=google.com";
        string json = "{\"idToken\":" + Quote(IdToken) +
            ",\"requestUri\":" + Quote(requestUri) +
            ",\"postBody\":" + Quote(postBody) +
            ",\"returnIdpCredential\":true,\"returnSecureToken\":true}";
        string url = "https://identitytoolkit.googleapis.com/v1/accounts:linkWithIdp?key=" + apiKey;
        WebResponse response = await SendJson("POST", url, json);
        if (!Success(response))
        {
            string code = ParseFirebaseError(response.body, response.status, response.error);
            if (code.Contains("OPERATION_NOT_ALLOWED"))
                return "Ative o provedor Google em Firebase > Authentication > Sign-in method.";
            return FriendlyAuthError(code);
        }

        AuthResponse auth = JsonUtility.FromJson<AuthResponse>(response.body);
        if (auth == null || string.IsNullOrEmpty(auth.idToken)) return "O Firebase não retornou a sessão vinculada.";

        ApplySession(auth.idToken, auth.refreshToken, UserID, auth.email ?? Email, false, true);
        return "";
    }

    private void ApplySession(string idToken, string refreshToken, string userId, string email, bool guest, bool preserveProfile = false)
    {
        NexusSecureStore.Set(RefreshTokenKey, refreshToken);
        NexusSecureStore.Set(UserIDKey, userId);
        if (guest) PlayerPrefs.SetInt(GuestFlagKey, 1); else PlayerPrefs.DeleteKey(GuestFlagKey);
        PlayerPrefs.Save();
        Email = email ?? "";
        UserID = userId;
        IdToken = idToken;
        IsGuest = guest;
        if (!preserveProfile)
        {
            Username = "";
            ShortPlayerID = "";
            HasUsername = false;
        }
        ProfileError = "";
        LastError = "";
        IsAuthenticated = true;
        Notify();
    }

    public async Task<string> SignInWithGoogle()
    {
        if (!ValidateAuthConfig())
            return "A autenticação online ainda precisa ser configurada no Firebase.";

        string googleIdToken = await NexusGoogleOAuth.GetIdToken();
        if (string.IsNullOrEmpty(googleIdToken) || googleIdToken.IndexOf('.') < 0)
            return string.IsNullOrEmpty(googleIdToken) ? "O Google não retornou um token de identidade." : googleIdToken;

        string postBody = "id_token=" + Uri.EscapeDataString(googleIdToken) + "&providerId=google.com";
        string requestUri = !string.IsNullOrEmpty(projectId)
            ? "https://" + projectId + ".firebaseapp.com/__/auth/handler"
            : "http://localhost";
        string json =
            "{\"requestUri\":" + Quote(requestUri) +
            ",\"postBody\":" + Quote(postBody) +
            ",\"returnIdpCredential\":true,\"returnSecureToken\":true}";

        string url = "https://identitytoolkit.googleapis.com/v1/accounts:signInWithIdp?key=" + apiKey;
        WebResponse response = await SendJson("POST", url, json);
        if (!Success(response))
        {
            string code = ParseFirebaseError(response.body, response.status, response.error);
            if (code.Contains("OPERATION_NOT_ALLOWED"))
                return "Ative o provedor Google em Firebase > Authentication > Sign-in method.";
            if (code.Contains("INVALID_IDP_RESPONSE") || code.Contains("FEDERATED_USER_ID_ALREADY_LINKED"))
                return "O Firebase recusou o token Google. Confira o Client ID e o provedor Google no Firebase.";
            return FriendlyAuthError(code);
        }

        AuthResponse auth = JsonUtility.FromJson<AuthResponse>(response.body);
        if (auth == null || string.IsNullOrEmpty(auth.idToken))
            return "O Firebase não retornou uma sessão válida para o Google.";

        NexusSecureStore.Set(RefreshTokenKey, auth.refreshToken);
        NexusSecureStore.Set(UserIDKey, auth.localId);
        Email = auth.email ?? "";
        UserID = auth.localId;
        IdToken = auth.idToken;
        IsGuest = false;
        Username = "";
        ShortPlayerID = "";
        HasUsername = false;
        ProfileError = "";
        IsAuthenticated = true;
        Notify();

        await LoadPlayerProfile();
        return "";
    }

    public void SignOut()
    {
        NexusGoogleOAuth.SignOut();
        NexusSecureStore.Delete(RefreshTokenKey);
        NexusSecureStore.Delete(UserIDKey);
        PlayerPrefs.DeleteKey(GuestFlagKey);
        PlayerPrefs.Save();
        IsAuthenticated = false;
        IsGuest = false;
        Email = "";
        UserID = "";
        IdToken = "";
        Username = "";
        ShortPlayerID = "";
        HasUsername = false;
        ProfileError = "";
        LastError = "";
        Notify();
    }

    private async Task<string> Authenticate(string endpoint, string email, string password)
    {
        if (!ValidateAuthConfig()) return "A autenticação online ainda precisa ser configurada no Firebase.";

        string url = "https://identitytoolkit.googleapis.com/v1/" + endpoint + "?key=" + apiKey;
        string json = "{\"email\":" + Quote(email) + ",\"password\":" + Quote(password) + ",\"returnSecureToken\":true}";
        WebResponse response = await SendJson("POST", url, json);
        if (!Success(response)) return FriendlyAuthError(ParseFirebaseError(response.body, response.status, response.error));

        AuthResponse auth = JsonUtility.FromJson<AuthResponse>(response.body);
        if (auth == null || string.IsNullOrEmpty(auth.idToken)) return "Resposta de autenticação inválida.";

        NexusSecureStore.Set(RefreshTokenKey, auth.refreshToken);
        NexusSecureStore.Set(UserIDKey, auth.localId);
        Email = auth.email;
        UserID = auth.localId;
        IdToken = auth.idToken;
        IsGuest = false;
        Username = "";
        ShortPlayerID = "";
        HasUsername = false;
        ProfileError = "";
        IsAuthenticated = true;
        Notify();

        await LoadPlayerProfile();
        return "";
    }

    public async Task RestoreSession()
    {
        IsCheckingSession = true;
        Notify();
        try
        {
            string refreshToken = NexusSecureStore.Get(RefreshTokenKey);
            if (string.IsNullOrEmpty(refreshToken)) return;
            if (!ValidateAuthConfig()) return;

            var form = new Dictionary<string, string>
            {
                { "grant_type", "refresh_token" },
                { "refresh_token", refreshToken }
            };
            WebResponse response = await SendForm("https://securetoken.googleapis.com/v1/token?key=" + apiKey, form);
            if (!Success(response)) return;

            RefreshResponse refresh = JsonUtility.FromJson<RefreshResponse>(response.body);
            if (refresh == null || string.IsNullOrEmpty(refresh.id_token)) return;

            NexusSecureStore.Set(RefreshTokenKey, refresh.refresh_token);
            NexusSecureStore.Set(UserIDKey, refresh.user_id);
            Email = refresh.user_email ?? "";
            UserID = refresh.user_id;
            IdToken = refresh.id_token;
            IsGuest = PlayerPrefs.GetInt(GuestFlagKey, 0) == 1;
            IsAuthenticated = true;
            Notify();
            await LoadPlayerProfile();
        }
        finally
        {
            IsCheckingSession = false;
            Notify();
        }
    }

    public async Task LoadPlayerProfile()
    {
        if (!IsAuthenticated || string.IsNullOrEmpty(IdToken) || string.IsNullOrEmpty(UserID)) return;
        IsCheckingProfile = true;
        ProfileError = "";
        Notify();
        try
        {
            WebResponse response = await SendGet(DocumentsRoot + "/users/" + UserID, IdToken);
            if (response.status == 404)
            {
                Username = "";
                HasUsername = false;
                return;
            }
            if (!Success(response))
            {
                ProfileError = FirestoreMessage(response);
                return;
            }

            FirestoreDoc doc = JsonUtility.FromJson<FirestoreDoc>(response.body);
            string loaded = doc != null && doc.fields != null && doc.fields.username != null ? doc.fields.username.stringValue : "";
            Username = loaded ?? "";
            HasUsername = !string.IsNullOrEmpty(Username);

            string stored = doc != null && doc.fields != null && doc.fields.playerID != null ? doc.fields.playerID.stringValue : "";
            if (HasUsername)
            {
                if (string.IsNullOrEmpty(stored)) await ReserveShortPlayerID();
                else ShortPlayerID = "NS-" + stored;
            }
        }
        catch (Exception e)
        {
            ProfileError = e.Message;
        }
        finally
        {
            IsCheckingProfile = false;
            Notify();
        }
    }

    public async Task<bool> CheckUsernameAvailability(string proposed)
    {
        string unused;
        string key;
        string error = ValidateUsername(proposed, out unused, out key);
        if (!string.IsNullOrEmpty(error)) { LastError = error; return false; }

        WebResponse response = await SendGet(DocumentsRoot + "/usernames/" + key, IdToken);
        if (response.status == 404) return true;
        if (Success(response)) return false;
        LastError = FirestoreMessage(response);
        return false;
    }

    public async Task<string> ClaimUsername(string proposed)
    {
        if (!IsAuthenticated || string.IsNullOrEmpty(IdToken) || string.IsNullOrEmpty(UserID))
            return "Entre na sua conta antes de escolher o nome.";
        if (HasUsername) return "Esta conta já possui um nome de jogador.";
        if (!ValidateFirestoreConfig()) return "O ID do projeto Firestore não foi configurado.";

        string display;
        string key;
        string error = ValidateUsername(proposed, out display, out key);
        if (!string.IsNullOrEmpty(error)) return error;

        string code = GenerateShortPlayerID();

        var writes = new StringBuilder();
        writes.Append("{\"writes\":[");
        writes.Append("{\"update\":{\"name\":").Append(Quote(DocumentResourceRoot + "/usernames/" + key))
            .Append(",\"fields\":{\"uid\":{\"stringValue\":").Append(Quote(UserID))
            .Append("},\"username\":{\"stringValue\":").Append(Quote(display))
            .Append("},\"usernameKey\":{\"stringValue\":").Append(Quote(key))
            .Append("}}},\"currentDocument\":{\"exists\":false}},");
        writes.Append("{\"update\":{\"name\":").Append(Quote(DocumentResourceRoot + "/users/" + UserID))
            .Append(",\"fields\":{\"username\":{\"stringValue\":").Append(Quote(display))
            .Append("},\"usernameKey\":{\"stringValue\":").Append(Quote(key))
            .Append("},\"playerID\":{\"stringValue\":").Append(Quote(code))
            .Append("}}}},");
        writes.Append("{\"update\":{\"name\":").Append(Quote(DocumentResourceRoot + "/playerIDs/" + code))
            .Append(",\"fields\":{\"uid\":{\"stringValue\":").Append(Quote(UserID))
            .Append("}}},\"currentDocument\":{\"exists\":false}}]}");

        WebResponse response = await SendJson("POST", DocumentsRoot + ":commit", writes.ToString(), IdToken);
        if (!Success(response))
        {
            string details = FirestoreDetails(response);
            if (details.Contains("ALREADY_EXISTS") || details.Contains("FAILED_PRECONDITION") ||
                details.IndexOf("already exists", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Usuário existente. Escolha outro nome.";
            return FirestoreMessage(response);
        }

        Username = display;
        ShortPlayerID = "NS-" + code;
        HasUsername = true;
        ProfileError = "";
        Notify();
        return "";
    }

    private async Task ReserveShortPlayerID()
    {
        string code = GenerateShortPlayerID();
        string json = "{\"writes\":[" +
            "{\"update\":{\"name\":" + Quote(DocumentResourceRoot + "/users/" + UserID) +
            ",\"fields\":{\"playerID\":{\"stringValue\":" + Quote(code) + "}}}}," +
            "{\"update\":{\"name\":" + Quote(DocumentResourceRoot + "/playerIDs/" + code) +
            ",\"fields\":{\"uid\":{\"stringValue\":" + Quote(UserID) + "}}},\"currentDocument\":{\"exists\":false}}]}";
        WebResponse response = await SendJson("POST", DocumentsRoot + ":commit", json, IdToken);
        if (Success(response)) ShortPlayerID = "NS-" + code;
    }

    private static string GenerateShortPlayerID()
    {
        byte[] bytes = new byte[8];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            rng.GetBytes(bytes);
        var result = new StringBuilder(8);
        foreach (byte b in bytes) result.Append(ShortIdAlphabet[b % ShortIdAlphabet.Length]);
        return result.ToString();
    }

    private static string ValidateUsername(string proposed, out string display, out string key)
    {
        display = proposed == null ? "" : proposed.Trim();
        key = display.ToLowerInvariant();
        if (display.Length < 3 || display.Length > 16)
            return "Use de 3 a 16 caracteres: letras sem acento, números ou sublinhado (_).";
        foreach (char c in display)
        {
            bool valid = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
            if (!valid) return "Use de 3 a 16 caracteres: letras sem acento, números ou sublinhado (_).";
        }
        return "";
    }

    private static bool ValidateAuthConfig()
    {
        return !string.IsNullOrEmpty(NexusFirebaseConfig.ApiKey) &&
               NexusFirebaseConfig.ApiKey != "CONFIGURE_FIREBASE_API_KEY";
    }

    private static bool ValidateFirestoreConfig()
    {
        return !string.IsNullOrEmpty(NexusFirebaseConfig.ProjectId);
    }

    private static bool Success(WebResponse response)
    {
        return response.status >= 200 && response.status <= 299;
    }

    private static async Task<WebResponse> SendJson(string method, string url, string json, string bearer = null)
    {
        UnityWebRequest request = new UnityWebRequest(url, method);
        byte[] body = Encoding.UTF8.GetBytes(json);
        request.uploadHandler = new UploadHandlerRaw(body);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        if (!string.IsNullOrEmpty(bearer)) request.SetRequestHeader("Authorization", "Bearer " + bearer);
        return await Send(request);
    }

    private static async Task<WebResponse> SendForm(string url, Dictionary<string, string> form)
    {
        UnityWebRequest request = UnityWebRequest.Post(url, form);
        request.downloadHandler = new DownloadHandlerBuffer();
        return await Send(request);
    }

    private static async Task<WebResponse> SendGet(string url, string bearer)
    {
        UnityWebRequest request = UnityWebRequest.Get(url);
        request.SetRequestHeader("Authorization", "Bearer " + bearer);
        return await Send(request);
    }

    private static async Task<WebResponse> Send(UnityWebRequest request)
    {
        request.timeout = 25;
        UnityWebRequestAsyncOperation operation = request.SendWebRequest();
        while (!operation.isDone) await Task.Yield();

        WebResponse response = new WebResponse
        {
            body = request.downloadHandler != null ? request.downloadHandler.text : "",
            status = request.responseCode,
            error = request.error
        };
        request.Dispose();
        return response;
    }

    private static string FirestoreDetails(WebResponse response)
    {
        ErrorBody envelope = JsonUtility.FromJson<ErrorBody>(response.body);
        string message = envelope != null && envelope.error != null ? envelope.error.message : "";
        string status = envelope != null && envelope.error != null ? envelope.error.status : "";
        return (status + " " + message).Trim();
    }

    private static string FirestoreMessage(WebResponse response)
    {
        string details = FirestoreDetails(response);
        if (response.status == 403 || details.Contains("PERMISSION_DENIED"))
            return "O Firestore recusou o acesso. Confira se as regras foram publicadas no projeto " + NexusFirebaseConfig.ProjectId + ".";
        if (response.status == 404)
            return "O banco Firestore não foi encontrado. Confira se o banco (default) existe no projeto " + NexusFirebaseConfig.ProjectId + ".";
        if (details.Contains("UNAUTHENTICATED")) return "Sua sessão expirou. Saia da conta e entre novamente.";
        if (string.IsNullOrEmpty(details)) return "Falha no Firestore (HTTP " + response.status + "): " + (response.error ?? "sem detalhes");
        return "Falha no Firestore (HTTP " + response.status + "): " + Truncate(details, 240);
    }

    private static string ParseFirebaseError(string body, long status, string transportError)
    {
        ErrorBody envelope = JsonUtility.FromJson<ErrorBody>(body);
        string message = envelope != null && envelope.error != null ? envelope.error.message : "";
        if (string.IsNullOrEmpty(message)) message = transportError ?? "";
        if (string.IsNullOrEmpty(message)) message = "HTTP " + status;
        return message;
    }

    private static string FriendlyAuthError(string code)
    {
        if (code.Contains("EMAIL_EXISTS")) return "Este e-mail já possui uma conta. Escolha Entrar.";
        if (code.Contains("EMAIL_NOT_FOUND") || code.Contains("INVALID_LOGIN_CREDENTIALS") || code.Contains("INVALID_PASSWORD")) return "E-mail ou senha incorretos.";
        if (code.Contains("WEAK_PASSWORD")) return "A senha precisa ter pelo menos 6 caracteres.";
        if (code.Contains("USER_DISABLED")) return "Esta conta foi desativada.";
        if (code.Contains("INVALID_EMAIL")) return "Digite um endereço de e-mail válido.";
        if (code.Contains("TOO_MANY_ATTEMPTS_TRY_LATER")) return "Muitas tentativas. Aguarde um pouco e tente novamente.";
        if (code.Contains("OPERATION_NOT_ALLOWED")) return "O login por e-mail e senha ainda não foi ativado no Firebase.";
        return "Não foi possível concluir o acesso. Verifique os dados e tente novamente. (" + code + ")";
    }

    private static string Quote(string value)
    {
        if (value == null) value = "";
        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');
        foreach (char c in value)
        {
            switch (c)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                default:
                    if (c < 0x20) builder.Append("\\u").Append(((int)c).ToString("x4"));
                    else builder.Append(c);
                    break;
            }
        }
        builder.Append('"');
        return builder.ToString();
    }

    private static string Truncate(string text, int max)
    {
        return text.Length <= max ? text : text.Substring(0, max);
    }
}
