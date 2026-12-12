
using UnityEngine;

[RequireComponent(typeof(SupabaseAuthService))]
public class SessionService : MonoBehaviour
{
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

        Debug.Log(
            $"[Session] Role: {CurrentRole} | " +
            $"Mode: {CurrentMode}");
    }

    public void EndSession()
    {
        string token = AccessToken;
        CurrentUser = null;
        CurrentMode = AccessMode.None;

        ClearPendingAccessMode();

        if (!string.IsNullOrEmpty(token))
            StartCoroutine(GetComponent<SupabaseAuthService>().Logout(token));

        Debug.Log("[Session] Ended");
    }
}
