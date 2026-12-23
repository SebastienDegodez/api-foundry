using System.Globalization;
using System.Text.Json.Nodes;

namespace Foundry.Domain.SharedKernel;

/// <summary>The type of the indexer Kiota generates in C# for a parameter of a path, when a call can give it a value.</summary>
public enum KiotaIndexer
{
    Text,
    Uuid,
    Date,
    Time,
    Whole,
    LongWhole,
    DoubleFraction,
    SingleFraction,
    DecimalFraction,
    Boolean,
}

/// <summary>
/// The typed indexers of Kiota, read from the code its pinned version generates: the one every client has, with or without
/// <c>--exclude-backward-compatible</c>, never the indexer of a text Kiota marks obsolete beside it. Shared kernel: the
/// tests of an SDK and the migration guides write the same indexers.
/// </summary>
public static class KiotaIndexers
{
    /// <summary>
    /// The indexer of a parameter whose schema has this type and this format; none when no value is safe: a
    /// <c>date-time</c> or a <c>duration</c>, which the client sends in another text than the example, a byte or bytes, which
    /// it refuses to send, and a type Kiota's indexer is not known for.
    /// </summary>
    public static KiotaIndexer? Of(string? type, string? format) => (type, format?.ToLowerInvariant()) switch
    {
        (_, "byte" or "binary") => null,
        ("string" or null, "uuid") => KiotaIndexer.Uuid,
        ("string" or null, "date") => KiotaIndexer.Date,
        ("string" or null, "time") => KiotaIndexer.Time,
        ("string", "date-time" or "duration" or "base64url") => null,
        ("string", _) or (null, null) => KiotaIndexer.Text,
        ("boolean", _) => KiotaIndexer.Boolean,
        ("integer" or "number", "int8" or "uint8") => null,
        ("integer" or "number", "int64") => KiotaIndexer.LongWhole,
        ("integer", _) or ("number", "int32" or "int16") => KiotaIndexer.Whole,
        ("number", "float") => KiotaIndexer.SingleFraction,
        ("number", "decimal") => KiotaIndexer.DecimalFraction,
        ("number", _) => KiotaIndexer.DoubleFraction,
        _ => null,
    };

    /// <summary>
    /// This example as the C# value the indexer takes; none when it is not one, or when the client would send another text
    /// (<c>7B0A…</c> as <c>7b0a…</c>, <c>12.50</c> as <c>12.5</c>), which the mock does not answer.
    /// </summary>
    public static string? Value(this KiotaIndexer indexer, string example) => indexer switch
    {
        KiotaIndexer.Text => JsonValue.Create(example).ToJsonString(),
        KiotaIndexer.Uuid => Sent<Guid>(example) is null ? null : $"Guid.Parse(\"{example}\")",
        KiotaIndexer.Date => Sent<DateOnly>(example, "yyyy-MM-dd") is { } date
            ? $"new global::Microsoft.Kiota.Abstractions.Date({date.Year}, {date.Month}, {date.Day})" : null,
        KiotaIndexer.Time => Sent<TimeOnly>(example, "HH:mm:ss") is { } time
            ? $"new global::Microsoft.Kiota.Abstractions.Time({time.Hour}, {time.Minute}, {time.Second})" : null,
        KiotaIndexer.Whole => Sent<int>(example) is null ? null : example,
        KiotaIndexer.LongWhole => Sent<long>(example) is null ? null : example,
        KiotaIndexer.SingleFraction => Fraction<float>(example, "F"),
        KiotaIndexer.DecimalFraction => Fraction<double>(example, "M"),
        KiotaIndexer.DoubleFraction => Fraction<double>(example, "D"),
        _ => example is "true" or "false" ? example : null,
    };

    /// <summary>A number that may have a fraction, written in digits: neither an exponent nor <c>NaN</c>.</summary>
    private static string? Fraction<T>(string example, string suffix)
        where T : struct, IParsable<T>, IFormattable =>
        example.Any(char.IsAsciiLetter) || Sent<T>(example) is null ? null : example + suffix;

    /// <summary>The value this text spells, when it is written back as the same text.</summary>
    private static T? Sent<T>(string example, string? format = null)
        where T : struct, IParsable<T>, IFormattable =>
        T.TryParse(example, CultureInfo.InvariantCulture, out var value) && value.ToString(format, CultureInfo.InvariantCulture) == example ? value : null;
}
