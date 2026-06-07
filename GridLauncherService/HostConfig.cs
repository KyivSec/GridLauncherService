using System.Text.Json;

namespace GridLauncherService;

public sealed record HostConfig(string Token, IReadOnlyList<ClientConfig> Clients)
{
    public static HostConfig Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new CommandLineException($"Config file '{path}' was not found.");
        }

        try
        {
            var config = JsonSerializer.Deserialize<HostConfig>(
                File.ReadAllText(path),
                JsonOptions.Default);

            return Validate(config, path);
        }
        catch (JsonException ex)
        {
            throw new CommandLineException($"Config file '{path}' is not valid JSON: {ex.Message}");
        }
    }

    public static HostConfig Validate(HostConfig? config, string sourceName = "config")
    {
        if (config is null)
        {
            throw new CommandLineException($"Config '{sourceName}' is empty.");
        }

        if (string.IsNullOrWhiteSpace(config.Token))
        {
            throw new CommandLineException($"Config '{sourceName}' must include a non-empty token.");
        }

        if (config.Clients.Count == 0)
        {
            throw new CommandLineException($"Config '{sourceName}' must include at least one client.");
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var client in config.Clients)
        {
            if (string.IsNullOrWhiteSpace(client.Name))
            {
                throw new CommandLineException($"Config '{sourceName}' contains a client without a name.");
            }

            if (!names.Add(client.Name))
            {
                throw new CommandLineException($"Config '{sourceName}' contains duplicate client name '{client.Name}'.");
            }

            if (string.IsNullOrWhiteSpace(client.Url) ||
                !Uri.TryCreate(client.Url, UriKind.Absolute, out var uri) ||
                uri.Scheme is not ("http" or "https"))
            {
                throw new CommandLineException($"Client '{client.Name}' must have an absolute http/https URL.");
            }
        }

        return config;
    }
}

public sealed record ClientConfig(string Name, string Url);
