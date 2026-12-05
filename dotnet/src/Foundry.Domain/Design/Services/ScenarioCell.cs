using Foundry.Domain.SharedKernel;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// The text of a scenario cell or step parameter read against the schema of the field it names (E1.3): as JSON, and
/// whether the contract accepts it.
/// </summary>
internal static class ScenarioCell
{
    private const string BooleanName = "boolean";
    private const string IntegerName = "integer";
    private static readonly HashSet<string> Numbers = ["number", IntegerName];
    private static readonly HashSet<string> Booleans = ["true", "false"];

    /// <summary>
    /// The cell as JSON: a number or a boolean as such where the schema asks for one and the text is one, else a JSON
    /// string. A number is written as JSON writes it: <c>+5</c>, <c>05</c> and <c>.5</c> give <c>5</c>, <c>5</c> and
    /// <c>0.5</c>.
    /// </summary>
    internal static ExampleValue Json(SchemaSpecification schema, string text)
    {
        var type = schema.Type.Name;
        if (BooleanName == type && Booleans.Contains(text))
        {
            return new ExampleValue(text);
        }
        return Number(text) is { } number && type is not null && Numbers.Contains(type)
            ? new ExampleValue(number.ToString())
            : new ExampleValue(JsonText.Quoted(text));
    }

    /// <summary>
    /// The text of the first cell whose normalized name is the field's (<c>Postal_Code</c> names <c>postalCode</c>),
    /// in the cells' order.
    /// </summary>
    internal static string? Named(IReadOnlyDictionary<string, string> cells, string fieldName)
    {
        var normalized = ValueField.Normalized(fieldName);
        return cells.Where(cell => ValueField.Normalized(cell.Key) == normalized).Select(cell => cell.Value).FirstOrDefault();
    }

    /// <summary>
    /// Whether the contract accepts the cell for this field: one of its enumerated values, its pattern, a number
    /// (whole for an integer) within its range, a boolean.
    /// </summary>
    internal static bool Accepted(SchemaSpecification schema, string text) =>
        schema.Enumeration.Accepts(Json(schema, text)) && ByType(schema, text) && (schema.Pattern is not { } pattern || Matches(pattern, text));

    /// <summary>
    /// Whether the text matches the contract's pattern; a pattern Java cannot read judges nothing, as the generators
    /// give it no value either.
    /// </summary>
    private static bool Matches(string pattern, string text)
    {
        try
        {
            return new Regex(pattern).IsMatch(text);
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    private static bool ByType(SchemaSpecification schema, string text)
    {
        var type = schema.Type.Name;
        if (BooleanName == type)
        {
            return Booleans.Contains(text);
        }
        if (type is null || !Numbers.Contains(type))
        {
            return true;
        }
        return Number(text) is { } number
            && (IntegerName != type || number.StripTrailingZeros().Scale <= 0)
            && schema.Range.Admits(number);
    }

    private static BigDecimal? Number(string text)
    {
        try
        {
            return new BigDecimal(JavaTrim(text));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string JavaTrim(string text)
    {
        var start = 0;
        var end = text.Length;
        while (start < end && text[start] <= ' ')
        {
            start++;
        }
        while (end > start && text[end - 1] <= ' ')
        {
            end--;
        }
        return text[start..end];
    }
}
