using System.Net;
using GridLauncherService;

var tests = new (string Name, Func<Task> Run)[]
{
    ("loads and validates config", TestConfigValidation),
    ("matches client names case-insensitively", TestCaseInsensitiveTargetMatch),
    ("validates Steam IDs", TestSteamIdValidation),
    ("rejects missing or wrong auth tokens", TestAuthRejection)
};

var failures = 0;
foreach (var test in tests)
{
    try
    {
        await test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.WriteLine($"FAIL {test.Name}: {ex.Message}");
    }
}

return failures == 0 ? 0 : 1;

static Task TestConfigValidation()
{
    var config = HostConfig.Validate(new HostConfig(
        "secret",
        [new ClientConfig("PC01", "http://192.168.1.101:5199")]));

    Assert.Equal("secret", config.Token);
    Assert.Equal("PC01", config.Clients[0].Name);
    Assert.Throws<CommandLineException>(() => HostConfig.Validate(new HostConfig("", [])));
    Assert.Throws<CommandLineException>(() => HostConfig.Validate(new HostConfig("secret", [
        new ClientConfig("PC01", "http://192.168.1.101:5199"),
        new ClientConfig("pc01", "http://192.168.1.102:5199")
    ])));

    return Task.CompletedTask;
}

static async Task TestCaseInsensitiveTargetMatch()
{
    var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
    using var httpClient = new HttpClient(handler);
    var host = new HostRunner(
        new HostConfig("secret", [new ClientConfig("PC01", "http://client-one:5199")]),
        httpClient);

    var exitCode = await host.LaunchTargetAsync("pc01", "730");

    Assert.Equal(0, exitCode);
    Assert.Equal(HttpMethod.Post, handler.Requests.Single().Method);
    Assert.Equal("http://client-one:5199/launch", handler.Requests.Single().RequestUri?.ToString());
}

static Task TestSteamIdValidation()
{
    Assert.True(SteamLaunch.IsValidSteamId("730"));
    Assert.True(SteamLaunch.IsValidSteamId("000123"));
    Assert.False(SteamLaunch.IsValidSteamId(""));
    Assert.False(SteamLaunch.IsValidSteamId(" 730 "));
    Assert.False(SteamLaunch.IsValidSteamId("abc"));
    Assert.False(SteamLaunch.IsValidSteamId("730;calc"));
    return Task.CompletedTask;
}

static Task TestAuthRejection()
{
    Assert.True(ClientAuthorization.IsAuthorized("Bearer secret", "secret"));
    Assert.False(ClientAuthorization.IsAuthorized(null, "secret"));
    Assert.False(ClientAuthorization.IsAuthorized("", "secret"));
    Assert.False(ClientAuthorization.IsAuthorized("Bearer wrong", "secret"));
    Assert.False(ClientAuthorization.IsAuthorized("bearer secret", "secret"));
    return Task.CompletedTask;
}

internal sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(responder(request));
    }
}

internal static class Assert
{
    public static void True(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Expected condition to be true.");
        }
    }

    public static void False(bool condition)
    {
        if (condition)
        {
            throw new InvalidOperationException("Expected condition to be false.");
        }
    }

    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected '{expected}', got '{actual}'.");
        }
    }

    public static void Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"Expected exception {typeof(TException).Name}.");
    }
}
