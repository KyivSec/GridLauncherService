namespace GridLauncherService;

public static class ClientAuthorization
{
    public static bool IsAuthorized(string? authorizationHeader, string token)
    {
        return string.Equals(authorizationHeader, $"Bearer {token}", StringComparison.Ordinal);
    }
}
