using Foundry.Domain.SharedKernel;
namespace Foundry.Domain.Design;

/// <summary>
/// A scalar schema as the AI is told about it (E4.5), as one JSON object: its type and format, its pattern, its
/// bounds, lengths and <c>multipleOf</c>. Never a value: no example, no enumeration.
/// </summary>
internal static class SchemaDescription
{
    internal static string Of(SchemaSpecification schema)
    {
        var range = schema.Range;
        var length = schema.Length;
        var parts = new[]
        {
            Text("type", schema.Type.Name),
            Text("format", schema.Format),
            Text("pattern", schema.Pattern),
            Bound("minimum", range.Minimum),
            Bound("maximum", range.Maximum),
            Number("multipleOf", range.MultipleOf?.ToPlainString()),
            Number("minLength", length.Minimum?.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Number("maxLength", length.Maximum?.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        };
        return "{" + string.Join(",", parts.OfType<string>()) + "}";
    }

    private static string? Text(string key, string? value) =>
        value is null ? null : JsonText.Quoted(key) + ":" + JsonText.Quoted(value);

    private static string? Number(string key, string? value) => value is null ? null : JsonText.Quoted(key) + ":" + value;

    private static string? Bound(string key, NumericBound? bound) =>
        bound is null
            ? null
            : JsonText.Quoted(key) + ":" + bound.Value.ToPlainString()
                + (bound.Exclusive ? "," + JsonText.Quoted("exclusive" + Capitalized(key)) + ":true" : string.Empty);

    private static string Capitalized(string key) => char.ToUpperInvariant(key[0]) + key[1..];
}
