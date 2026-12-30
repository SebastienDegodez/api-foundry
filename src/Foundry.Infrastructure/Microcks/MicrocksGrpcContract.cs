using System.Text.Json;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;
using Google.Protobuf.Reflection;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The contract of a gRPC service as the mock of Microcks uses it: the descriptor <c>protoc</c> made, by which it reads the message it receives and
/// writes the one it gives. Read within the bounds of the one a page describes.
/// </summary>
internal sealed class MicrocksGrpcContract
{
    private readonly GrpcContractMessages messages;
    private readonly Dictionary<string, MethodDescriptorProto> methods;

    private MicrocksGrpcContract(GrpcContractMessages messages, Dictionary<string, MethodDescriptorProto> methods)
    {
        this.messages = messages;
        this.methods = methods;
    }

    /// <summary>None for a service whose contract Microcks does not hold, or that cannot be read.</summary>
    internal static MicrocksGrpcContract? Of(string service, string? descriptor)
    {
        if (descriptor is null)
        {
            return null;
        }

        try
        {
            var files = GrpcDescriptions.Files(descriptor);
            var held = files.SelectMany(file => file.Service.Where(declared => GrpcDeclaredTypes.Under("." + file.Package, declared.Name) == "." + service)).FirstOrDefault();
            return held is null
                ? null
                : new(new GrpcContractMessages(GrpcDeclaredTypes.Of(files)), held.Method.DistinctBy(method => method.Name).ToDictionary(method => method.Name, StringComparer.Ordinal));
        }
        catch (ContractNotReadableException)
        {
            return null;
        }
    }

    /// <summary>The method of this name; none when the contract does not describe it.</summary>
    internal GrpcMethodContract? Method(string name) =>
        methods.TryGetValue(name, out var method) ? new(messages, method.InputType, method.OutputType) { TakesAStream = method.ClientStreaming } : null;
}

/// <summary>What a method takes and gives.</summary>
internal sealed class GrpcMethodContract(GrpcContractMessages messages, string sent, string received)
{
    /// <summary>Whether a client may send it several messages.</summary>
    internal bool TakesAStream { get; init; }

    /// <summary>Whether a client can send this message.</summary>
    internal GrpcFit FitOfSent(GrpcJsonText text) => text.Fit(FitOfSent);

    internal GrpcFit FitOfSent(JsonElement message) => new GrpcMessageFit(messages, isSent: true).Of(message, sent);

    /// <summary>Whether the mock can give this response.</summary>
    internal GrpcFit FitOfReceived(GrpcJsonText text) => text.Fit(root => new GrpcMessageFit(messages, isSent: false).Of(root, received));

    /// <summary>
    /// The fields the mock compares, of those its rules name. The rules name a field as the contract does (<c>payment_id</c>), while the message comes
    /// to them by its names in JSON (<c>paymentId</c>): a field whose two names differ is never compared. Null when Foundry cannot read the message, whose file the contract lacks.
    /// </summary>
    internal IReadOnlyList<string>? Compared(IReadOnlySet<string> rules) =>
        messages.Fields(sent)?.All.Where(field => rules.Contains(field.JsonName) && !field.IsRepeated).Select(field => field.JsonName).ToList();

    /// <summary>What the mock looks an example up by for this message, which follows the contract.</summary>
    internal GrpcCriteria CriteriaOf(GrpcJsonText text, IReadOnlySet<string> rules) =>
        messages.Fields(sent) is { } fields && text.Root is { ValueKind: JsonValueKind.Object } root ? GrpcCriteria.Of(new GrpcReceivedMessage(messages, fields, root), rules) : GrpcCriteria.Unknown;
}

/// <summary>The messages and the enumerations of a contract, the fields of each indexed once.</summary>
internal sealed class GrpcContractMessages(GrpcDeclaredTypes declared)
{
    private readonly Dictionary<string, GrpcMessageFields?> read = new(StringComparer.Ordinal);

    /// <summary>The fields of the message of this full name; none for one Foundry does not hold, or written in proto2, whose rules differ.</summary>
    internal GrpcMessageFields? Fields(string message)
    {
        if (!read.TryGetValue(message, out var fields))
        {
            read[message] = fields = declared.Message(message) is { Proto2: false } held ? new GrpcMessageFields(held.Message) : null;
        }

        return fields;
    }

    internal EnumDescriptorProto? Enumeration(string name) => declared.Enumeration(name);
}

/// <summary>The fields of a message, by both names a message in JSON may give them.</summary>
internal sealed class GrpcMessageFields
{
    private readonly Dictionary<string, GrpcMessageField> named = new(StringComparer.Ordinal);

    internal GrpcMessageFields(DescriptorProto message)
    {
        IsMapEntry = message.Options?.MapEntry is true;
        All = [.. message.Field.Select(field => new GrpcMessageField(field))];
        foreach (var field in All)
        {
            named.TryAdd(field.JsonName, field);
            named.TryAdd(field.Name, field);
        }
    }

    /// <summary>Whether it is an entry <c>protoc</c> made of a map: its key, then its value.</summary>
    internal bool IsMapEntry { get; }

    internal IReadOnlyList<GrpcMessageField> All { get; }

    internal GrpcMessageField? Named(string name) => named.GetValueOrDefault(name);
}

/// <summary>A field of a message.</summary>
internal sealed class GrpcMessageField(FieldDescriptorProto field)
{
    internal string Name { get; } = field.Name;

    /// <summary>Its name in JSON: the one the contract gives, else its name without the underscores, a capital after each.</summary>
    internal string JsonName { get; } = field.JsonName.Length > 0 ? field.JsonName : InJson(field.Name);

    internal FieldDescriptorProto.Types.Type Type { get; } = field.Type;

    /// <summary>The full name of its message or of its enumeration.</summary>
    internal string TypeName { get; } = field.TypeName;

    internal bool IsRepeated { get; } = field.Label == FieldDescriptorProto.Types.Label.Repeated;

    /// <summary>Whether the message tells that it is given, even with the value by default of its type (<c>optional</c>, or one of an exclusive choice).</summary>
    internal bool TellsPresence { get; } = field.HasOneofIndex;

    /// <summary>The exclusive choice it is part of; none for another one.</summary>
    internal int? Choice { get; } = field.HasOneofIndex && !field.Proto3Optional ? field.OneofIndex : null;

    private static string InJson(string name) =>
        string.Concat(name.Select((letter, at) => at > 0 && name[at - 1] == '_' ? char.ToUpperInvariant(letter) : letter).Where(letter => letter != '_'));
}
