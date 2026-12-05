using System.Globalization;
using System.Numerics;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// A JSON answer of Microcks, read as Jackson's tree (<c>ObjectMapper.readTree</c>, 2.21) reads it: a missing or mistyped
/// field is empty, never an error; an empty body is a missing node; the first value counts and what follows it is ignored;
/// a repeated key keeps its last value; an object is iterated like an array, by its values; a lone surrogate of a string
/// is kept. Native AOT: no reflection, the text is read by <see cref="MicrocksJsonReader"/>.
/// </summary>
internal sealed class MicrocksJson
{
    private enum Kind { Missing, Null, True, False, Integer, Real, Text, Array, Object }

    private static readonly MicrocksJson Absent = new(Kind.Missing);

    private readonly Kind kind;
    private readonly string text = string.Empty;
    private readonly BigInteger integer;
    private readonly double real;
    private readonly IReadOnlyList<MicrocksJson> items = [];
    private readonly IReadOnlyDictionary<string, MicrocksJson> members = new Dictionary<string, MicrocksJson>();

    private MicrocksJson(Kind kind) => this.kind = kind;

    private MicrocksJson(Kind kind, string text) : this(kind) => this.text = text;

    private MicrocksJson(BigInteger integer) : this(Kind.Integer) => this.integer = integer;

    private MicrocksJson(double real) : this(Kind.Real) => this.real = real;

    private MicrocksJson(IReadOnlyList<MicrocksJson> items) : this(Kind.Array) => this.items = items;

    private MicrocksJson(IReadOnlyDictionary<string, MicrocksJson> members) : this(Kind.Object) => this.members = members;

    public static MicrocksJson Missing => Absent;

    internal static MicrocksJson Null { get; } = new(Kind.Null);

    internal static MicrocksJson True { get; } = new(Kind.True);

    internal static MicrocksJson False { get; } = new(Kind.False);

    internal static MicrocksJson Of(string value) => new(Kind.Text, value);

    internal static MicrocksJson Of(BigInteger value) => new(value);

    internal static MicrocksJson Of(double value) => new(value);

    internal static MicrocksJson Of(IReadOnlyList<MicrocksJson> values) => new(values);

    internal static MicrocksJson Of(IReadOnlyDictionary<string, MicrocksJson> values) => new(values);

    /// <summary>The first value of this text, a missing node for a text with nothing but white space; <see cref="FormatException"/> when it is not JSON.</summary>
    public static MicrocksJson Read(string json) => new MicrocksJsonReader(json).First();

    /// <summary>The elements of an array, the values of an object (Jackson iterates both); nothing for any other node.</summary>
    public IEnumerable<MicrocksJson> Elements() => kind switch
    {
        Kind.Array => items,
        Kind.Object => members.Values,
        _ => [],
    };

    public IEnumerable<KeyValuePair<string, MicrocksJson>> Properties() => kind == Kind.Object ? members : [];

    public MicrocksJson Path(string name) => kind == Kind.Object && members.TryGetValue(name, out var found) ? found : Missing;

    /// <summary>The field as text: a string as it is, a number as Jackson writes it (<c>1.50</c> is <c>1.5</c>), a boolean, <c>null</c> for a JSON null, empty for a missing field or a container.</summary>
    public string AsText() => kind switch
    {
        Kind.Text => text,
        Kind.Integer => integer.ToString(CultureInfo.InvariantCulture),
        Kind.Real => JavaDouble.ToString(real),
        Kind.True => "true",
        Kind.False => "false",
        Kind.Null => "null",
        _ => string.Empty,
    };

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
}
