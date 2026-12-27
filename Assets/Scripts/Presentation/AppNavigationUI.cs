using System.Collections;
using UnityEngine;

public class AppNavigationUI : MonoBehaviour
{
    [SerializeField]
    private AppEventChannelsSO events;

    [SerializeField] private AudioClip openBookSound;
    private bool openingBook;

    public void LoginAsStudent()
    {
        events.RequestLogin(AccessMode.Student);
    }

    public void LoginAsTeacher()
    {
        events.RequestLogin(AccessMode.Teacher);
    }

    public void Logout()
    {
        events.RequestLogout();
    }

    public void OpenGameplay()
    {
        OpenBookRoute(null);
    }

    public void OpenBookRoute(BookDefinitionSO book)
    {
        OpenWithBookSound(() => RequestBookRoute(book));
    }

    public void OpenEvaluation()
    {
        if (events == null)
        {
            Debug.LogWarning("[AppNavigationUI] Falta AppEventChannels.", this);
            return;
        }

        OpenWithBookSound(() => events.RequestEvaluation());
    }

    private void OpenWithBookSound(System.Action requestRoute)
    {
        if (openingBook)
            return;

        if (openBookSound != null && AudioManager.Instance != null)
        {
            StartCoroutine(OpenAfterBookSound(requestRoute));
            return;
        }

        requestRoute();
    }

    private IEnumerator OpenAfterBookSound(System.Action requestRoute)
    {
        openingBook = true;
        AudioManager.Instance.PlaySFX(openBookSound);
        yield return new WaitForSecondsRealtime(openBookSound.length);
        openingBook = false;
        requestRoute();
    }

    private void RequestBookRoute(BookDefinitionSO book)
    {
        if (book == null)
        {
            events.RequestGameplay();
            return;
        }

        if (book.introduction != null)
        {
            events.RequestNarrative(
                book.introduction,
                book.destinationScene);
            return;
        }

        if (!string.IsNullOrWhiteSpace(book.destinationScene))
        {
            events.RequestGameplayDestination(book.destinationScene);
            return;
        }

        events.RequestGameplay();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        openingBook = false;
    }

    public void ReturnToStudentHub()
    {
        if (!events.TryRequestStudentHub())
            SceneFlowManager.LoadStandalone("StudentHub");
    }

    // Connect only to EvaluationManager.On Return To Student Hub.
    public void ReturnFromEvaluation(EvaluationManager manager)
    {
        if (manager == null)
        {
            Debug.LogWarning("[AppNavigationUI] Falta EvaluationManager en el evento de regreso.", this);
            return;
        }

        if (manager.gameObject.scene != gameObject.scene ||
            manager.IsOperationInProgress ||
            manager.CurrentState == EvaluationState.Submitting)
        {
            manager.CancelReturn();
            Debug.LogWarning("[AppNavigationUI] Regreso de Evaluation no autorizado.", this);
            return;
        }

        AppStateMachine[] machines = FindObjectsByType<AppStateMachine>(
            FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        if (machines.Length == 1 && machines[0].TryReturnFromEvaluation())
            return;

        manager.CancelReturn();
        Debug.LogWarning("[AppNavigationUI] No se aceptó el regreso a StudentHub.", this);
    }

    public void OpenProfile() => OpenStudentMenu(AppState.Profile);
    public void OpenFontSettings() => OpenStudentMenu(AppState.ConfigTipografias);
    public void OpenLanguageSettings() => OpenStudentMenu(AppState.ConfigIdiomas);

    private void OpenStudentMenu(AppState menu)
    {
        if (!events.TryRequestStudentMenu(menu))
            SceneFlowManager.LoadStandalone(menu.ToString());
    }
}