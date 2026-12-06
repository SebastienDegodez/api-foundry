using System.Globalization;
using System.Numerics;
using System.Text;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.OpenApi;

internal enum DocKind
{
    Null,
    Boolean,
    Integer,
    Float,
    Text,
    Array,
    Object,
}

/// <summary>
/// The tree swagger-parser builds of an OpenAPI text (its YAML loader, SnakeYAML's <c>SafeConstructor</c> with no timestamp,
/// converted to a Jackson <c>JsonNode</c>): scalars typed, aliases and merge keys expanded (an alias is the very node), a
/// mapping in document order. Read by <see cref="SnakeYamlDocs"/>.
/// </summary>
internal sealed class Doc
{
    private readonly OrderedDictionary<string, Doc>? fields;
    private readonly List<Doc>? items;

    private Doc(DocKind kind, string? text = null, BigInteger integer = default, double real = 0, bool truth = false)
    {
        Kind = kind;
        TextValue = text;
        IntegerValue = integer;
        RealValue = real;
        BooleanValue = truth;
        fields = kind == DocKind.Object ? new OrderedDictionary<string, Doc>(StringComparer.Ordinal) : null;
        items = kind == DocKind.Array ? [] : null;
    }

    public static Doc Null { get; } = new(DocKind.Null);

    public DocKind Kind { get; }

    public string? TextValue { get; }

    public BigInteger IntegerValue { get; }

    public double RealValue { get; }

    public bool BooleanValue { get; }

    public bool IsObject => Kind == DocKind.Object;

    public bool IsArray => Kind == DocKind.Array;

    public bool IsText => Kind == DocKind.Text;

    public bool IsNumber => Kind is DocKind.Integer or DocKind.Float;

    public IEnumerable<KeyValuePair<string, Doc>> Fields => fields ?? Enumerable.Empty<KeyValuePair<string, Doc>>();

    public IReadOnlyList<Doc> Items => items ?? (IReadOnlyList<Doc>)[];

    public static Doc Text(string text) => new(DocKind.Text, text);

    public static Doc Boolean(bool value) => new(DocKind.Boolean, truth: value);

    public static Doc Integer(BigInteger value) => new(DocKind.Integer, integer: value);

    public static Doc Float(double value) => new(DocKind.Float, real: value);

    public static Doc NewObject() => new(DocKind.Object);

    public static Doc NewArray() => new(DocKind.Array);

    /// <summary>A field of an object; none for a missing field and for any other node.</summary>
    public Doc? Get(string name) => fields is not null && fields.TryGetValue(name, out var value) ? value : null;

    /// <summary>A field read: a name written twice keeps its first place and its last value (<c>LinkedHashMap.put</c>).</summary>
    internal void Set(string name, Doc value) => fields![name] = value;

    internal void Add(Doc item) => items!.Add(item);

    public string? TextOf(string name) => Get(name) is { IsText: true } node ? node.TextValue : null;

    /// <summary>The text of a scalar as Java's <c>toString</c> of the object swagger-parser holds (a double as <c>Double.toString</c>).</summary>
    public string ScalarText() => Kind switch
    {
        DocKind.Text => TextValue!,
        DocKind.Boolean => BooleanValue ? "true" : "false",
        DocKind.Integer => IntegerValue.ToString(CultureInfo.InvariantCulture),
        DocKind.Float => JavaDouble.ToString(RealValue),
        DocKind.Null => "null",
        _ => Json(),
    };

    /// <summary>The tree as Jackson's compact writer writes it.</summary>
    public string Json()
    {
        var text = new StringBuilder();
        Write(text);
        return text.ToString();
    }

    /// <summary>
    /// A number read as an example: an integer as it is, a fraction as <c>new BigDecimal(Double.toString(d))</c> in plain
    /// notation; a double that is not finite is refused (<see cref="FormatException"/>), as <c>NumberFormatException</c> refuses the document.
    /// </summary>
    public string ExampleJson()
    {
        if (Kind != DocKind.Float)
        {
            return Json();
        }

        if (!double.IsFinite(RealValue))
        {
            throw new FormatException("A number that is not finite");
        }

        return new BigDecimal(JavaDouble.ToString(RealValue)).ToPlainString();
    }

    private void Write(StringBuilder text)
    {
        switch (Kind)
        {
            case DocKind.Null:
                text.Append("null");
                break;
            case DocKind.Boolean:
                text.Append(BooleanValue ? "true" : "false");
                break;
            case DocKind.Integer:
                text.Append(IntegerValue.ToString(CultureInfo.InvariantCulture));
                break;
            case DocKind.Float:
                if (double.IsFinite(RealValue))
                {
                    text.Append(JavaDouble.ToString(RealValue));
                }
                else
                {
                    Quote(text, JavaDouble.ToString(RealValue));
                }
                break;
            case DocKind.Text:
                Quote(text, TextValue!);
                break;
            case DocKind.Array:
                text.Append('[');
                for (var at = 0; at < items!.Count; at++)
                {
                    text.Append(at == 0 ? string.Empty : ",");
                    items[at].Write(text);
                }
                text.Append(']');
                break;
            default:
                text.Append('{');
                var first = true;
                foreach (var field in fields!)
                {
                    text.Append(first ? string.Empty : ",");
                    first = false;
                    Quote(text, field.Key);
                    text.Append(':');
                    field.Value.Write(text);
                }
                text.Append('}');
                break;
        }
    }

    /// <summary>A string as Jackson writes it: quote, backslash and control characters escaped, the rest as is.</summary>
    internal static void Quote(StringBuilder text, string word)
    {
        text.Append('"');
        foreach (var character in word)
        {
            switch (character)
            {
                case '"':
                    text.Append("\\\"");
                    break;
                case '\\':
                    text.Append("\\\\");
                    break;
                case '\n':
                    text.Append("\\n");
                    break;
                case '\r':
                    text.Append("\\r");
                    break;
                case '\t':
                    text.Append("\\t");
                    break;
                case '\b':
                    text.Append("\\b");
                    break;
                case '\f':
                    text.Append("\\f");
                    break;
                case < ' ':
                    text.Append("\\u").Append(((int)character).ToString("X4", CultureInfo.InvariantCulture));
                    break;
                default:
                    text.Append(character);
                    break;
            }
        }
        text.Append('"');
    }
}
