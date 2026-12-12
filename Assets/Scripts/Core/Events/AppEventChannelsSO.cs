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

    #endregion

    #region State

    public void RaiseStateChanged(AppState state)
    {
        StateChanged?.Invoke(state);
    }

    #endregion
}
