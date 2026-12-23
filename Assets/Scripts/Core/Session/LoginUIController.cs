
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
                GameLanguage.Choose("Inicia la aplicación desde Bootstrap.", "Start the app from the Bootstrap scene.");

            loginButton.interactable = false;
            return;
        }

        authService = session.GetComponent<SupabaseAuthService>();
        selectedMode = session.PendingAccessMode;

        if (selectedMode != AccessMode.Student &&
            selectedMode != AccessMode.Teacher)
        {
            statusText.text =
                GameLanguage.Choose("Selecciona un tipo de perfil.", "Choose a profile type.");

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
            ? GameLanguage.Choose("Acceso de estudiante", "Student sign-in")
            : GameLanguage.Choose("Acceso de maestro", "Teacher sign-in");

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
                GameLanguage.Choose("Ingresa tu correo y contraseña.", "Enter your email and password.");

            return;
        }

        if (authService == null || events == null)
        {
            statusText.text =
                GameLanguage.Choose("El servicio de autenticación no está configurado.", "The authentication service has not been configured.");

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
            GameLanguage.Choose("Verificando credenciales...", "Signing in...");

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
                GameLanguage.Choose("No se pudo iniciar sesión.", "Sign-in failed.");

            SetLoading(false);
            yield break;
        }

        if (!RolePermissions.CanAccess(
            user.Role, selectedMode))
        {
            statusText.text =
                GameLanguage.Choose("Tu cuenta no tiene permiso para acceder a este perfil.", "Your account does not have permission to access this profile.");

            SetLoading(false);
            yield break;
        }

        statusText.text = GameLanguage.Choose("Acceso correcto.", "Signed in successfully.");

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
