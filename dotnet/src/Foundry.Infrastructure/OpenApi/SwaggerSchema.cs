using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>Which swagger-models class a schema is: it decides how a declared example or enum value is cast (<c>Schema.cast</c>).</summary>
internal enum SwKind
{
    Generic,
    Integer,
    Number,
    Boolean,
    String,
    ByteArray,
    Binary,
    Date,
    DateTime,
    Password,
    Email,
    Uuid,
    Object,
    Array,
    Map,
    Composed,
    Json,
}

/// <summary>A declared value as swagger-parser holds it: how Jackson writes it, its <c>toString</c>, whether it is a <c>String</c>, and the <c>hashCode</c> of the Java object.</summary>
internal sealed record Ex(string Json, string Text, bool IsString, int Hash = 0);

/// <summary>A named example of a media type or a parameter.</summary>
internal sealed class SwExample
{
    public string? Ref { get; set; }

    public Ex? Value { get; set; }
}

/// <summary>
/// The part of swagger-models' <c>Schema</c> the contract reader reads. The kind is fixed at creation, as the class of the
/// Java object is: it casts the example and the enum values set on it, whatever its type and format become.
/// </summary>
internal sealed class Sw
{
    public Sw(SwKind kind, bool v31)
    {
        Kind = kind;
        V31 = v31;
    }

    public SwKind Kind { get; }

    /// <summary>The structure text of the schema the 3.1 dereferencing computed (it clears it when it changes the schema).</summary>
    public string? StructureText { get; set; }

    public bool V31 { get; }

    public string? Type { get; set; }

    public List<string>? Types { get; set; }

    public string? Format { get; set; }

    public bool? Nullable { get; set; }

    public string? Ref { get; set; }

    public List<string>? Enum { get; set; }

    public Ex? Example { get; set; }

    public OrderedDictionary<string, Sw>? Properties { get; set; }

    public List<string>? Required { get; set; }

    public Sw? Items { get; set; }

    /// <summary>A <see cref="Sw"/> or a boolean.</summary>
    public object? AdditionalProperties { get; set; }

    public BigDecimal? Minimum { get; set; }

    public BigDecimal? Maximum { get; set; }

    public BigDecimal? MultipleOf { get; set; }

    public BigDecimal? ExclusiveMinimumValue { get; set; }

    public BigDecimal? ExclusiveMaximumValue { get; set; }

    public bool? ExclusiveMinimum { get; set; }

    public bool? ExclusiveMaximum { get; set; }

    public int? MinLength { get; set; }

    public int? MaxLength { get; set; }

    public string? Pattern { get; set; }

    public List<Sw>? AllOf { get; set; }

    public List<Sw>? OneOf { get; set; }

    public List<Sw>? AnyOf { get; set; }

    /// <summary>A deep copy of the schema (properties, items, additional properties and combinators included): Java deserializes the fragment of a reference afresh.</summary>
    public Sw Clone()
    {
        ReadingLimits.Spend();
        var copy = (Sw)MemberwiseClone();
        copy.StructureText = null;
        copy.Types = Types is null ? null : [.. Types];
        copy.Enum = Enum is null ? null : [.. Enum];
        copy.Required = Required is null ? null : [.. Required];
        copy.Items = Items?.Clone();
        copy.AdditionalProperties = AdditionalProperties is Sw additional ? additional.Clone() : AdditionalProperties;
        if (Properties is not null)
        {
            copy.Properties = new OrderedDictionary<string, Sw>(StringComparer.Ordinal);
            foreach (var property in Properties)
            {
                copy.Properties[property.Key] = property.Value.Clone();
            }
        }

        copy.AllOf = AllOf?.Select(member => member.Clone()).ToList();
        copy.OneOf = OneOf?.Select(member => member.Clone()).ToList();
        copy.AnyOf = AnyOf?.Select(member => member.Clone()).ToList();
        return copy;
    }

    /// <summary><c>SchemaTypeUtil.createSchema(type, format)</c>.</summary>
    public static Sw Create(string? type, string? format) => type switch
    {
        "integer" => new Sw(SwKind.Integer, false) { Type = "integer", Format = BlankToNull(format) },
        "number" => new Sw(SwKind.Number, false) { Type = "number", Format = BlankToNull(format) },
        "boolean" => new Sw(SwKind.Boolean, false) { Type = "boolean", Format = BlankToNull(format) },
        "string" => CreateString(format),
        "object" => new Sw(SwKind.Object, false) { Type = "object" },
        _ => new Sw(SwKind.Generic, false),
    };

    private static Sw CreateString(string? format) => format switch
    {
        "byte" => new Sw(SwKind.ByteArray, false) { Type = "string", Format = "byte" },
        "binary" => new Sw(SwKind.Binary, false) { Type = "string", Format = "binary" },
        "date" => new Sw(SwKind.Date, false) { Type = "string", Format = "date" },
        "date-time" => new Sw(SwKind.DateTime, false) { Type = "string", Format = "date-time" },
        "password" => new Sw(SwKind.Password, false) { Type = "string", Format = "password" },
        "email" => new Sw(SwKind.Email, false) { Type = "string", Format = "email" },
        "uuid" => new Sw(SwKind.Uuid, false) { Type = "string", Format = "uuid" },
        _ => new Sw(SwKind.String, false) { Type = "string", Format = BlankToNull(format) },
    };

    private static string? BlankToNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;

    /// <summary><c>Schema.addProperties</c>: a name written again keeps its place.</summary>
    public void AddProperty(string name, Sw property)
    {
        Properties ??= new OrderedDictionary<string, Sw>(StringComparer.Ordinal);
        Properties[name] = property;
    }

    /// <summary><c>Schema.setRequired</c>: the names the properties declare (all, when it has none yet), once, sorted; none when empty.</summary>
    public void SetRequired(IEnumerable<string> names)
    {
        var kept = names.Where(name => Properties is null || Properties.ContainsKey(name)).Distinct().Order(StringComparer.Ordinal).ToList();
        Required = kept.Count == 0 ? null : kept;
    }

    /// <summary><c>Schema.setExample</c>: the value cast by the class of the schema; none when it cannot be.</summary>
    public void SetExample(Ex value) => Example = Cast(value);

    /// <summary><c>Schema.addEnumItemObject</c>: the item cast, <c>null</c> when it cannot be.</summary>
    public void AddEnumItem(Ex? value)
    {
        Enum ??= [];
        Enum.Add(value is null ? "null" : Cast(value)?.Json ?? "null");
    }

    /// <summary>The <c>cast</c> of each class of swagger-models.</summary>
    public Ex? Cast(Ex value)
    {
        if (V31)
        {
            return value;
        }

        return Kind switch
        {
            SwKind.Integer => SwCasts.AsInteger(value.Text),
            SwKind.Number => SwCasts.AsNumber(value.Text),
            SwKind.Boolean => new Ex(string.Equals(value.Text, "true", StringComparison.OrdinalIgnoreCase) ? "true" : "false", value.Text, false, JavaHash.Of(string.Equals(value.Text, "true", StringComparison.OrdinalIgnoreCase))),
            SwKind.String or SwKind.Password or SwKind.Email => SwCasts.AsString(value.Text),
            SwKind.ByteArray or SwKind.Binary => SwCasts.AsBytes(value.Text),
            SwKind.Date => value.IsString ? SwCasts.AsDate(value.Text) : null,
            SwKind.DateTime => value.IsString ? SwCasts.AsDateTime(value.Text) : null,
            SwKind.Uuid => SwCasts.AsUuid(value.Text),
            _ => value,
        };
    }
}

/// <summary>The casts of swagger-models, reproduced.</summary>
internal static partial class SwCasts
{
    /// <summary><c>Long.parseLong</c> of the text.</summary>
    public static Ex? AsInteger(string text) =>
        IntegerText().IsMatch(text) && long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? new Ex(number.ToString(CultureInfo.InvariantCulture), number.ToString(CultureInfo.InvariantCulture), false, JavaHash.Of(number))
            : null;

    /// <summary><c>new BigDecimal(text)</c>, written in plain notation.</summary>
    public static Ex? AsNumber(string text)
    {
        try
        {
            var number = new BigDecimal(text);
            return new Ex(number.ToPlainString(), number.ToString(), false, JavaHash.Of(number));
        }
        catch (Exception unreadable) when (unreadable is FormatException or ArgumentException or OverflowException)
        {
            return null;
        }
    }

    public static Ex AsString(string text) => new(Quoted(text), text, true, JavaHash.Of(text));

    /// <summary>The bytes of the text, as Jackson writes a <c>byte[]</c>: Base64.</summary>
    public static Ex AsBytes(string text) => new(Quoted(Convert.ToBase64String(Encoding.UTF8.GetBytes(text))), text, false);

    /// <summary>
    /// <c>new SimpleDateFormat("yyyy-MM-dd Z").parse(text + " UTC")</c>, lenient, as Jackson writes a <c>Date</c> (UTC, milliseconds).
    /// The zone is the one that follows the day: <c>UTC</c>, <c>GMT</c> or an offset.
    /// </summary>
    public static Ex? AsDate(string text)
    {
        var match = DateText().Match(text + " UTC");
        if (!match.Success
            || !long.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || !int.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var month)
            || !int.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var day)
            || year is < 1 or > 9999)
        {
            return null;
        }

        var offset = TimeSpan.Zero;
        var zone = match.Groups[4].Value;
        if (zone[0] is '+' or '-')
        {
            var digits = zone[1..].Replace(":", string.Empty, StringComparison.Ordinal);
            offset = new TimeSpan(int.Parse(digits[..2], CultureInfo.InvariantCulture), int.Parse(digits[2..], CultureInfo.InvariantCulture), 0);
            offset = zone[0] == '-' ? -offset : offset;
        }

        try
        {
            var local = new DateTime((int)year, 1, 1, 0, 0, 0, DateTimeKind.Unspecified).AddMonths(month - 1).AddDays(day - 1);
            var utc = local - offset;
            return AsString(utc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture) + "+00:00") with { IsString = false };
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary><c>OffsetDateTime.parse(text)</c>, written as <c>ISO_OFFSET_DATE_TIME</c> writes it.</summary>
    public static Ex? AsDateTime(string text)
    {
        var match = OffsetDateTimeText().Match(text);
        if (!match.Success)
        {
            return null;
        }

        var seconds = match.Groups[6].Success ? int.Parse(match.Groups[6].Value, CultureInfo.InvariantCulture) : 0;
        if (!int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || !TryDate(year, int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture))
            || int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture) > 23
            || int.Parse(match.Groups[5].Value, CultureInfo.InvariantCulture) > 59
            || seconds > 59)
        {
            return null;
        }

        var fraction = match.Groups[7].Success ? match.Groups[7].Value.TrimEnd('0') : string.Empty;
        var zone = match.Groups[8].Value;
        var offset = zone is "Z" or "z" || zone.All(character => character is '+' or '-' or '0' or ':') ? "Z" : zone;
        var written = string.Create(
            CultureInfo.InvariantCulture,
            $"{match.Groups[1].Value}-{match.Groups[2].Value}-{match.Groups[3].Value}T{match.Groups[4].Value}:{match.Groups[5].Value}:{seconds:00}{(fraction.Length == 0 ? string.Empty : "." + fraction)}{offset}");
        return new Ex(Quoted(written), written, false);
    }

    /// <summary><c>UUID.fromString</c>: five groups of hexadecimal digits, as lenient as Java is, written in lower case.</summary>
    public static Ex? AsUuid(string text)
    {
        var parts = text.Split('-');
        if (parts.Length != 5 || parts.Any(part => part.Length == 0 || part.Length > 16 || !part.All(Uri.IsHexDigit)))
        {
            return null;
        }

        var values = parts.Select(part => Convert.ToUInt64(part, 16)).ToArray();
        if (values.Any(value => value > long.MaxValue))
        {
            return null;
        }

        var most = ((values[0] & 0xffffffffUL) << 32) | ((values[1] & 0xffffUL) << 16) | (values[2] & 0xffffUL);
        var least = ((values[3] & 0xffffUL) << 48) | (values[4] & 0xffffffffffffUL);
        var written = string.Create(CultureInfo.InvariantCulture, $"{most >> 32:x8}-{(most >> 16) & 0xffff:x4}-{most & 0xffff:x4}-{least >> 48:x4}-{least & 0xffffffffffffUL:x12}");
        return new Ex(Quoted(written), written, false);
    }

    public static string Quoted(string text)
    {
        var json = new StringBuilder();
        Doc.Quote(json, text);
        return json.ToString();
    }

    private static bool TryDate(int year, int month, int day) =>
        year >= 1 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month);

    [GeneratedRegex(@"\A[+-]?[0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex IntegerText();

    [GeneratedRegex(@"\A([0-9]+)-([0-9]+)-([0-9]+) (UTC|GMT|[+-][0-9]{2}:?[0-9]{2})", RegexOptions.CultureInvariant)]
    private static partial Regex DateText();

    [GeneratedRegex(@"\A([0-9]{4})-([0-9]{2})-([0-9]{2})[Tt]([0-9]{2}):([0-9]{2})(?::([0-9]{2})(?:\.([0-9]{1,9}))?)?([Zz]|[+-][0-9]{2}:[0-9]{2}(?::[0-9]{2})?)\z", RegexOptions.CultureInvariant)]
    private static partial Regex OffsetDateTimeText();
}
