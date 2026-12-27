using System;
using System.Collections;
using UnityEngine;

public class AppStateMachine : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private SessionService session;
    [SerializeField] private SceneFlowManager sceneFlow;
    [SerializeField] private AppEventChannelsSO events;

    [Header("Scenes")]
    [SerializeField]
    private string authenticationScene
        = "Authentication";

    [SerializeField] private string loginScene = "Login";

    [SerializeField]
    private string studentHubScene
        = "StudentHub";

    [SerializeField]
    private string teachersHubScene
        = "TeachersHub";

    [SerializeField]
    private string gameplayScene
        = "Cap3";

    [SerializeField] private string timelineScene = "Timeline";

    [SerializeField] private string evaluationScene = "Evaluation";

    [Header("Runtime State")]
    [SerializeField]
    private AppState currentState
        = AppState.Bootstrap;

    public AppState CurrentState => currentState;

    public bool IsTransitioning { get; private set; }

    private void Awake()
    {
        if (session == null ||
            sceneFlow == null ||
            events == null)
        {
            Debug.LogError(
                "[AppState] Missing dependencies.");

            enabled = false;
            return;
        }

        currentState = AppState.Bootstrap;
    }

    private void OnEnable()
    {
        events.LoginRequested += HandleLogin;
        events.AuthenticationSucceeded += HandleAuthenticationSucceeded;
        events.RoleSelectionRequested += HandleRoleSelection;
        events.LogoutRequested += HandleLogout;
        session.SessionInvalidated += HandleSessionInvalidated;
        events.GameplayRequested += HandleGameplay;
        events.GameplayDestinationRequested += HandleGameplayDestination;
        events.NarrativeRequested += HandleNarrative;
        events.NarrativeCompleted += HandleNarrativeCompleted;
        events.TimelineRequested += HandleTimeline;
        events.EvaluationRequested += HandleEvaluation;
        events.StudentHubRequested += HandleStudentHub;
        events.StudentMenuRequested += HandleStudentMenu;
    }

    private void OnDisable()
    {
        if (events == null)
            return;

        events.LoginRequested -= HandleLogin;
        events.AuthenticationSucceeded -= HandleAuthenticationSucceeded;
        events.RoleSelectionRequested -= HandleRoleSelection;
        events.LogoutRequested -= HandleLogout;
        if (session != null)
            session.SessionInvalidated -= HandleSessionInvalidated;
        events.GameplayRequested -= HandleGameplay;
        events.GameplayDestinationRequested -= HandleGameplayDestination;
        events.NarrativeRequested -= HandleNarrative;
        events.NarrativeCompleted -= HandleNarrativeCompleted;
        events.TimelineRequested -= HandleTimeline;
        events.EvaluationRequested -= HandleEvaluation;
        events.StudentHubRequested -= HandleStudentHub;
        events.StudentMenuRequested -= HandleStudentMenu;
    }

    private IEnumerator Start()
    {
        var saved = session.ReadSavedSession();
        if (saved != null)
        {
            yield return sceneFlow.ShowLoading();
            yield return session.Restore(saved);
        }

        if (session.IsAuthenticated)
            OpenHub(session.CurrentMode);
        else
            RequestTransition(AppState.Authentication, authenticationScene);
    }

    private void HandleLogin(AccessMode mode)
    {
        if (currentState != AppState.Authentication ||
            (mode != AccessMode.Student && mode != AccessMode.Teacher))
            return;

        RequestTransition(AppState.Login, loginScene, () => session.SetPendingAccessMode(mode));
    }

    private void HandleAuthenticationSucceeded(AuthenticatedUser user, AccessMode mode)
    {
        if (currentState != AppState.Login || mode != session.PendingAccessMode ||
            user == null || !RolePermissions.CanAccess(user.Role, mode))
            return;

        OpenHub(mode, () => session.StartSession(user, mode));
    }

    private void OpenHub(AccessMode mode, Action beforeLoad = null)
    {
        bool isStudent = mode == AccessMode.Student;
        RequestTransition(
            isStudent ? AppState.StudentHub : AppState.TeachersHub,
            isStudent ? studentHubScene : teachersHubScene,
            beforeLoad);
    }

    private void HandleRoleSelection()
    {
        if (currentState == AppState.Login)
            RequestTransition(AppState.Authentication, authenticationScene, session.ClearPendingAccessMode);
    }

    private void HandleLogout()
    {
        if (!session.IsAuthenticated)
            return;

        RequestTransition(
            AppState.Authentication,
            authenticationScene,
            session.EndSession);
    }

    private void HandleSessionInvalidated()
    {
        StartCoroutine(ReturnAfterTransition());
    }

    private IEnumerator ReturnAfterTransition()
    {
        while (IsTransitioning)
            yield return null;
        HandleLogout();
    }

    private void HandleGameplay()
    {
        if (currentState != AppState.StudentHub ||
            session.CurrentMode != AccessMode.Student)
            return;

        RequestTransition(
            AppState.Gameplay,
            gameplayScene);
    }

    private void HandleGameplayDestination(string destination)
    {
        if (session.CurrentMode != AccessMode.Student)
            return;

        if (currentState != AppState.StudentHub && currentState != AppState.Gameplay)
            return;

        RequestTransition(AppState.Gameplay, destination);
    }

    private void HandleNarrative(DialogueSO dialogue, string destination)
    {
        if ((currentState == AppState.StudentHub ||
             currentState == AppState.Gameplay) &&
            session.CurrentMode == AccessMode.Student)
            RequestTransition(AppState.NarrativeDialogue, NarrativeSceneController.SceneName,
                () => NarrativeSceneController.Prepare(dialogue, destination));
    }

    private void HandleNarrativeCompleted(string destination)
    {
        if (currentState == AppState.NarrativeDialogue && session.CurrentMode == AccessMode.Student)
            RequestTransition(AppState.Gameplay, destination);
    }

    private void HandleTimeline()
    {
        if (currentState != AppState.Gameplay ||
            session.CurrentMode != AccessMode.Student)
            return;

        RequestTransition(AppState.Timeline, timelineScene);
    }

    private bool CanAccessEvaluationNavigation()
    {
        return isActiveAndEnabled &&
            session.IsAuthenticated &&
            session.CurrentMode == AccessMode.Student &&
            RolePermissions.CanAccess(session.CurrentRole, AccessMode.Student);
    }

    private void HandleEvaluation()
    {
        if (currentState != AppState.StudentHub ||
            !CanAccessEvaluationNavigation())
            return;

        RequestTransition(AppState.Evaluation, evaluationScene);
    }

    // Returns true only when the transition request is accepted.
    public bool TryReturnFromEvaluation()
    {
        if (currentState != AppState.Evaluation ||
            !CanAccessEvaluationNavigation())
            return false;

        return RequestTransition(AppState.StudentHub, studentHubScene);
    }

    private void HandleStudentHub()
    {
        if (currentState == AppState.Evaluation)
        {
            TryReturnFromEvaluation();
            return;
        }

        if ((currentState != AppState.Gameplay && currentState != AppState.Timeline && currentState != AppState.Profile) ||
            session.CurrentMode != AccessMode.Student)
            return;

        RequestTransition(
            AppState.StudentHub,
            studentHubScene);
    }

    private void HandleStudentMenu(AppState menu)
    {
        if (session.CurrentMode != AccessMode.Student)
            return;

        bool allowed = menu switch
        {
            AppState.Profile => currentState == AppState.StudentHub ||
                                currentState == AppState.ConfigTipografias || currentState == AppState.ConfigIdiomas,
            AppState.ConfigTipografias or AppState.ConfigIdiomas => currentState == AppState.Profile,
            _ => false
        };

        if (allowed)
            RequestTransition(menu, menu.ToString());
    }

    private bool RequestTransition(
        AppState nextState,
        string sceneName,
        Action beforeLoad = null)
    {
        bool changingGameplayScene =
            currentState == AppState.Gameplay &&
            nextState == AppState.Gameplay &&
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != sceneName;

        if (IsTransitioning || (currentState == nextState && !changingGameplayScene))
            return false;

        if (!sceneFlow.CanLoadScene(sceneName))
        {
            Debug.LogError(
                $"[AppState] Invalid scene: {sceneName}");
            return false;
        }

        IsTransitioning = true;

        beforeLoad?.Invoke();

        StartCoroutine(
            TransitionTo(nextState, sceneName));

        return true;
    }

    private IEnumerator TransitionTo(
        AppState nextState,
        string sceneName)
    {
        Debug.Log(
            $"[AppState] {currentState} -> {nextState}");

        currentState = nextState;

        yield return sceneFlow.LoadScene(sceneName);

        IsTransitioning = false;

        events.RaiseStateChanged(currentState);
    }
}