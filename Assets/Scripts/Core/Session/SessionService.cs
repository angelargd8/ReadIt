using UnityEngine;

public class SessionService : MonoBehaviour
{
    public UserRole CurrentRole { get; private set; }
        = UserRole.None;

    public string UserId { get; private set; }

    public bool IsAuthenticated =>
        CurrentRole != UserRole.None;

    public void StartSession(
        string userId,
        UserRole role)
    {
        UserId = userId;
        CurrentRole = role;

        Debug.Log($"[Session] Started: {role}");
    }

    public void EndSession()
    {
        UserId = null;
        CurrentRole = UserRole.None;

        Debug.Log("[Session] Ended");
    }
}
