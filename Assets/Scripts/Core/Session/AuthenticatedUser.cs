public sealed class AuthenticatedUser
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Email { get; }
    public UserRole Role { get; }
    public string AccessToken { get; }

    public AuthenticatedUser(
        string id,
        string displayName,
        string email,
        UserRole role,
        string accessToken)
    {
        Id = id;
        DisplayName = displayName;
        Email = email;
        Role = role;
        AccessToken = accessToken;
    }
}