
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class SupabaseAuthService : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField]
    private SupabaseConfigSO config;

    internal string ProjectUrl => config != null ? config.ProjectUrl : null;

    private bool IsConfigured => !string.IsNullOrWhiteSpace(ProjectUrl) &&
        !string.IsNullOrWhiteSpace(config.PublishableKey);

    #region Data Transfer Objects

    [Serializable]
    private class LoginRequest
    {
        public string email;
        public string password;
    }

    [Serializable]
    private class RefreshRequest
    {
        public string refresh_token;
    }

    [Serializable]
    private class AuthResponse
    {
        public string access_token;
        public string refresh_token;
        public int expires_in;
        public AuthUser user;
    }

    [Serializable]
    private class AuthUser
    {
        public string id;
        public string email;
    }

    [Serializable]
    private class ProfileResponse
    {
        public string id;
        public string display_name;
        public string role;
    }

    [Serializable]
    private class ProfileList
    {
        public ProfileResponse[] profiles;
    }

    #endregion

    #region Authentication

    public IEnumerator Login(
        string email,
        string password,
        Action<AuthenticatedUser> onSuccess,
        Action<string> onError)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrEmpty(password))
        {
            onError?.Invoke(
                GameLanguage.Choose("Ingresa tu correo y contraseña.", "Enter your email and password."));

            yield break;
        }

        var credentials = new LoginRequest
        {
            email = email.Trim(),
            password = password
        };

        yield return RequestTokens("password", JsonUtility.ToJson(credentials), onSuccess, onError);
    }

    internal IEnumerator Refresh(string refreshToken, Action<string> onRotated,
        Action<AuthenticatedUser> onSuccess, Action onInvalid)
    {
        var body = new RefreshRequest { refresh_token = refreshToken };
        yield return RequestTokens("refresh_token", JsonUtility.ToJson(body),
            onSuccess, null, onRotated, onInvalid);
    }

    private IEnumerator RequestTokens(string grant, string json, Action<AuthenticatedUser> onSuccess,
        Action<string> onError, Action<string> onRotated = null, Action onInvalid = null)
    {
        if (!IsConfigured)
        {
            onError?.Invoke(GameLanguage.Choose("Supabase no está configurado.", "Supabase has not been configured."));
            yield break;
        }

        string url = ProjectUrl + "/auth/v1/token?grant_type=" + grant;
        AuthResponse auth;

        using (var request = new UnityWebRequest(
            url, "POST"))
        {
            request.uploadHandler =
                new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(json));

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type", "application/json");

            request.SetRequestHeader(
                "apikey", config.PublishableKey);

            request.timeout = 20;

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    $"[SupabaseAuth] HTTP {request.responseCode}");

                if (request.responseCode == 400 || request.responseCode == 403)
                    onInvalid?.Invoke();

                onError?.Invoke(GetAuthenticationError(request.responseCode));

                yield break;
            }

            auth = ReadJson<AuthResponse>(
                request.downloadHandler.text);
        }

        if (auth == null ||
            auth.user == null ||
            string.IsNullOrEmpty(auth.user.id) ||
            string.IsNullOrEmpty(auth.access_token) ||
            string.IsNullOrEmpty(auth.refresh_token))
        {
            onError?.Invoke(
                GameLanguage.Choose("No se pudo recuperar la sesión.", "Your session could not be restored."));

            yield break;
        }

        // A profile request can fail after Supabase has already rotated the token.
        onRotated?.Invoke(auth.refresh_token);
        yield return LoadProfile(auth, onSuccess, onError, onInvalid);
    }

    public IEnumerator Logout(string accessToken)
    {
        if (!IsConfigured)
        {
            Debug.LogWarning("[SupabaseAuth] No se pudo notificar el cierre de sesión: falta la configuración.");
            yield break;
        }

        string url = config.ProjectUrl + "/auth/v1/logout?scope=local";
        using (var request = new UnityWebRequest(url, "POST"))
        {
            request.SetRequestHeader("apikey", config.PublishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + accessToken);
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
                Debug.LogWarning($"[SupabaseAuth] Sesión cerrada en el juego. Supabase no confirmó el cierre (HTTP {request.responseCode}).");
        }
    }

    #endregion

    #region Profile

    private IEnumerator LoadProfile(
        AuthResponse auth,
        Action<AuthenticatedUser> onSuccess,
        Action<string> onError,
        Action onInvalid)
    {
        string userId = UnityWebRequest.EscapeURL(
            auth.user.id);

        string url = config.ProjectUrl
            + "/rest/v1/profiles"
            + "?select=id,display_name,role"
            + "&id=eq." + userId;

        ProfileList result;

        using (var request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader(
                "apikey", config.PublishableKey);

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + auth.access_token);

            request.timeout = 20;

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    $"[SupabaseProfile] HTTP {request.responseCode}");

                onError?.Invoke(
                    GameLanguage.Choose("No se pudo consultar el perfil.", "Your profile could not be retrieved."));

                yield break;
            }

            string wrappedJson =
                "{\"profiles\":"
                + request.downloadHandler.text
                + "}";

            result = ReadJson<ProfileList>(
                wrappedJson);
        }

        if (result?.profiles == null)
        {
            onError?.Invoke(GameLanguage.Choose("No se pudo leer el perfil.", "Your profile could not be read."));
            yield break;
        }

        if (result.profiles.Length != 1)
        {
            onInvalid?.Invoke();
            onError?.Invoke(
                GameLanguage.Choose("Tu cuenta no tiene un perfil asignado.", "Your account has no profile assigned."));

            yield break;
        }

        ProfileResponse profile = result.profiles[0];

        if (profile == null ||
            profile.id != auth.user.id ||
            string.IsNullOrWhiteSpace(
                profile.display_name))
        {
            onInvalid?.Invoke();
            onError?.Invoke(
                GameLanguage.Choose("El perfil no es válido.", "The profile is invalid."));

            yield break;
        }

        // Convert the database role into a Unity role.
        UserRole role;

        switch (profile.role)
        {
            case "student":
                role = UserRole.Student;
                break;

            case "teacher":
                role = UserRole.Teacher;
                break;

            case "admin":
                role = UserRole.Admin;
                break;

            default:
                onInvalid?.Invoke();
                onError?.Invoke(
                    GameLanguage.Choose("El rol del usuario no es válido.", "The user role is invalid."));

                yield break;
        }

        var user = new AuthenticatedUser(
            profile.id,
            profile.display_name,
            auth.user.email,
            role,
            auth.access_token,
            auth.refresh_token,
            auth.expires_in
        );

        Debug.Log(
            $"[SupabaseProfile] Profile loaded. Role: {role}");

        onSuccess?.Invoke(user);
    }

    #endregion

    #region Helpers

    private static T ReadJson<T>(string json)
        where T : class
    {
        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string GetAuthenticationError(
        long responseCode)
    {
        switch (responseCode)
        {
            case 400:
            case 401:
                return GameLanguage.Choose("Credenciales inválidas o cuenta no habilitada.", "Incorrect credentials or account disabled.");

            case 403:
                return GameLanguage.Choose("Acceso denegado.", "Access denied.");

            case 429:
                return GameLanguage.Choose("Demasiados intentos. Intenta más tarde.", "Too many attempts. Try again later.");

            case 0:
                return GameLanguage.Choose("Comprueba tu conexión a internet.", "Check your internet connection.");

            default:
                return GameLanguage.Choose("No se pudo conectar con el servidor.", "Could not connect to the server.");
        }
    }

    #endregion
}
