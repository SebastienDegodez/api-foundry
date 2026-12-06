using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// A value the AI proposed for a gap, untrusted (E4.5): it fits its field only when it is a JSON number, string or
/// boolean of at most 512 characters that the field's schema accepts: type, enumeration, range, <c>multipleOf</c>,
/// known format, pattern and length. A number's exponent has at most three digits, and a number no <see cref="decimal"/>
/// holds (<c>1E+999</c>) fits no field whose schema declares bounds or a <c>multipleOf</c>.
/// </summary>
internal sealed partial record ProposedValue(string Json)
{
    private const int Longest = 512;
    private static readonly HashSet<string> Booleans = ["true", "false"];

    internal ExampleValue Value() => new(Json);

    internal bool Fits(ValueField field) =>
        Json.Length <= Longest && IsScalar() && field.Schema.Accepts(Value()) && IsMultiple(field.Schema);

    private bool IsScalar() => IsBoundedNumber() || QuotedText().IsMatch(Json) || Booleans.Contains(Json);

    private bool IsBoundedNumber() => Value().IsNumber() && !LongExponent().IsMatch(Json);

    private bool IsMultiple(SchemaSpecification schema) => !Value().IsNumber() || schema.Range.IsMultiple(Value());

    [GeneratedRegex("\\A\"([^\"\\\\\\x00-\\x1F\\x7F]|\\\\[^\\n\\r\\u0085\\u2028\\u2029])*\"\\z")]
    private static partial Regex QuotedText();

    [GeneratedRegex("[eE](?>[+-]?)(?>0*)[0-9]{4,}")]
    private static partial Regex LongExponent();
}
