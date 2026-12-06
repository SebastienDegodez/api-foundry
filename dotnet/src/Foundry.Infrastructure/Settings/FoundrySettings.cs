using System.Globalization;
using System.Text;

namespace Foundry.Api.Traffic;

/// <summary>
/// Reads a Java setting (<c>foundry.otlp.http.port</c>) from the configuration: under its own key, its dots read as
/// sections (<c>foundry:otlp:http:port</c>), or from the environment variable MicroProfile Config maps it to
/// (<c>FOUNDRY_OTLP_HTTP_PORT</c>: upper case, every other character than a letter or a digit an underscore), so that the
/// Helm chart sets the same variables for both hosts.
/// </summary>
internal static class FoundrySettings
{
    public static string? Text(IConfiguration configuration, string name) =>
        configuration[name.Replace('.', ':')] ?? configuration[EnvironmentName(name)];

    public static int Int(IConfiguration configuration, string name, int standard) =>
        Text(configuration, name) is { } value ? int.Parse(value.Trim(), CultureInfo.InvariantCulture) : standard;

    public static long Long(IConfiguration configuration, string name, long standard) =>
        Text(configuration, name) is { } value ? long.Parse(value.Trim(), CultureInfo.InvariantCulture) : standard;

    internal static string EnvironmentName(string name)
    {
        var environment = new StringBuilder(name.Length);
        foreach (var character in name)
        {
            environment.Append(char.IsAsciiLetterOrDigit(character) ? char.ToUpperInvariant(character) : '_');
        }

        return environment.ToString();
    }
}
