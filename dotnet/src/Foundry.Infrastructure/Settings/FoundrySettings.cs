using System.Globalization;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Settings;

/// <summary>
/// Reads a Java setting (<c>foundry.otlp.http.port</c>) from the configuration: under its own key, its dots read as
/// sections (<c>foundry:otlp:http:port</c>), or from the environment variable MicroProfile Config maps it to
/// (<c>FOUNDRY_OTLP_HTTP_PORT</c>: upper case, every other character than a letter or a digit an underscore), so that the
/// Helm chart sets the same variables for both hosts.
/// </summary>
public static class FoundrySettings
{
    public static string? Text(IConfiguration configuration, string name) =>
        configuration[name.Replace('.', ':')] ?? configuration[EnvironmentName(name)];

    public static int Number(IConfiguration configuration, string name, int standard) =>
        Text(configuration, name) is { } value ? int.Parse(value.Trim(), CultureInfo.InvariantCulture) : standard;

    public static long LargeNumber(IConfiguration configuration, string name, long standard) =>
        Text(configuration, name) is { } value ? long.Parse(value.Trim(), CultureInfo.InvariantCulture) : standard;

    public static string EnvironmentName(string name)
    {
        var environment = new StringBuilder(name.Length);
        foreach (var character in name)
        {
            environment.Append(char.IsAsciiLetterOrDigit(character) ? char.ToUpperInvariant(character) : '_');
        }

        return environment.ToString();
    }

    /// <summary>A duration as Quarkus writes it: <c>500ms</c>, <c>5s</c>, <c>2m</c>, <c>1h</c>, a bare number of seconds, or ISO-8601 (<c>PT5S</c>).</summary>
    public static TimeSpan Duration(IConfiguration configuration, string name, string standard)
    {
        var text = (Text(configuration, name) is { Length: > 0 } value ? value : standard).Trim();
        if (text.StartsWith("PT", StringComparison.OrdinalIgnoreCase))
        {
            return System.Xml.XmlConvert.ToTimeSpan(text.ToUpperInvariant());
        }

        var (number, unit) = text.EndsWith("ms", StringComparison.Ordinal)
            ? (text[..^2], "ms")
            : char.IsAsciiLetter(text[^1]) ? (text[..^1], text[^1..]) : (text, "s");
        var amount = double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);
        return unit switch
        {
            "ms" => TimeSpan.FromMilliseconds(amount),
            "s" => TimeSpan.FromSeconds(amount),
            "m" => TimeSpan.FromMinutes(amount),
            "h" => TimeSpan.FromHours(amount),
            _ => throw new ArgumentException($"{name}: {text} is no duration", nameof(name)),
        };
    }
}
