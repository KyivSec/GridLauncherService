using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace GridLauncherService;

public sealed class HostRunner(HostConfig config, HttpClient httpClient)
{
    public async Task<int> ShowStatusAsync()
    {
        var failures = 0;

        foreach (var client in config.Clients)
        {
            var result = await GetHealthAsync(client);
            if (result.Success)
            {
                Console.WriteLine($"{client.Name}: online ({result.Message})");
            }
            else
            {
                failures++;
                Console.WriteLine($"{client.Name}: offline - {result.Message}");
            }
        }

        return failures == 0 ? 0 : 2;
    }

    public Task<int> LaunchTargetAsync(string target, string steamId)
    {
        var client = config.Clients.FirstOrDefault(
            c => string.Equals(c.Name, target, StringComparison.OrdinalIgnoreCase));

        if (client is null)
        {
            Console.Error.WriteLine($"Client '{target}' was not found in config.");
            return Task.FromResult(1);
        }

        return LaunchClientsAsync([client], steamId);
    }

    public Task<int> LaunchAllAsync(string steamId) => LaunchClientsAsync(config.Clients, steamId);

    private async Task<int> LaunchClientsAsync(IEnumerable<ClientConfig> clients, string steamId)
    {
        var failures = 0;

        foreach (var client in clients)
        {
            var result = await LaunchAsync(client, steamId);
            if (result.Success)
            {
                Console.WriteLine($"{client.Name}: launched Steam app {steamId}");
            }
            else
            {
                failures++;
                Console.WriteLine($"{client.Name}: failed - {result.Message}");
            }
        }

        return failures == 0 ? 0 : 2;
    }

    private async Task<ClientCallResult> GetHealthAsync(ClientConfig client)
    {
        try
        {
            using var request = CreateRequest(HttpMethod.Get, client, "/health");
            using var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                return ClientCallResult.Fail($"{client.Url}/health returned {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            var health = await response.Content.ReadFromJsonAsync<HealthResponse>(JsonOptions.Default);
            return ClientCallResult.Ok($"{health?.Name ?? client.Name} on {health?.MachineName ?? "unknown machine"}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            return ClientCallResult.Fail($"{client.Url}/health unreachable: {ex.Message}");
        }
    }

    private async Task<ClientCallResult> LaunchAsync(ClientConfig client, string steamId)
    {
        try
        {
            using var request = CreateRequest(HttpMethod.Post, client, "/launch");
            request.Content = JsonContent.Create(new LaunchRequest(steamId), options: JsonOptions.Default);
            using var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                return ClientCallResult.Fail($"{client.Url}/launch returned {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            return ClientCallResult.Ok();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            return ClientCallResult.Fail($"{client.Url}/launch unreachable: {ex.Message}");
        }
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, ClientConfig client, string path)
    {
        var baseUri = new Uri(client.Url.TrimEnd('/') + "/", UriKind.Absolute);
        var request = new HttpRequestMessage(method, new Uri(baseUri, path.TrimStart('/')));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.Token);
        return request;
    }
}

public sealed record HealthResponse(string Name, string MachineName, bool Ready);

public sealed record ClientCallResult(bool Success, string Message)
{
    public static ClientCallResult Ok(string message = "") => new(true, message);

    public static ClientCallResult Fail(string message) => new(false, message);
}
