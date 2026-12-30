using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Google.Protobuf.Reflection;
using FieldType = Google.Protobuf.Reflection.FieldDescriptorProto.Types.Type;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// What the mock looks an example up by: the name and the value of each field its rules compare (<c>?id=REF-1?page=2</c>), in the order of their names;
/// none when the message holds a list or a message, which it does not turn into values. Not known when Foundry cannot tell how Microcks writes a value.
/// </summary>
internal readonly record struct GrpcCriteria(bool IsKnown, string? Value)
{
    internal static GrpcCriteria Unknown { get; }

    internal static GrpcCriteria Of(GrpcReceivedMessage message, IReadOnlySet<string> rules)
    {
        List<GrpcReceivedField> fields = [.. message.Fields()];
        if (fields.Exists(field => field.IsNoValue))
        {
            return new(true, null);
        }

        // A field the rules do not name counts for nothing, whatever Microcks writes of it.
        List<GrpcReceivedField> compared = [.. fields.Where(field => rules.Contains(field.Name)).OrderBy(field => field.Name, StringComparer.Ordinal)];
        return compared.Exists(field => field.Text is null) ? Unknown : new(true, string.Concat(compared.Select(field => $"?{field.Name}={field.Text}")));
    }
}

/// <summary>A field of a message once Microcks received it: its name in JSON, its value as text, none when Foundry cannot tell it, and whether it is a list, a map or a message.</summary>
internal readonly record struct GrpcReceivedField(string Name, string? Text, bool IsNoValue = false);

/// <summary>
/// A message that follows its contract, as Microcks writes it again in JSON once received: each field by its name in JSON, one that holds the value
/// by default of its type left out unless the message tells its presence, an enumeration by the name of its value.
/// </summary>
internal sealed class GrpcReceivedMessage(GrpcContractMessages messages, GrpcMessageFields fields, JsonElement message)
{
    internal IEnumerable<GrpcReceivedField> Fields() =>
        message.EnumerateObject().Select(member => (Field: fields.Named(member.Name)!, member.Value)).Where(member => member.Value.ValueKind != JsonValueKind.Null)
            .Select(member => Received(member.Field, member.Value)).OfType<GrpcReceivedField>();

    private GrpcReceivedField? Received(GrpcMessageField field, JsonElement value)
    {
        if (field.IsRepeated)
        {
            var isEmpty = value.ValueKind == JsonValueKind.Array ? value.GetArrayLength() == 0 : !value.EnumerateObject().Any();
            return isEmpty ? null : new(field.JsonName, null, IsNoValue: true);
        }

        if (field.Type == FieldType.Message)
        {
            // A type Google gives may be written as one value: a date, a text.
            return new(field.JsonName, null, IsNoValue: messages.Fields(field.TypeName) is not null && !field.TypeName.StartsWith(".google.protobuf.", StringComparison.Ordinal));
        }

        var text = TextOf(field, GrpcJsonText.TextOf(value) ?? value.GetRawText());
        return text is not null && text == ByDefault(field) && !field.TellsPresence ? null : new(field.JsonName, text);
    }

    private string? TextOf(GrpcMessageField field, string written) => field.Type switch
    {
        FieldType.Enum => ValueOf(field.TypeName, written),
        FieldType.Double => Real(double.Parse(written, CultureInfo.InvariantCulture)),
        FieldType.Float => Real(float.Parse(written, CultureInfo.InvariantCulture)),
        FieldType.String or FieldType.Bytes or FieldType.Bool => written,
        _ => BigInteger.Parse(written, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
    };

    private string? ByDefault(GrpcMessageField field) => field.Type switch
    {
        FieldType.String or FieldType.Bytes => string.Empty,
        FieldType.Bool => "false",
        FieldType.Enum => ValueOf(field.TypeName, "0"),
        FieldType.Double or FieldType.Float => "0.0",
        _ => "0",
    };

    /// <summary>The name of a value of an enumeration; none for a number that has several.</summary>
    private string? ValueOf(string enumeration, string written)
    {
        var values = messages.Enumeration(enumeration)!.Value;
        var number = values.FirstOrDefault(value => value.Name == written)?.Number ?? int.Parse(written, CultureInfo.InvariantCulture);
        return values.Where(value => value.Number == number).Take(2).ToList() is [var only] ? only.Name : null;
    }

    /// <summary>As Java writes it, between a thousandth and ten million; none beyond, where it writes an exponent, nor for the zero below zero.</summary>
    private static string? Real(double number) => Math.Abs(number) is >= 1e-3 and < 1e7 || (number == 0 && !double.IsNegative(number)) ? Whole(number.ToString("R", CultureInfo.InvariantCulture)) : null;

    private static string? Real(float number) => Math.Abs(number) is >= 1e-3f and < 1e7f || (number == 0 && !float.IsNegative(number)) ? Whole(number.ToString("R", CultureInfo.InvariantCulture)) : null;

    private static string Whole(string number) => number.Contains('.') ? number : number + ".0";
}
