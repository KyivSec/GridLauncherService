namespace GridLauncherService;

public static class Cli
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length == 0 || IsHelp(args[0]))
        {
            PrintHelp();
            return args.Length == 0 ? 1 : 0;
        }

        try
        {
            return args[0].ToLowerInvariant() switch
            {
                "client" => await RunClientAsync(args[1..]),
                "host" => await RunHostAsync(args[1..]),
                _ => Fail($"Unknown mode '{args[0]}'.")
            };
        }
        catch (CommandLineException ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            Console.Error.WriteLine();
            PrintHelp();
            return 1;
        }
    }

    private static async Task<int> RunClientAsync(string[] args)
    {
        var options = ArgumentParser.Parse(args);
        var name = Required(options, "name");
        var token = Required(options, "token");
        var port = ParsePort(options.GetValueOrDefault("port") ?? "5199");

        await ClientAgent.RunAsync(name, token, port);
        return 0;
    }

    private static async Task<int> RunHostAsync(string[] args)
    {
        if (args.Length == 0 || IsHelp(args[0]))
        {
            PrintHelp();
            return args.Length == 0 ? 1 : 0;
        }

        var command = args[0].ToLowerInvariant();
        var options = ArgumentParser.Parse(args[1..]);
        var configPath = options.GetValueOrDefault("config") ?? "gridlauncher.json";
        var config = HostConfig.Load(configPath);
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var host = new HostRunner(config, httpClient);

        return command switch
        {
            "status" => await host.ShowStatusAsync(),
            "launch" => await RunLaunchAsync(host, options),
            _ => Fail($"Unknown host command '{args[0]}'.")
        };
    }

    private static Task<int> RunLaunchAsync(HostRunner host, IReadOnlyDictionary<string, string?> options)
    {
        var steamId = Required(options, "steam-id");
        if (!SteamLaunch.IsValidSteamId(steamId))
        {
            throw new CommandLineException("Steam ID must be a non-empty numeric string.");
        }

        var launchAll = options.ContainsKey("all");
        var target = options.GetValueOrDefault("target");
        if (launchAll == string.IsNullOrWhiteSpace(target))
        {
            throw new CommandLineException("Specify exactly one of --target <name> or --all.");
        }

        return launchAll
            ? host.LaunchAllAsync(steamId)
            : host.LaunchTargetAsync(target!, steamId);
    }

    private static string Required(IReadOnlyDictionary<string, string?> options, string name)
    {
        if (!options.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new CommandLineException($"Missing required option --{name}.");
        }

        return value;
    }

    private static int ParsePort(string value)
    {
        if (!int.TryParse(value, out var port) || port is < 1 or > 65535)
        {
            throw new CommandLineException("--port must be a number from 1 to 65535.");
        }

        return port;
    }

    private static bool IsHelp(string value) => value is "-h" or "--help" or "help";

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"Error: {message}");
        Console.Error.WriteLine();
        PrintHelp();
        return 1;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
        GridLauncherService

        Client:
          GridLauncherService client --name PC01 --port 5199 --token <secret>

        Host:
          GridLauncherService host status [--config gridlauncher.json]
          GridLauncherService host launch --steam-id 730 --target PC01 [--config gridlauncher.json]
          GridLauncherService host launch --steam-id 730 --all [--config gridlauncher.json]
        """);
    }
}
