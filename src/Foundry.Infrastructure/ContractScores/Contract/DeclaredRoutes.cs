using System.Text.Json.Nodes;
using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>A part of an AsyncAPI document in use: where it is, and what it is once its references are followed.</summary>
internal sealed record UsedPart(ContractPlace Place, JsonNode? Node);

/// <summary>
/// The channels, the operations and the messages an AsyncAPI document uses, whatever its version: the second writes the
/// operations inside the channels (<c>publish</c>, <c>subscribe</c>), the third apart. A shared message counts once.
/// </summary>
internal sealed record DeclaredRoutes(IReadOnlyList<UsedPart> Channels, IReadOnlyList<UsedPart> Operations, IReadOnlyList<UsedPart> Messages)
{
    /// <summary>What the application does on a channel of the second version.</summary>
    private static readonly string[] Ways = ["publish", "subscribe"];

    internal static DeclaredRoutes Of(EventDocument document)
    {
        List<UsedPart> channels = [.. Parts(document, document.Root["channels"])];
        List<UsedPart> operations = document.IsThird ? [.. Parts(document, document.Root["operations"])] : [.. channels.SelectMany(Directions)];
        // Many channels may refer to one: its messages are read once.
        var messages = document.IsThird
            ? Declared(channels).SelectMany(channel => EventDocument.Members(EventDocument.Member(channel.Node, "messages")).Select(message => (message.Value, Place: new ContractPlace(channel.Place.Owner, message.Key))))
            : Declared(operations).SelectMany(operation => MessagesOf(EventDocument.Member(operation.Node, "message")).Select(message => (Value: message, Place: new ContractPlace(operation.Place.Owner, EventDocument.Words(message, "name")))));
        return new DeclaredRoutes(
            channels,
            operations,
            [.. Declared(messages.Select(message => new UsedPart(PlaceOf(message.Value, message.Place), document.References.Target(message.Value))))]);
    }

    /// <summary>These parts, one for each place that declares one; a reference to nothing stays, alone each time.</summary>
    internal static IEnumerable<UsedPart> Declared(IEnumerable<UsedPart> parts) => parts.DistinctBy(part => part.Node ?? new JsonObject(), ReferenceEqualityComparer.Instance);

    private static IEnumerable<UsedPart> Parts(EventDocument document, JsonNode? map) =>
        EventDocument.Members(map).Select(part => new UsedPart(new ContractPlace(part.Key), document.References.Target(part.Value)));

    /// <summary>The operations a channel of the second version holds.</summary>
    private static IEnumerable<UsedPart> Directions(UsedPart channel) =>
        from direction in Ways
        let operation = EventDocument.Member(channel.Node, direction)
        where operation is not null
        select new UsedPart(new ContractPlace(direction + " " + channel.Place.Owner), operation);

    /// <summary>The message of an operation of the second version, or each of those it may be.</summary>
    private static List<JsonNode?> MessagesOf(JsonNode? message) =>
        EventDocument.Member(message, "oneOf") is JsonArray several ? [.. several] : message is null ? [] : [message];

    /// <summary>A shared message is found by its name, one written on the spot by its channel or its operation.</summary>
    private static ContractPlace PlaceOf(JsonNode? message, ContractPlace inline) =>
        EventReferences.Of(message) is null ? inline : new ContractPlace(EventReferences.NameOf(message, inline.Owner));
}
