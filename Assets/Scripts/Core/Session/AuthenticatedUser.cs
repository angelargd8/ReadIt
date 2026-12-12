public sealed class AuthenticatedUser
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Email { get; }
    public UserRole Role { get; }
    public string AccessToken { get; }
    internal string RefreshToken { get; }
    internal int ExpiresIn { get; }

    public AuthenticatedUser(
        string id,
        string displayName,
        string email,
        UserRole role,
        string accessToken,
        string refreshToken = null,
        int expiresIn = 3600)
    {
        Id = id;
        DisplayName = displayName;
        Email = email;
        Role = role;
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        ExpiresIn = expiresIn;
    }
}
