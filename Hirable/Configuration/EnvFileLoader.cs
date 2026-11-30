namespace Hirable.Configuration;

/// <summary>
/// Loads key=value pairs from a local .env file into process environment variables
/// before WebApplication.CreateBuilder reads configuration.
/// Does not overwrite variables already set in the host environment.
/// </summary>
public static class EnvFileLoader
{
    public static void Load(string fileName = ".env")
    {
        var path = FindEnvFile(Directory.GetCurrentDirectory(), fileName);
        if (path is null)
            return;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
                continue;

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim().Trim('"');

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    private static string? FindEnvFile(string startDirectory, string fileName)
    {
        var current = new DirectoryInfo(startDirectory);
        for (var i = 0; i < 4 && current is not null; i++)
        {
            var candidate = Path.Combine(current.FullName, fileName);
            if (File.Exists(candidate))
                return candidate;

            current = current.Parent;
        }

        return null;
    }
}
