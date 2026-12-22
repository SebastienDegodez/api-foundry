using System.Globalization;
using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>The type of the indexer Kiota generates in C# for a parameter of a path, when a call can give it a value.</summary>
internal enum KiotaIndexer
{
    Text,
    Guid,
    Date,
    Time,
    Int32,
    Int64,
    Double,
    Single,
    Decimal,
    Boolean,
}

/// <summary>
/// The typed indexers of Kiota, read from the code its pinned version generates: the one every client has, with or without
/// <c>--exclude-backward-compatible</c>, never the indexer of a text Kiota marks obsolete beside it.
/// </summary>
internal static class KiotaIndexers
{
    /// <summary>
    /// The indexer of a parameter whose schema has this type and this format; none when no value is safe: a
    /// <c>date-time</c> or a <c>duration</c>, which the client sends in another text than the example, a byte or bytes, which
    /// it refuses to send, and a type Kiota's indexer is not known for.
    /// </summary>
    public static KiotaIndexer? Of(string? type, string? format) => (type, format?.ToLowerInvariant()) switch
    {
        (_, "byte" or "binary") => null,
        ("string" or null, "uuid") => KiotaIndexer.Guid,
        ("string" or null, "date") => KiotaIndexer.Date,
        ("string" or null, "time") => KiotaIndexer.Time,
        ("string", "date-time" or "duration" or "base64url") => null,
        ("string", _) or (null, null) => KiotaIndexer.Text,
        ("boolean", _) => KiotaIndexer.Boolean,
        ("integer" or "number", "int8" or "uint8") => null,
        ("integer" or "number", "int64") => KiotaIndexer.Int64,
        ("integer", _) or ("number", "int32" or "int16") => KiotaIndexer.Int32,
        ("number", "float") => KiotaIndexer.Single,
        ("number", "decimal") => KiotaIndexer.Decimal,
        ("number", _) => KiotaIndexer.Double,
        _ => null,
    };

    /// <summary>
    /// This example as the C# value the indexer takes; none when it is not one, or when the client would send another text
    /// (<c>7B0A…</c> as <c>7b0a…</c>, <c>12.50</c> as <c>12.5</c>), which the mock does not answer.
    /// </summary>
    public static string? Value(this KiotaIndexer indexer, string example) => indexer switch
    {
        KiotaIndexer.Text => JsonValue.Create(example).ToJsonString(),
        KiotaIndexer.Guid => Sent<Guid>(example) is null ? null : $"Guid.Parse(\"{example}\")",
        KiotaIndexer.Date => Sent<DateOnly>(example, "yyyy-MM-dd") is { } date
            ? $"new global::Microsoft.Kiota.Abstractions.Date({date.Year}, {date.Month}, {date.Day})" : null,
        KiotaIndexer.Time => Sent<TimeOnly>(example, "HH:mm:ss") is { } time
            ? $"new global::Microsoft.Kiota.Abstractions.Time({time.Hour}, {time.Minute}, {time.Second})" : null,
        KiotaIndexer.Int32 => Sent<int>(example) is null ? null : example,
        KiotaIndexer.Int64 => Sent<long>(example) is null ? null : example,
        KiotaIndexer.Single => Fraction<float>(example, "F"),
        KiotaIndexer.Decimal => Fraction<double>(example, "M"),
        KiotaIndexer.Double => Fraction<double>(example, "D"),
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
