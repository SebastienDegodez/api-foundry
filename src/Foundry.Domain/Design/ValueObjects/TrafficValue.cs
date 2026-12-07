using System.Globalization;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A value observed in a body of the traffic and its field (E4.7): <c>order.status</c> = <c>SHIPPED</c>. The field is
/// the dotted path of the member names, letters, digits, <c>_</c> and <c>-</c>, at most <see cref="Longest"/>
/// characters; the value 1 to <see cref="Longest"/> characters, not only spaces, without control or format character
/// (<c>U+FEFF</c>, <c>U+202E</c>, <c>U+200B</c>) nor line or paragraph separator. Traffic is untrusted: anything else is
/// no value of the traffic, so it is never proposed nor found.
/// </summary>
public sealed record TrafficValue
{
    /// <summary>The reason code of a field or a value out of shape or bounds.</summary>
    public const string OutOfShape = "traffic-value-out-of-shape";

    internal const int Longest = 128;

    public TrafficValue(string field, string value)
    {
        if (!FitsField(field) || !FitsValue(value))
        {
            throw new ArgumentException(OutOfShape);
        }

        Field = field;
        Value = value;
    }

    public string Field { get; }

    public string Value { get; }

    /// <summary>The value of this field; none when either is out of shape or bounds.</summary>
    public static TrafficValue? Named(string? field, string? value) =>
        field is not null && FitsField(field) && value is not null && FitsValue(value) ? new TrafficValue(field, value) : null;

    /// <summary>
    /// Whether it may be proposed to a dictionary (§11 Données): its field names no credential, and its value is
    /// neither masked, nor shaped as a secret, nor synthetic, nor shaped as personal data, nor read as a spreadsheet
    /// formula.
    /// </summary>
    internal bool IsProposable() =>
        !new CredentialName(Field).IsCredential() && !MaskedText.Masks(ExampleValue.OfText(Value)) && !SecretShapes.Shown(Value)
        && !SyntheticValues.Holds(Value) && !PersonalValues.Holds(Value) && !FormulaValues.Holds(Value);

    /// <summary>The last segment of its field, the name a dictionary targets.</summary>
    internal string Name() => Field[(Field.LastIndexOf('.') + 1)..];

    /// <summary>The expression <c>[A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]+)*</c>, whole.</summary>
    private static bool FitsField(string field) =>
        field.Length <= Longest
        && field.Split('.').All(segment => segment.Length > 0 && segment.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-'));

    private static bool FitsValue(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= Longest && !value.EnumerateRunes().Any(Control);

    /// <summary>The class <c>[\p{Cc}\p{Cf}\p{Zl}\p{Zp}]</c>, read by code point.</summary>
    private static bool Control(Rune character) =>
        Rune.GetUnicodeCategory(character) is UnicodeCategory.Control or UnicodeCategory.Format
            or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}
