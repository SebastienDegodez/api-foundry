using System.Buffers.Text;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Google.Protobuf.Reflection;
using FieldType = Google.Protobuf.Reflection.FieldDescriptorProto.Types.Type;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Whether a JSON value is a message of a contract, as observed of its reader: <c>grpcurl</c> 1.9 for one sent, Microcks 1.16.0 for one received. Both
/// refuse a field the message does not have and a number out of its range; the second alone takes a number for a text. What only one version of
/// a reader decides is not told.
/// </summary>
internal sealed partial class GrpcMessageFit(GrpcContractMessages messages, bool isSent)
{
    /// <summary>The messages within one another Foundry follows.</summary>
    private const int MostLevels = 60;

    private const string WellKnown = ".google.protobuf.";

    internal GrpcFit Of(JsonElement value, string message) => OfMessage(value, message, MostLevels);

    /// <summary>Refused as soon as one part is, else not known as soon as one part is not.</summary>
    private static GrpcFit Worst(IEnumerable<GrpcFit> parts)
    {
        var worst = GrpcFit.Follows;
        foreach (var part in parts)
        {
            worst = part > worst ? part : worst;
            if (worst == GrpcFit.Breaks)
            {
                break;
            }
        }

        return worst;
    }

    private static GrpcFit When(bool follows, GrpcFit otherwise) => follows ? GrpcFit.Follows : otherwise;

    private GrpcFit OfMessage(JsonElement value, string message, int levels)
    {
        if (levels == 0)
        {
            return GrpcFit.Unsure;
        }

        if (message.StartsWith(WellKnown, StringComparison.Ordinal))
        {
            return OfWellKnown(value, message[WellKnown.Length..]);
        }

        // A client may take null for no message at all.
        if (messages.Fields(message) is not { } fields || value.ValueKind == JsonValueKind.Null)
        {
            return GrpcFit.Unsure;
        }

        return value.ValueKind == JsonValueKind.Object ? OfMembers(value, fields, levels) : GrpcFit.Breaks;
    }

    private GrpcFit OfMembers(JsonElement value, GrpcMessageFields fields, int levels)
    {
        var (given, choices) = (new HashSet<GrpcMessageField>(), new HashSet<int>());
        return Worst(value.EnumerateObject().Select(member =>
        {
            if (GrpcJsonText.NameOf(member) is not { } name)
            {
                return GrpcFit.Unsure;
            }

            if (fields.Named(name) is not { } field)
            {
                return GrpcFit.Breaks;
            }

            // A field given twice, or two of an exclusive choice: the last one, or a refusal.
            var once = given.Add(field) && (field.Choice is not { } choice || choices.Add(choice));
            return Worst([When(once, GrpcFit.Unsure), OfField(member.Value, field, levels)]);
        }));
    }

    private GrpcFit OfField(JsonElement value, GrpcMessageField field, int levels)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            // No value; a client may refuse it for a field whose presence is told.
            return When(!isSent || !field.TellsPresence, GrpcFit.Unsure);
        }

        if (!field.IsRepeated)
        {
            return OfOne(value, field, levels);
        }

        if (field.Type == FieldType.Message && messages.Fields(field.TypeName) is { IsMapEntry: true } entry)
        {
            return value.ValueKind == JsonValueKind.Object ? Worst(value.EnumerateObject().Select(member => OfEntry(member, entry, levels))) : GrpcFit.Breaks;
        }

        return value.ValueKind == JsonValueKind.Array ? Worst(value.EnumerateArray().Select(item => OfItem(item, field, levels))) : Refused();
    }

    private GrpcFit OfEntry(JsonProperty member, GrpcMessageFields entry, int levels)
    {
        if (GrpcJsonText.NameOf(member) is not { } key || entry.All is not [var keys, var values])
        {
            return GrpcFit.Unsure;
        }

        var ofKey = keys.Type switch
        {
            FieldType.String => GrpcFit.Follows,
            FieldType.Bool => When(key is "true" or "false", GrpcFit.Breaks),
            _ => OfInteger(key, keys.Type, isText: true),
        };
        return Worst([ofKey, OfItem(member.Value, values, levels)]);
    }

    /// <summary>An item of a list or of a map, which may not be null.</summary>
    private GrpcFit OfItem(JsonElement value, GrpcMessageField field, int levels) => value.ValueKind == JsonValueKind.Null ? Refused() : OfOne(value, field, levels);

    /// <summary>Refused by the mock; a client may take it.</summary>
    private GrpcFit Refused() => isSent ? GrpcFit.Unsure : GrpcFit.Breaks;

    private GrpcFit OfOne(JsonElement value, GrpcMessageField field, int levels) => field.Type switch
    {
        FieldType.Message => OfMessage(value, field.TypeName, levels - 1),
        FieldType.Group => GrpcFit.Unsure,
        FieldType.Enum => OfEnumeration(value, field.TypeName),
        _ => OfScalar(value, field.Type),
    };

    private GrpcFit OfScalar(JsonElement value, FieldType type)
    {
        // Both readers may take the only item of a list for the value itself.
        if (value.ValueKind is JsonValueKind.Array or JsonValueKind.Object)
        {
            return value.ValueKind == JsonValueKind.Array ? GrpcFit.Unsure : GrpcFit.Breaks;
        }

        var text = GrpcJsonText.TextOf(value);
        if (value.ValueKind == JsonValueKind.String && text is null)
        {
            return GrpcFit.Unsure;
        }

        return type switch
        {
            FieldType.String => When(text is not null || !isSent, GrpcFit.Breaks),
            FieldType.Bytes => When(text is not null && IsBase64(text), GrpcFit.Unsure),
            FieldType.Bool => When(value.ValueKind is JsonValueKind.True or JsonValueKind.False || text is "true" or "false", GrpcFit.Breaks),
            _ when value.ValueKind is JsonValueKind.True or JsonValueKind.False => GrpcFit.Breaks,
            FieldType.Double or FieldType.Float => OfReal(text ?? value.GetRawText(), type),
            _ => OfInteger(text ?? value.GetRawText(), type, isText: text is not null),
        };
    }

    private static bool IsBase64(string text) => Base64.IsValid(text) && Convert.ToBase64String(Convert.FromBase64String(text)) == text;

    private GrpcFit OfReal(string written, FieldType type)
    {
        if (written is "NaN" or "Infinity" or "-Infinity")
        {
            return GrpcFit.Follows;
        }

        if (!Number().IsMatch(written))
        {
            return written.Any(char.IsDigit) ? GrpcFit.Unsure : GrpcFit.Breaks;
        }

        var number = double.Parse(written, CultureInfo.InvariantCulture);
        return When(type == FieldType.Double ? double.IsFinite(number) : float.IsFinite((float)number), Refused());
    }

    private GrpcFit OfInteger(string written, FieldType type, bool isText)
    {
        if (Whole().IsMatch(written))
        {
            // No number of 64 bits is longer.
            return When(written.Length <= 20 && IsInRange(BigInteger.Parse(written, CultureInfo.InvariantCulture), type), GrpcFit.Breaks);
        }

        if (isText)
        {
            return written.Any(char.IsDigit) ? GrpcFit.Unsure : GrpcFit.Breaks;
        }

        // « 5.0 »: the mock takes it for 5, a client does not read it.
        if (isSent || !decimal.TryParse(written, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return isSent ? GrpcFit.Breaks : GrpcFit.Unsure;
        }

        return When(decimal.Truncate(number) == number && IsInRange(new BigInteger(number), type), GrpcFit.Breaks);
    }

    private static bool IsInRange(BigInteger number, FieldType type) => type switch
    {
        FieldType.Int32 or FieldType.Sint32 or FieldType.Sfixed32 => number >= int.MinValue && number <= int.MaxValue,
        FieldType.Uint32 or FieldType.Fixed32 => number >= uint.MinValue && number <= uint.MaxValue,
        FieldType.Uint64 or FieldType.Fixed64 => number >= ulong.MinValue && number <= ulong.MaxValue,
        _ => number >= long.MinValue && number <= long.MaxValue,
    };

    /// <summary>A value by its name; by its number, only one the enumeration names is known to be taken.</summary>
    private GrpcFit OfEnumeration(JsonElement value, string name)
    {
        if (messages.Enumeration(name) is not { } enumeration || value.ValueKind == JsonValueKind.Array || (value.ValueKind == JsonValueKind.String && GrpcJsonText.TextOf(value) is null))
        {
            return GrpcFit.Unsure;
        }

        if (GrpcJsonText.TextOf(value) is { } text)
        {
            return When(enumeration.Value.Any(known => known.Name == text), Number().IsMatch(text) ? GrpcFit.Unsure : GrpcFit.Breaks);
        }

        return value.ValueKind == JsonValueKind.Number
            ? When(value.TryGetInt32(out var number) && enumeration.Value.Any(known => known.Number == number), GrpcFit.Unsure)
            : GrpcFit.Breaks;
    }

    /// <summary>A type Google gives, written in its own way; only what both readers are known to take is told.</summary>
    private GrpcFit OfWellKnown(JsonElement value, string type) => type switch
    {
        "Timestamp" => When(GrpcJsonText.TextOf(value) is { } date && Date().IsMatch(date)
            && DateTimeOffset.TryParse(date[..19] + "Z", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), GrpcFit.Unsure),
        "Duration" => When(GrpcJsonText.TextOf(value) is { } duration && Seconds().IsMatch(duration), GrpcFit.Unsure),
        "Empty" => When(value.ValueKind == JsonValueKind.Object && !value.EnumerateObject().Any(), GrpcFit.Unsure),
        "StringValue" => OfWrapped(value, FieldType.String),
        "BytesValue" => OfWrapped(value, FieldType.Bytes),
        "BoolValue" => OfWrapped(value, FieldType.Bool),
        "DoubleValue" => OfWrapped(value, FieldType.Double),
        "FloatValue" => OfWrapped(value, FieldType.Float),
        "Int32Value" => OfWrapped(value, FieldType.Int32),
        "UInt32Value" => OfWrapped(value, FieldType.Uint32),
        "Int64Value" => OfWrapped(value, FieldType.Int64),
        "UInt64Value" => OfWrapped(value, FieldType.Uint64),
        _ => GrpcFit.Unsure,
    };

    private GrpcFit OfWrapped(JsonElement value, FieldType type) => OfScalar(value, type) == GrpcFit.Follows ? GrpcFit.Follows : GrpcFit.Unsure;

    [GeneratedRegex(@"^-?(0|[1-9][0-9]*)\z", RegexOptions.CultureInvariant)]
    private static partial Regex Whole();

    /// <summary>A number as JSON writes it, of a reasonable length.</summary>
    [GeneratedRegex(@"^-?(0|[1-9][0-9]{0,99})(\.[0-9]{1,99})?([eE][+-]?[0-9]{1,9})?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Number();

    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]{1,9})?(Z|[+-](0[0-9]|1[0-4]):[0-5][0-9])\z", RegexOptions.CultureInvariant)]
    private static partial Regex Date();

    [GeneratedRegex(@"^-?(0|[1-9][0-9]{0,9})(\.[0-9]{1,9})?s\z", RegexOptions.CultureInvariant)]
    private static partial Regex Seconds();
}
