using System.Globalization;
using System.Numerics;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.JsonTrees;

/// <summary>
/// A JSON answer of Microcks or of a Foundry instance, read as Jackson's tree (<c>ObjectMapper.readTree</c>, 2.21) reads it: a missing or mistyped
/// field is empty, never an error; an empty body is a missing node; the first value counts and what follows it is ignored;
/// a repeated key keeps its last value; an object is iterated like an array, by its values; a lone surrogate of a string
/// is kept. Native AOT: no reflection, the text is read by <see cref="JsonTreeReader"/>.
/// </summary>
public sealed class JsonTree
{
    private enum Kind { Missing, Null, True, False, Integer, Real, Decimal, Text, Array, Object }

    private static readonly JsonTree Absent = new(Kind.Missing);

    private readonly Kind kind;
    private readonly string text = string.Empty;
    private readonly BigInteger integer;
    private readonly double real;
    private readonly BigDecimal exact = BigDecimal.Zero;
    private readonly IReadOnlyList<JsonTree> items = [];
    private readonly IReadOnlyDictionary<string, JsonTree> members = new Dictionary<string, JsonTree>();

    private JsonTree(Kind kind) => this.kind = kind;

    private JsonTree(Kind kind, string text) : this(kind) => this.text = text;

    private JsonTree(BigInteger integer) : this(Kind.Integer) => this.integer = integer;

    private JsonTree(double real) : this(Kind.Real) => this.real = real;

    private JsonTree(BigDecimal exact) : this(Kind.Decimal) => this.exact = exact;

    private JsonTree(IReadOnlyList<JsonTree> items) : this(Kind.Array) => this.items = items;

    private JsonTree(IReadOnlyDictionary<string, JsonTree> members) : this(Kind.Object) => this.members = members;

    public static JsonTree Missing => Absent;

    internal static JsonTree Null { get; } = new(Kind.Null);

    internal static JsonTree True { get; } = new(Kind.True);

    internal static JsonTree False { get; } = new(Kind.False);

    internal static JsonTree Of(string value) => new(Kind.Text, value);

    internal static JsonTree Of(BigInteger value) => new(value);

    internal static JsonTree Of(double value) => new(value);

    internal static JsonTree Of(BigDecimal value) => new(value);

    internal static JsonTree Of(IReadOnlyList<JsonTree> values) => new(values);

    internal static JsonTree Of(IReadOnlyDictionary<string, JsonTree> values) => new(values);

    /// <summary>The first value of this text, a missing node for a text with nothing but white space; <see cref="FormatException"/> when it is not JSON.</summary>
    public static JsonTree Read(string json) => new JsonTreeReader(json).First();

    /// <summary>
    /// The first value of this text, a number with a fraction or an exponent kept with its exact decimals (Jackson's
    /// <c>USE_BIG_DECIMAL_FOR_FLOATS</c> with <c>withExactBigDecimals</c>: <c>0.00</c> stays <c>0.00</c>).
    /// </summary>
    internal static JsonTree ReadExact(string json) => new JsonTreeReader(json, exactDecimals: true).First();

    internal bool IsObject => kind == Kind.Object;

    internal bool IsArray => kind == Kind.Array;

    internal bool IsMissing => kind == Kind.Missing;

    internal bool IsNull => kind == Kind.Null;

    internal bool IsBoolean => kind is Kind.True or Kind.False;

    internal bool IsInteger => kind == Kind.Integer;

    internal bool IsDecimal => kind == Kind.Decimal;

    /// <summary>The value of an integer.</summary>
    internal BigInteger IntegerValue => integer;

    /// <summary>The value of a number read with its exact decimals.</summary>
    internal BigDecimal DecimalValue => exact;

    /// <summary>The elements of an array, the values of an object (Jackson iterates both); nothing for any other node.</summary>
    public IEnumerable<JsonTree> Elements() => kind switch
    {
        Kind.Array => items,
        Kind.Object => members.Values,
        _ => [],
    };

    public IEnumerable<KeyValuePair<string, JsonTree>> Properties() => kind == Kind.Object ? members : [];

    public JsonTree Path(string name) => kind == Kind.Object && members.TryGetValue(name, out var found) ? found : Missing;

    /// <summary>The field as text: a string as it is, a number as Jackson writes it (<c>1.50</c> is <c>1.5</c>), a boolean, <c>null</c> for a JSON null, empty for a missing field or a container.</summary>
    public string AsText() => kind switch
    {
        Kind.Text => text,
        Kind.Integer => integer.ToString(CultureInfo.InvariantCulture),
        Kind.Real => JavaDouble.ToString(real),
        Kind.Decimal => exact.ToString(),
        Kind.True => "true",
        Kind.False => "false",
        Kind.Null => "null",
        _ => string.Empty,
    };

    /// <summary>Whether this is a JSON string (Jackson's <c>isTextual</c>).</summary>
    public bool IsTextual => kind == Kind.Text;

    /// <summary>Whether this holds nothing: no element, no member, and every value, null or missing node (Jackson's <c>isEmpty</c>).</summary>
    public bool IsEmpty => kind switch { Kind.Array => items.Count == 0, Kind.Object => members.Count == 0, _ => true };

    /// <summary>The number of elements of an array or members of an object, 0 for any other node (Jackson's <c>size</c>).</summary>
    public int Count => kind switch { Kind.Array => items.Count, Kind.Object => members.Count, _ => 0 };

    public string AsText(string absent) => kind is Kind.Missing or Kind.Null ? absent : AsText();

    /// <summary>A boolean, a text that is <c>true</c> or <c>false</c> (white space around ignored, nothing else), an integer other than 0; otherwise the default.</summary>
    public bool AsBoolean(bool absent) => kind switch
    {
        Kind.True => true,
        Kind.False => false,
        Kind.Integer => !integer.IsZero,
        Kind.Text => JavaDouble.Trimmed(text) switch { "true" => true, "false" => false, _ => absent },
        _ => absent,
    };

    /// <summary>A number as Jackson's <c>asLong</c>: an integer wraps like <c>BigInteger.longValue</c>, a real is truncated, a text is read as Jackson reads it, a boolean is 1 or 0; otherwise the default.</summary>
    public long AsLong(long absent) => kind switch
    {
        Kind.True => 1,
        Kind.False => 0,
        Kind.Integer => (long)(ulong)(integer & ulong.MaxValue),
        Kind.Real => JavaDouble.Truncated(real),
        Kind.Text => JavaDouble.AsLong(text, absent),
        _ => absent,
    };

    /// <summary>A number as Jackson's <c>asInt</c>: an integer keeps its low 32 bits, a real is truncated and saturated, a text is read as Jackson reads it (out of range, the default), a boolean is 1 or 0; otherwise the default.</summary>
    public int AsInt(int absent) => kind switch
    {
        Kind.True => 1,
        Kind.False => 0,
        Kind.Integer => (int)(uint)(integer & uint.MaxValue),
        Kind.Real => double.IsNaN(real) ? 0 : real >= int.MaxValue ? int.MaxValue : real <= int.MinValue ? int.MinValue : (int)real,
        Kind.Text => TextAsInt(absent),
        _ => absent,
    };

    private int TextAsInt(int absent)
    {
        var trimmed = JavaDouble.Trimmed(text);
        var digits = trimmed.Length > 0 && trimmed[0] is '-' or '+' ? trimmed[1..] : trimmed;
        if (digits.Length != 0 && digits.All(char.IsAsciiDigit))
        {
            return long.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole) && whole is >= int.MinValue and <= int.MaxValue ? (int)whole : absent;
        }
        return JavaDouble.TryParse(trimmed, out var number) ? (double.IsNaN(number) ? 0 : number >= int.MaxValue ? int.MaxValue : number <= int.MinValue ? int.MinValue : (int)number) : absent;
    }
}
