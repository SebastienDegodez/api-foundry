using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The data type of a schema, as OpenAPI writes it: its type (<c>object</c>, <c>array</c>, <c>string</c>…), whether
/// it admits <c>null</c>, and its optional format.
/// </summary>
public sealed partial record SchemaType(DeclaredType Declared, string? Format)
{
    private const string ObjectName = "object";
    private const string ArrayName = "array";
    private const string StringName = "string";
    private const string IntegerName = "integer";
    private const string NumberName = "number";
    private const string BooleanName = "boolean";
    private const string NullText = "null";

    /// <summary>A value of another JSON type, per declared type (E1.17).</summary>
    private static readonly Dictionary<string, string> OtherType = new()
    {
        [StringName] = "12345",
        [IntegerName] = "\"not-an-integer\"",
        [NumberName] = "\"not-a-number\"",
        [BooleanName] = "\"not-a-boolean\"",
        [ObjectName] = "\"not-an-object\"",
        [ArrayName] = "\"not-an-array\"",
    };

    /// <summary>An invalid value, per format that has one.</summary>
    private static readonly Dictionary<string, string> InvalidFormat = new()
    {
        ["email"] = "\"claire.martin\"",
        ["date"] = "\"not-a-date\"",
        ["date-time"] = "\"not-a-date-time\"",
        ["uuid"] = "\"not-a-uuid\"",
        ["uri"] = "\"not a uri\"",
        ["ipv4"] = "\"256.0.0.1\"",
        ["ipv6"] = "\"not-an-ipv6\"",
    };

    /// <summary>A type of that name and format that admits no <c>null</c>.</summary>
    public SchemaType(string? name, string? format)
        : this(DeclaredType.Of(name!), format)
    {
    }

    /// <summary>Its type's name; none for an untyped schema.</summary>
    public string? Name => Declared.Name;

    public static SchemaType Of(string? name) => new(name, null);

    internal bool IsObject() => ObjectName == Name;

    internal bool IsArray() => ArrayName == Name;

    /// <summary>A string, or a schema that declares no type.</summary>
    internal bool IsText() => Name is null || StringName == Name;

    /// <summary>
    /// A text value of this type as JSON: any text for a string or an untyped schema, a JSON integer, number or
    /// boolean for those types; none for an object, an array or a text that is no value of the type.
    /// </summary>
    internal string? Literal(string text)
    {
        if (IsText())
        {
            return JsonText.Quoted(text);
        }
        return ScalarPattern() is { } pattern && pattern.IsMatch(text) ? text : null;
    }

    /// <summary>
    /// Whether a value as JSON is one of this type: a JSON string for a string, a JSON integer, number or boolean
    /// for those types; any value for an untyped schema, an object or an array; <c>null</c> when the type admits it.
    /// </summary>
    internal bool Admits(ExampleValue value)
    {
        if (Declared.Nullable && NullText == PlainText.Strip(value.Json))
        {
            return true;
        }
        if (IsText())
        {
            return Name is null || value.IsText();
        }
        return ScalarPattern()?.IsMatch(value.Json) ?? true;
    }

    internal bool IsBoolean() => BooleanName == Name;

    internal bool IsNumeric() => IntegerName == Name || NumberName == Name;

    internal bool IsInteger() => IntegerName == Name;

    /// <summary>
    /// One violation of each constraint it declares: its type, then its format when the format has a known invalid
    /// value (E1.17).
    /// </summary>
    internal IEnumerable<ConstraintViolation> Violations(FieldPath field)
    {
        if (Invalid(OtherType, Name) is { } other)
        {
            yield return ConstraintViolation.Replacing(field, Constraint.Type, other);
        }
        if (Invalid(InvalidFormat, Format) is { } format)
        {
            yield return ConstraintViolation.Replacing(field, Constraint.Format, format);
        }
    }

    private Regex? ScalarPattern() =>
        Name switch
        {
            IntegerName => IntegerText(),
            NumberName => NumberText(),
            BooleanName => BooleanText(),
            _ => null,
        };

    private static ExampleValue? Invalid(Dictionary<string, string> values, string? key) =>
        key is not null && values.TryGetValue(key, out var json) ? new ExampleValue(json) : null;

    [GeneratedRegex("\\A-?(0|[1-9][0-9]*)\\z")]
    private static partial Regex IntegerText();

    [GeneratedRegex("\\A-?(0|[1-9][0-9]*)(\\.[0-9]+)?([eE][+-]?[0-9]+)?\\z")]
    private static partial Regex NumberText();

    [GeneratedRegex("\\A(true|false)\\z")]
    private static partial Regex BooleanText();
}
