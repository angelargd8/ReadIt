
using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SupabaseAuthService))]
public class SessionService : MonoBehaviour
{
    private SupabaseAuthService auth;
    private string refreshToken;
    private Coroutine renewal;
    public event Action SessionInvalidated;

    private void Awake()
    {
        auth = GetComponent<SupabaseAuthService>();
    }

    internal DeviceSessionStore.SavedSession ReadSavedSession()
    {
        return DeviceSessionStore.Read(auth.ProjectUrl);
    }

    internal IEnumerator Restore(DeviceSessionStore.SavedSession saved)
    {
        refreshToken = saved.refreshToken;
        yield return RefreshSession(saved.mode);
        if (IsAuthenticated)
            renewal = StartCoroutine(RenewWhileActive());
        else
            refreshToken = null;
    }

    private IEnumerator RenewWhileActive()
    {
        while (IsAuthenticated)
        {
            int lifetime = CurrentUser.ExpiresIn > 0 ? CurrentUser.ExpiresIn : 3600;
            int delay = Math.Max(1, lifetime - Math.Min(60, lifetime / 2));
            yield return new WaitForSecondsRealtime(delay);

            var previous = CurrentUser;
            while (CurrentUser == previous)
            {
                yield return RefreshSession(CurrentMode);
                if (CurrentUser != previous)
                    break;

                if (refreshToken == null)
                {
                    renewal = null;
                    SessionInvalidated?.Invoke();
                    yield break;
                }

                yield return new WaitForSecondsRealtime(30);
            }
        }
    }

    private IEnumerator RefreshSession(AccessMode mode)
    {
        AuthenticatedUser refreshed = null;
        bool invalid = false;
        yield return auth.Refresh(refreshToken,
            token => SaveToken(token, mode),
            user => refreshed = user,
            () => invalid = true);

        if (invalid || (refreshed != null && !RolePermissions.CanAccess(refreshed.Role, mode)))
        {
            refreshToken = null;
            DeviceSessionStore.Clear();
            yield break;
        }

        if (refreshed != null)
        {
            CurrentUser = refreshed;
            CurrentMode = mode;
        }
    }

    private void SaveToken(string token, AccessMode mode)
    {
        refreshToken = token;
        DeviceSessionStore.Save(auth.ProjectUrl, mode, token);
    }

    public AuthenticatedUser CurrentUser
    {
        get;
        private set;
    }

    public AccessMode PendingAccessMode
    {
        get;
        private set;
    } = AccessMode.None;

    public AccessMode CurrentMode
    {
        get;
        private set;
    } = AccessMode.None;

    public UserRole CurrentRole =>
        CurrentUser?.Role ?? UserRole.None;

    public string UserId =>
        CurrentUser?.Id;

    public string DisplayName =>
        CurrentUser?.DisplayName;

    public string Email =>
        CurrentUser?.Email;

    public string AccessToken =>
        CurrentUser?.AccessToken;

    public bool IsAuthenticated =>
        CurrentUser != null;

    public void SetPendingAccessMode(AccessMode mode)
    {
        PendingAccessMode = mode;
    }

    public void ClearPendingAccessMode()
    {
        PendingAccessMode = AccessMode.None;
    }

    public void StartSession(
        AuthenticatedUser user,
        AccessMode mode)
    {
        if (user == null ||
            !RolePermissions.CanAccess(user.Role, mode))
        {
            return;
        }

        CurrentUser = user;
        CurrentMode = mode;

        ClearPendingAccessMode();
        if (renewal != null)
            StopCoroutine(renewal);
        SaveToken(user.RefreshToken, mode);
        renewal = StartCoroutine(RenewWhileActive());

        Debug.Log(
            $"[Session] Role: {CurrentRole} | " +
            $"Mode: {CurrentMode}");
    }

    public void EndSession()
    {
        if (renewal != null)
            StopCoroutine(renewal);
        renewal = null;
        refreshToken = null;
        DeviceSessionStore.Clear();

        string token = AccessToken;
        CurrentUser = null;
        CurrentMode = AccessMode.None;

        ClearPendingAccessMode();

        if (!string.IsNullOrEmpty(token))
            StartCoroutine(auth.Logout(token));

        Debug.Log("[Session] Ended");
    }
}
