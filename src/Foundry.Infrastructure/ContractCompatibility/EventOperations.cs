using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The operations of an AsyncAPI document, each with its channel, in the order of the contract and by the name Microcks gives it. The
/// second version writes them inside the channels from the side of the client: what it may <c>subscribe</c> to, the API sends. The third
/// writes them apart, from the side of the API.
/// </summary>
internal sealed class EventOperations(EventDocument document)
{
    internal IEnumerable<EventOperation> All() => document.IsThird ? OfTheThird() : OfTheSecond();

    /// <summary>The channels no operation is written for: nothing says whether the API sends or receives there.</summary>
    internal IEnumerable<string> ChannelsWithoutOperation()
    {
        var used = All().Where(operation => operation.Channel is not null).Select(operation => operation.Channel!).ToHashSet<object>(ReferenceEqualityComparer.Instance);
        return EventDocument.Members(document.Root["channels"])
            .Where(channel => document.References.Target(channel.Value) is { } declared && !used.Contains(declared))
            .Select(channel => EventDocument.Words(document.References.Target(channel.Value), "address") ?? channel.Key);
    }

    private IEnumerable<EventOperation> OfTheSecond() =>
        from channel in EventDocument.Members(document.Root["channels"])
        let declared = document.References.Target(channel.Value)
        from way in (string[])["subscribe", "publish"]
        let operation = EventDocument.Member(declared, way)
        let unresolved = document.References.IsUnresolved(channel.Value)
        where operation is not null || unresolved
        select new EventOperation(way.ToUpperInvariant() + " " + channel.Key, way == "subscribe" ? ChannelDirection.Sends : ChannelDirection.Receives, channel.Key)
        {
            Channel = declared,
            Operation = operation,
            Unresolved = unresolved,
            Messages = () => document.MessagesOf(operation).Select(message => (message, (string?)null)),
        };

    private IEnumerable<EventOperation> OfTheThird() =>
        from written in EventDocument.Members(document.Root["operations"])
        let operation = document.References.Target(written.Value)
        let action = EventDocument.Words(operation, "action")
        let channel = EventDocument.Member(operation, "channel")
        let declared = document.References.Target(channel)
        select new EventOperation(action?.ToUpperInvariant() + " " + written.Key, DirectionOf(action), EventDocument.Words(declared, "address"))
        {
            ChannelName = EventReferences.NameOf(channel, written.Key),
            Channel = declared,
            Operation = operation,
            Unresolved = document.References.IsUnresolved(channel),
            Messages = () => MessagesOf(operation, declared),
        };

    private static ChannelDirection DirectionOf(string? action) => action switch
    {
        "send" => ChannelDirection.Sends,
        "receive" => ChannelDirection.Receives,
        _ => ChannelDirection.Unsaid,
    };

    /// <summary>The messages an operation of the third version names among those of its channel, or all of these when it names none.</summary>
    private static IEnumerable<(JsonNode? Written, string? Place)> MessagesOf(JsonNode? operation, JsonNode? channel) =>
        EventDocument.Member(operation, "messages") is JsonArray named
            ? named.Select(message => (message, (string?)null))
            : EventDocument.Members(EventDocument.Member(channel, "messages")).Select(message => (message.Value, (string?)message.Key));
}

/// <summary>One operation of an AsyncAPI document: its name in Microcks, its direction, and the address of its channel when the contract gives one.</summary>
internal sealed record EventOperation(string Name, ChannelDirection Direction, string? Address)
{
    /// <summary>The name the contract gives its channel, which stands for an address it does not give.</summary>
    internal string ChannelName { get; init; } = string.Empty;

    internal JsonNode? Channel { get; init; }

    internal JsonNode? Operation { get; init; }

    /// <summary>Whether its channel is in another document, or nowhere.</summary>
    internal bool Unresolved { get; init; }

    /// <summary>Whether the contract says its direction: not when it stands for one a channel of another document may have.</summary>
    internal bool IsSaid => Direction is not ChannelDirection.Unsaid && !(Unresolved && Operation is null);

    /// <summary>The messages it carries, each as written, with the name of its place when that names it.</summary>
    internal required Func<IEnumerable<(JsonNode? Written, string? Place)>> Messages { get; init; }
}
