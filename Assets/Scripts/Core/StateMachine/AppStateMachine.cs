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
        events.LogoutRequested += HandleLogout;
        events.GameplayRequested += HandleGameplay;
        events.TimelineRequested += HandleTimeline;
        events.StudentHubRequested += HandleStudentHub;
        events.StudentMenuRequested += HandleStudentMenu;
    }

    private void OnDisable()
    {
        if (events == null)
            return;

        events.LoginRequested -= HandleLogin;
        events.LogoutRequested -= HandleLogout;
        events.GameplayRequested -= HandleGameplay;
        events.TimelineRequested -= HandleTimeline;
        events.StudentHubRequested -= HandleStudentHub;
        events.StudentMenuRequested -= HandleStudentMenu;
    }

    private void Start()
    {
        RequestTransition(
            AppState.Authentication,
            authenticationScene);
    }

    private void HandleLogin(UserRole role)
    {
        if (currentState != AppState.Authentication)
            return;

        switch (role)
        {
            case UserRole.Student:
                RequestTransition(
                    AppState.StudentHub,
                    studentHubScene,
                    () => session.StartSession(
                        "student-demo",
                        UserRole.Student));
                break;

            case UserRole.Teacher:
                RequestTransition(
                    AppState.TeachersHub,
                    teachersHubScene,
                    () => session.StartSession(
                        "teacher-demo",
                        UserRole.Teacher));
                break;
        }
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

    private void HandleGameplay()
    {
        if (currentState != AppState.StudentHub ||
            session.CurrentRole != UserRole.Student)
            return;

        RequestTransition(
            AppState.Gameplay,
            gameplayScene);
    }

    private void HandleTimeline()
    {
        if (currentState != AppState.Gameplay ||
            session.CurrentRole != UserRole.Student)
            return;

        RequestTransition(AppState.Timeline, timelineScene);
    }

    private void HandleStudentHub()
    {
        if ((currentState != AppState.Gameplay && currentState != AppState.Timeline && currentState != AppState.Profile) ||
            session.CurrentRole != UserRole.Student)
            return;

        RequestTransition(
            AppState.StudentHub,
            studentHubScene);
    }

    private void HandleStudentMenu(AppState menu)
    {
        if (session.CurrentRole != UserRole.Student)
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

    private void RequestTransition(
        AppState nextState,
        string sceneName,
        Action beforeLoad = null)
    {
        if (IsTransitioning ||
            currentState == nextState)
            return;

        if (!sceneFlow.CanLoadScene(sceneName))
        {
            Debug.LogError(
                $"[AppState] Invalid scene: {sceneName}");
            return;
        }

        IsTransitioning = true;

        beforeLoad?.Invoke();

        StartCoroutine(
            TransitionTo(nextState, sceneName));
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
