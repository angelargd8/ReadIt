using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "AppEventChannels",
    menuName = "ReadIt/Events/App Event Channels")]
public class AppEventChannelsSO : ScriptableObject
{
    
    public event Action<AccessMode> LoginRequested;

    public event Action<AuthenticatedUser, AccessMode>
        AuthenticationSucceeded;

    public event Action RoleSelectionRequested;

    
    public event Action LogoutRequested;
    public event Action GameplayRequested;
    public event Action<DialogueSO, string> NarrativeRequested;
    public event Action<string> NarrativeCompleted;
    public event Action<string> GameplayDestinationRequested;
    public event Action EvaluationRequested;

    public void RequestNarrative(DialogueSO dialogue, string destination)
    {
        if (dialogue == null || !dialogue.HasPages || string.IsNullOrWhiteSpace(destination) ||
            !Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogError("Invalid narrative dialogue or destination.");
            return;
        }
        if (NarrativeRequested != null)
            NarrativeRequested(dialogue, destination);
        else if (SceneFlowManager.CanStartStandalone(NarrativeSceneController.SceneName))
        {
            NarrativeSceneController.Prepare(dialogue, destination);
            SceneFlowManager.LoadStandalone(NarrativeSceneController.SceneName);
        }
    }

    public void CompleteNarrative(string destination)
    {
        if (NarrativeCompleted != null) NarrativeCompleted(destination);
        else SceneFlowManager.LoadStandalone(destination);
    }

    public void RequestGameplayDestination(string destination)
    {
        if (string.IsNullOrWhiteSpace(destination) ||
            !Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogError("Invalid gameplay destination.");
            return;
        }

        if (GameplayDestinationRequested != null)
            GameplayDestinationRequested(destination);
        else
            SceneFlowManager.LoadStandalone(destination);
    }
    public event Action StudentHubRequested;
    public event Action TimelineRequested;
    public event Action<AppState> StudentMenuRequested;

    public event Action<AppState> StateChanged;

    #region Authentication

    public void RequestLogin(AccessMode mode)
    {
        LoginRequested?.Invoke(mode);
    }

    public void RaiseAuthenticationSucceeded(
        AuthenticatedUser user,
        AccessMode mode)
    {
        AuthenticationSucceeded?.Invoke(user, mode);
    }

    public void RequestRoleSelection()
    {
        RoleSelectionRequested?.Invoke();
    }

    #endregion

    #region Navigation

    public void RequestLogout()
    {
        LogoutRequested?.Invoke();
    }

    public void RequestGameplay()
    {
        GameplayRequested?.Invoke();
    }

    public void RequestStudentHub()
    {
        StudentHubRequested?.Invoke();
    }

    public bool TryRequestStudentHub()
    {
        if (StudentHubRequested == null)
            return false;
        RequestStudentHub();
        return true;
    }

    public bool TryRequestTimeline()
    {
        if (TimelineRequested == null)
            return false;
        TimelineRequested.Invoke();
        return true;
    }

    public bool TryRequestStudentMenu(AppState menu)
    {
        if (StudentMenuRequested == null)
            return false;
        StudentMenuRequested.Invoke(menu);
        return true;
    }
    public void RequestEvaluation()
    {
        EvaluationRequested?.Invoke();
    }

    #endregion

    #region State

    public void RaiseStateChanged(AppState state)
    {
        StateChanged?.Invoke(state);
    }

    #endregion
}
 