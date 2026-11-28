using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public static class NexusGoogleOAuth
{
    private const string ClientId = "290674167782-ov57gdpgq7lh54ne870vt72d0og3rflp.apps.googleusercontent.com";
    private const string CallbackScheme = "com.googleusercontent.apps.290674167782-ov57gdpgq7lh54ne870vt72d0og3rflp";
    private const string RedirectUri = CallbackScheme + ":/oauth2redirect";

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void NexusGoogleOAuthStart(string authorizationUrl, string callbackScheme);
    [DllImport("__Internal")] private static extern IntPtr NexusGoogleOAuthGetResult();
    [DllImport("__Internal")] private static extern void NexusGoogleOAuthClearResult();
    [DllImport("__Internal")] private static extern void NexusGoogleOAuthCancel();
#endif

    [Serializable]
    private sealed class GoogleTokenResponse
    {
        public string id_token;
        public string access_token;
        public string error;
        public string error_description;
    }

    public static async Task<string> GetIdToken()
    {
#if UNITY_IOS && !UNITY_EDITOR
        string verifier = Base64Url(RandomBytes(32));
        string challenge;
        using (SHA256 sha = SHA256.Create())
            challenge = Base64Url(sha.ComputeHash(Encoding.UTF8.GetBytes(verifier)));

        string state = Base64Url(RandomBytes(24));
        string authorizationUrl =
            "https://accounts.google.com/o/oauth2/v2/auth" +
            "?client_id=" + Uri.EscapeDataString(ClientId) +
            "&redirect_uri=" + Uri.EscapeDataString(RedirectUri) +
            "&response_type=code" +
            "&scope=" + Uri.EscapeDataString("openid email profile") +
            "&code_challenge=" + Uri.EscapeDataString(challenge) +
            "&code_challenge_method=S256" +
            "&state=" + Uri.EscapeDataString(state) +
            "&prompt=select_account";

        NexusGoogleOAuthStart(authorizationUrl, CallbackScheme);

        string callbackUrl = null;
        float deadline = Time.realtimeSinceStartup + 120f;
        while (Time.realtimeSinceStartup < deadline)
        {
            IntPtr resultPointer = NexusGoogleOAuthGetResult();
            if (resultPointer != IntPtr.Zero)
            {
                string nativeResult = Marshal.PtrToStringAnsi(resultPointer);
                NexusGoogleOAuthClearResult();

                if (!string.IsNullOrEmpty(nativeResult) && nativeResult.StartsWith("ERROR:", StringComparison.Ordinal))
                    return nativeResult.Substring(6);

                if (!string.IsNullOrEmpty(nativeResult) && nativeResult.StartsWith("URL:", StringComparison.Ordinal))
                {
                    callbackUrl = nativeResult.Substring(4);
                    break;
                }
            }

            await Task.Yield();
        }

        if (string.IsNullOrEmpty(callbackUrl))
        {
            NexusGoogleOAuthCancel();
            return "O login Google expirou. Tente novamente.";
        }

        Uri callback;
        if (!Uri.TryCreate(callbackUrl, UriKind.Absolute, out callback))
            return "O retorno do Google não pôde ser validado.";

        Dictionary<string, string> values = ParseQuery(callback.Query);
        string returnedState;
        if (!values.TryGetValue("state", out returnedState) || returnedState != state)
            return "A validação de segurança do Google falhou.";

        string providerError;
        if (values.TryGetValue("error", out providerError))
            return providerError == "access_denied" ? "Login Google cancelado." : "O Google recusou o acesso: " + providerError;

        string code;
        if (!values.TryGetValue("code", out code) || string.IsNullOrEmpty(code))
            return "O Google não retornou um código de autenticação.";

        var form = new Dictionary<string, string>
        {
            { "client_id", ClientId },
            { "code", code },
            { "code_verifier", verifier },
            { "grant_type", "authorization_code" },
            { "redirect_uri", RedirectUri }
        };

        using (UnityWebRequest request = UnityWebRequest.Post("https://oauth2.googleapis.com/token", form))
        {
            request.timeout = 25;
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.result != UnityWebRequest.Result.Success)
                return "Não foi possível concluir o acesso Google: " + (request.error ?? "falha de rede");

            GoogleTokenResponse token = JsonUtility.FromJson<GoogleTokenResponse>(request.downloadHandler.text);
            if (token == null || string.IsNullOrEmpty(token.id_token))
                return token != null && !string.IsNullOrEmpty(token.error_description)
                    ? token.error_description
                    : "O Google não retornou um token de identidade.";
            return token.id_token;
        }
#else
        await Task.Yield();
        return "O login Google estará disponível na build iOS.";
#endif
    }

    private static byte[] RandomBytes(int count)
    {
        byte[] bytes = new byte[count];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            rng.GetBytes(bytes);
        return bytes;
    }

    private static string Base64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        Dictionary<string, string> values = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(query)) return values;
        if (query.StartsWith("?")) query = query.Substring(1);

        string[] pairs = query.Split('&');
        foreach (string pair in pairs)
        {
            if (string.IsNullOrEmpty(pair)) continue;
            int split = pair.IndexOf('=');
            string key = split >= 0 ? pair.Substring(0, split) : pair;
            string value = split >= 0 ? pair.Substring(split + 1) : "";
            key = Uri.UnescapeDataString(key.Replace("+", " "));
            value = Uri.UnescapeDataString(value.Replace("+", " "));
            values[key] = value;
        }
        return values;
    }
}
