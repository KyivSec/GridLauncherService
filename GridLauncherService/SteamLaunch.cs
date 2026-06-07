using System.Diagnostics;

namespace GridLauncherService;

public static class SteamLaunch
{
    public static bool IsValidSteamId(string? steamId)
    {
        return !string.IsNullOrWhiteSpace(steamId) && steamId.All(char.IsAsciiDigit);
    }

    public static void Start(string steamId)
    {
        if (!IsValidSteamId(steamId))
        {
            throw new ArgumentException("Steam ID must be a non-empty numeric string.", nameof(steamId));
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = $"steam://rungameid/{steamId}",
            UseShellExecute = true
        });
    }
}
