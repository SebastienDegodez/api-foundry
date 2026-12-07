using System.Globalization;

namespace Foundry.Infrastructure.JsonTrees;

/// <summary>The number text rules of the JSON trees: a double written in its shortest form, a text read as a double or as a long.</summary>
internal static class JsonNumbers
{
    /// <summary>A real as a long: truncated, saturated, NaN being 0.</summary>
    public static long Truncated(double value) =>
        double.IsNaN(value) ? 0 : value >= long.MaxValue ? long.MaxValue : value <= long.MinValue ? long.MinValue : (long)value;

    /// <summary>A text as a long: an integer text, else a real text truncated, else the default.</summary>
    public static long AsLong(string text, long absent)
    {
        var trimmed = text.Trim();
        if (long.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number))
        {
            return number;
        }
        return IsWhole(trimmed) ? absent : TryParse(trimmed, out var real) ? Truncated(real) : absent;
    }

    /// <summary>Whether the text is a sign and digits only (an integer, maybe out of range).</summary>
    public static bool IsWhole(string trimmed)
    {
        var digits = trimmed.Length != 0 && trimmed[0] is '-' or '+' ? trimmed[1..] : trimmed;
        return digits.Length != 0 && digits.All(char.IsAsciiDigit);
    }

    /// <summary>A trimmed text as a double: a decimal number with an optional exponent, <c>NaN</c> or <c>Infinity</c>.</summary>
    public static bool TryParse(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    /// <summary>A double as text, in its shortest round-trip form.</summary>
    public static string ToString(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
