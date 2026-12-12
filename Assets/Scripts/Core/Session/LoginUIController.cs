
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoginUIController : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private AppEventChannelsSO events;

    [Header("Login Form")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button backButton;

    [Header("Role Icons - Optional")]
    [SerializeField] private Image roleIcon;
    [SerializeField] private Sprite studentIcon;
    [SerializeField] private Sprite teacherIcon;

    private SessionService session;
    private SupabaseAuthService authService;

    private AccessMode selectedMode = AccessMode.None;

    private bool isLoading;

    private void Start()
    {
        session = FindFirstObjectByType<SessionService>();

        ClearForm();

        if (session == null)
        {
            statusText.text =
                "Inicia la aplicación desde Bootstrap.";

            loginButton.interactable = false;
            return;
        }

        authService = session.GetComponent<SupabaseAuthService>();
        selectedMode = session.PendingAccessMode;

        if (selectedMode != AccessMode.Student &&
            selectedMode != AccessMode.Teacher)
        {
            statusText.text =
                "Selecciona un tipo de perfil.";

            loginButton.interactable = false;
            return;
        }

        ConfigureAppearance();
    }

    private void ConfigureAppearance()
    {
        bool isStudent =
            selectedMode == AccessMode.Student;

        titleText.text = isStudent
            ? "Acceso de estudiante"
            : "Acceso de maestro";

        if (roleIcon != null)
        {
            roleIcon.sprite = isStudent
                ? studentIcon
                : teacherIcon;
        }
    }

    public void SubmitLogin()
    {
        if (isLoading ||
            selectedMode == AccessMode.None)
        {
            return;
        }

        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrEmpty(password))
        {
            statusText.text =
                "Ingresa tu correo y contraseña.";

            return;
        }

        if (authService == null || events == null)
        {
            statusText.text =
                "El servicio de autenticación no está configurado.";

            return;
        }

        StartCoroutine(
            Authenticate(email, password)
        );
    }

    private IEnumerator Authenticate(
        string email,
        string password)
    {
        SetLoading(true);

        statusText.text =
            "Verificando credenciales...";

        AuthenticatedUser user = null;
        string errorMessage = null;

        yield return authService.Login(
            email,
            password,
            result => user = result,
            error => errorMessage = error
        );

        passwordInput.text = "";

        if (user == null)
        {
            statusText.text = errorMessage ??
                "No se pudo iniciar sesión.";

            SetLoading(false);
            yield break;
        }

        if (!RolePermissions.CanAccess(
            user.Role, selectedMode))
        {
            statusText.text =
                "Tu cuenta no tiene permiso " +
                "para acceder a este perfil.";

            SetLoading(false);
            yield break;
        }

        statusText.text = "Acceso correcto.";

        SetLoading(false);

        events.RaiseAuthenticationSucceeded(
            user,
            selectedMode
        );
    }

    public void GoBack()
    {
        if (isLoading)
            return;

        ClearForm();

        events.RequestRoleSelection();
    }

    private void ClearForm()
    {
        emailInput.text = "";
        passwordInput.text = "";
        statusText.text = "";
    }

    private void SetLoading(bool loading)
    {
        isLoading = loading;

        loginButton.interactable = !loading;
        backButton.interactable = !loading;

        emailInput.interactable = !loading;
        passwordInput.interactable = !loading;
    }
}
