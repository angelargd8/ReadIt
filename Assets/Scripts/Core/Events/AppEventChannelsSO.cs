using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "AppEventChannels",
    menuName = "ReadIt/Events/App Event Channels")]
public class AppEventChannelsSO : ScriptableObject
{
    // Requests
    public event Action<UserRole> LoginRequested;
    public event Action LogoutRequested;
    public event Action GameplayRequested;
    public event Action TimelineRequested;
    public event Action StudentHubRequested;
    public event Action<AppState> StudentMenuRequested;

    // Notifications
    public event Action<AppState> StateChanged;

    public void RequestLogin(UserRole role)
    {
        LoginRequested?.Invoke(role);
    }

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

    public void RaiseStateChanged(AppState state)
    {
        StateChanged?.Invoke(state);
    }
}
