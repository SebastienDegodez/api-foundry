using System.Globalization;
using System.Xml;

namespace Foundry.Infrastructure.Settings;

/// <summary>
/// A duration as Quarkus writes it: a plain number is seconds, else a number and <c>ms</c>, <c>s</c>, <c>m</c>, <c>h</c> or
/// <c>d</c> (<c>500ms</c>, <c>5s</c>, <c>10m</c>, <c>1d</c>), or ISO-8601 (<c>PT5S</c>, in either case).
/// </summary>
public static class FoundryDurations
{
    public static TimeSpan Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var value = text.Trim();
        if (value.StartsWith('P') || value.StartsWith('p') || value.StartsWith("-P", StringComparison.OrdinalIgnoreCase))
        {
            return XmlConvert.ToTimeSpan(value.ToUpperInvariant());
        }

        var (number, unit) = Split(value);
        var amount = double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);
        return unit switch
        {
            "ms" => TimeSpan.FromMilliseconds(amount),
            "m" => TimeSpan.FromMinutes(amount),
            "h" => TimeSpan.FromHours(amount),
            "d" => TimeSpan.FromDays(amount),
            _ => TimeSpan.FromSeconds(amount),
        };
    }

    private static (string Number, string Unit) Split(string value)
    {
        if (value.EndsWith("ms", StringComparison.Ordinal))
        {
            return (value[..^2], "ms");
        }

        return value.Length > 0 && value[^1] is 's' or 'm' or 'h' or 'd' ? (value[..^1], value[^1..]) : (value, "s");
    }
}
