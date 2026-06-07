using Microsoft.AspNetCore.Http;

namespace GridLauncherService;

public static class ClientAgent
{
    public static async Task RunAsync(string name, string token, int port)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

        var app = builder.Build();
        MapEndpoints(app, name, token, SteamLaunch.Start);

        Console.WriteLine($"Client '{name}' listening on http://0.0.0.0:{port}");
        Console.WriteLine("Press Ctrl+C to stop.");

        await app.RunAsync();
    }

    public static void MapEndpoints(IEndpointRouteBuilder app, string name, string token, Action<string> launchSteam)
    {
        app.MapGet("/health", (HttpRequest request) =>
        {
            if (!ClientAuthorization.IsAuthorized(request.Headers.Authorization.ToString(), token))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(new HealthResponse(name, Environment.MachineName, Ready: true));
        });

        app.MapPost("/launch", async (HttpRequest request) =>
        {
            if (!ClientAuthorization.IsAuthorized(request.Headers.Authorization.ToString(), token))
            {
                return Results.Unauthorized();
            }

            var launchRequest = await request.ReadFromJsonAsync<LaunchRequest>(JsonOptions.Default);
            if (!SteamLaunch.IsValidSteamId(launchRequest?.SteamId))
            {
                return Results.BadRequest(new ErrorResponse("Steam ID must be a non-empty numeric string."));
            }

            launchSteam(launchRequest!.SteamId);
            return Results.Ok(new LaunchResponse(launchRequest.SteamId, Started: true));
        });
    }

}

public sealed record LaunchRequest(string SteamId);

public sealed record LaunchResponse(string SteamId, bool Started);

public sealed record ErrorResponse(string Error);
