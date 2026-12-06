using System.Numerics;

namespace Foundry.Infrastructure.Shared.Yaml;

/// <summary>What a <see cref="JacksonNode"/> holds, as the node types Jackson's <c>readTree</c> builds.</summary>
internal enum JacksonNodeKind
{
    Missing,
    Null,
    Text,
    Boolean,
    Integer,
    Float,
    Binary,
    Object,
    Array,
}

/// <summary>
/// A node of the tree Jackson's <c>ObjectMapper(YAMLFactory).readTree</c> gives (<c>JsonNode</c>), with the reads the Java
/// adapters make of it: <c>path</c> (a missing node for anything but a field of an object), <c>isTextual</c>,
/// <c>isBoolean</c>, <c>isIntegralNumber</c>, <c>canConvertToLong</c>, and the iteration of a container (the items of an
/// array, the values of an object, nothing for any other node). Built by <see cref="JacksonYaml"/>.
/// </summary>
internal sealed class JacksonNode
{
    public static readonly JacksonNode Missing = new(JacksonNodeKind.Missing);

    private readonly OrderedDictionary<string, JacksonNode>? fields;
    private readonly List<JacksonNode>? items;

    private JacksonNode(JacksonNodeKind kind, string? text = null, BigInteger integer = default, bool truth = false, double real = 0)
    {
        Kind = kind;
        TextValue = text;
        RealValue = real;
        IntegerValue = integer;
        BooleanValue = truth;
        fields = kind == JacksonNodeKind.Object ? new OrderedDictionary<string, JacksonNode>(StringComparer.Ordinal) : null;
        items = kind == JacksonNodeKind.Array ? [] : null;
    }

    public JacksonNodeKind Kind { get; }

    /// <summary>The text of a textual node.</summary>
    public string? TextValue { get; }

    /// <summary>The value of an integral number.</summary>
    public BigInteger IntegerValue { get; }

    /// <summary>The value of a floating point number.</summary>
    public double RealValue { get; }

    /// <summary>The value of a boolean.</summary>
    public bool BooleanValue { get; }

    public bool IsTextual => Kind == JacksonNodeKind.Text;

    public bool IsBoolean => Kind == JacksonNodeKind.Boolean;

    public bool IsIntegralNumber => Kind == JacksonNodeKind.Integer;

    /// <summary><c>canConvertToLong</c>: an integral number within the range of a long.</summary>
    public bool CanConvertToLong => IsIntegralNumber && IntegerValue >= long.MinValue && IntegerValue <= long.MaxValue;

    /// <summary><c>asLong</c> of a number <see cref="CanConvertToLong"/> accepts.</summary>
    public long AsLong => (long)IntegerValue;

    /// <summary>What iterating the node gives: the items of an array, the values of an object, nothing otherwise.</summary>
    public IEnumerable<JacksonNode> Elements => items ?? (IEnumerable<JacksonNode>?)fields?.Values ?? [];

    public static JacksonNode Null() => new(JacksonNodeKind.Null);

    public static JacksonNode Text(string text) => new(JacksonNodeKind.Text, text);

    public static JacksonNode Boolean(bool value) => new(JacksonNodeKind.Boolean, truth: value);

    public static JacksonNode Integer(BigInteger value) => new(JacksonNodeKind.Integer, integer: value);

    public static JacksonNode Float(double value) => new(JacksonNodeKind.Float, real: value);

    public static JacksonNode Binary() => new(JacksonNodeKind.Binary);

    public static JacksonNode Object() => new(JacksonNodeKind.Object);

    public static JacksonNode Array() => new(JacksonNodeKind.Array);

    /// <summary>
    /// <c>asText(absent)</c>: a text as it is, a number as Jackson writes it, a boolean, <c>absent</c> for a null or a missing
    /// node, an empty text for a container.
    /// </summary>
    public string AsText(string absent) => Kind switch
    {
        JacksonNodeKind.Text => TextValue!,
        JacksonNodeKind.Boolean => BooleanValue ? "true" : "false",
        JacksonNodeKind.Integer => IntegerValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
        JacksonNodeKind.Float => JsonTrees.JavaDouble.ToString(RealValue),
        JacksonNodeKind.Object or JacksonNodeKind.Array or JacksonNodeKind.Binary => string.Empty,
        _ => absent,
    };

    /// <summary><c>path(name)</c>: the field of an object, a missing node for any other.</summary>
    public JacksonNode Path(string name) => fields?.GetValueOrDefault(name) ?? Missing;

    /// <summary>A field read: a name written twice keeps its first place and its last value, as an <c>ObjectNode</c>.</summary>
    internal void Set(string name, JacksonNode value) => fields![name] = value;

    internal void Add(JacksonNode item) => items!.Add(item);
}
