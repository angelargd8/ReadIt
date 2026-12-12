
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

    #region Data Transfer Objects

    [Serializable]
    private class LoginRequest
    {
        public string email;
        public string password;
    }

    [Serializable]
    private class AuthResponse
    {
        public string access_token;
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
        if (config == null ||
            string.IsNullOrWhiteSpace(config.ProjectUrl) ||
            string.IsNullOrWhiteSpace(config.PublishableKey))
        {
            onError?.Invoke(
                "Supabase no está configurado.");

            yield break;
        }

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrEmpty(password))
        {
            onError?.Invoke(
                "Ingresa tu correo y contraseña.");

            yield break;
        }

        string url = config.ProjectUrl
            + "/auth/v1/token?grant_type=password";

        var credentials = new LoginRequest
        {
            email = email.Trim(),
            password = password
        };

        string json = JsonUtility.ToJson(credentials);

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

                onError?.Invoke(
                    GetAuthenticationError(
                        request.responseCode));

                yield break;
            }

            auth = ReadJson<AuthResponse>(
                request.downloadHandler.text);
        }

        if (auth == null ||
            auth.user == null ||
            string.IsNullOrEmpty(auth.user.id) ||
            string.IsNullOrEmpty(auth.access_token))
        {
            onError?.Invoke(
                "No se pudo recuperar la sesión.");

            yield break;
        }

        Debug.Log(
            "[SupabaseAuth] Authentication successful.");

        yield return LoadProfile(
            auth,
            onSuccess,
            onError);
    }

    public IEnumerator Logout(string accessToken)
    {
        if (config == null || string.IsNullOrEmpty(config.ProjectUrl) ||
            string.IsNullOrEmpty(config.PublishableKey))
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
        Action<string> onError)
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
                    "No se pudo consultar el perfil.");

                yield break;
            }

            string wrappedJson =
                "{\"profiles\":"
                + request.downloadHandler.text
                + "}";

            result = ReadJson<ProfileList>(
                wrappedJson);
        }

        if (result == null ||
            result.profiles == null ||
            result.profiles.Length != 1)
        {
            onError?.Invoke(
                "Tu cuenta no tiene un perfil asignado.");

            yield break;
        }

        ProfileResponse profile = result.profiles[0];

        if (profile == null ||
            profile.id != auth.user.id ||
            string.IsNullOrWhiteSpace(
                profile.display_name))
        {
            onError?.Invoke(
                "El perfil no es válido.");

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
                onError?.Invoke(
                    "El rol del usuario no es válido.");

                yield break;
        }

        var user = new AuthenticatedUser(
            profile.id,
            profile.display_name,
            auth.user.email,
            role,
            auth.access_token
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
                return "Credenciales inválidas o cuenta no habilitada.";

            case 403:
                return "Acceso denegado.";

            case 429:
                return "Demasiados intentos. Intenta más tarde.";

            case 0:
                return "Comprueba tu conexión a internet.";

            default:
                return "No se pudo conectar con el servidor.";
        }
    }

    #endregion
}
