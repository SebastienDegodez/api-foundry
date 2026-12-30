using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the operations of an AsyncAPI document, each with its channel, in the order of the contract and by the name Microcks gives
/// it. The second version writes them inside the channels from the side of the client: what it may <c>subscribe</c> to, the API sends. The
/// third writes them apart, from the side of the API. An operation beyond the bounds of the reading is told as such, without content.
/// </summary>
internal sealed class ChannelWalk(EventDocument document, long budget)
{
    private readonly ReadingWeight weight = new();

    /// <summary>The names of the operations, apart: a channel left out keeps its own.</summary>
    private readonly ReadingWeight names = new();
    private AccessWalk? accesses;
    private MessageWalk? messages;

    private AccessWalk Accesses => accesses ??= new AccessWalk(document, weight);

    private MessageWalk Messages => messages ??= new MessageWalk(document, weight, budget);

    internal ContractChannels Channels()
    {
        List<DescribedServer> servers = [.. EventDocument.Members(document.Root["servers"]).Select(server => Server(server.Key, server.Value))];
        return new ContractChannels([.. document.IsThird ? OfTheThird() : OfTheSecond()], servers);
    }

    private IEnumerable<DescribedChannel> OfTheSecond() =>
        from channel in EventDocument.Members(document.Root["channels"])
        let declared = document.References.Target(channel.Value)
        from way in (string[])["subscribe", "publish"]
        let operation = EventDocument.Member(declared, way)
        let unresolved = document.References.IsUnresolved(channel.Value)
        where operation is not null || unresolved
        select Described(
            Named(way.ToUpperInvariant() + " " + channel.Key, way == "subscribe" ? ChannelDirection.Sends : ChannelDirection.Receives, unresolved), channel.Key,
            declared, operation, () => document.MessagesOf(operation).Select(message => (message, (string?)null)));

    private IEnumerable<DescribedChannel> OfTheThird() =>
        from written in EventDocument.Members(document.Root["operations"])
        let operation = document.References.Target(written.Value)
        let action = EventDocument.Words(operation, "action")
        let channel = EventDocument.Member(operation, "channel")
        let declared = document.References.Target(channel)
        select Described(
            Named(action?.ToUpperInvariant() + " " + written.Key, DirectionOf(action), document.References.IsUnresolved(channel)), EventDocument.Words(declared, "address"),
            declared, operation, () => MessagesOf(operation, declared));

    private DescribedChannel Named(string operation, ChannelDirection direction, bool unresolved) =>
        new(names.Kept(operation), direction, null) { Unresolved = unresolved };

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

    private DescribedChannel Described(DescribedChannel named, string? address, JsonNode? channel, JsonNode? operation, Func<IEnumerable<(JsonNode? Written, string? Place)>> carried)
    {
        try
        {
            var parts = document.WithTraits(operation);
            weight.Parts(1 + parts.Count);
            IReadOnlyList<JsonNode> declared = channel is null ? [] : [channel];
            return named with
            {
                Address = weight.Kept(address),
                Description = weight.Text(declared, "description", "summary"),
                Purpose = weight.Text(parts, "description", "summary"),
                Parameters = [.. EventDocument.Members(EventDocument.Member(channel, "parameters")).Select(parameter => Messages.Parameter(parameter.Key, parameter.Value))],
                Messages = [.. carried().Select(message => Messages.Message(message.Written, message.Place))],
                Servers = named.Unresolved ? [] : ServersOf(channel),
                Access = Accesses.Of(parts),
            };
        }
        catch (ContractNotReadableException)
        {
            return named with { Readable = false };
        }
    }

    /// <summary>The names of the servers of a channel, which the third version refers to; none when it is on all of them.</summary>
    private List<string>? ServersOf(JsonNode? channel)
    {
        List<string> named = [.. EventDocument.Elements(EventDocument.Member(channel, "servers")).Select(NameOf).Where(name => name.Length > 0).Select(name => weight.Kept(name))];
        weight.Parts(named.Count);
        return named.Count == 0 ? null : named;
    }

    private static string NameOf(JsonNode? server) => server is JsonValue text && text.TryGetValue<string>(out var name) ? name : EventReferences.NameOf(server, EventReferences.Of(server) ?? string.Empty);

    private DescribedServer Server(string name, JsonNode? written)
    {
        var parts = document.WithTraits(written);
        weight.Parts(1);
        return new DescribedServer(weight.Kept(name), weight.Kept(ServerLocation.WithPath(document, document.References.Target(written))), weight.Text(parts, "protocol"))
        {
            Unresolved = document.References.IsUnresolved(written),
            Description = weight.Text(parts, "description", "summary"),
            Access = Accesses.Of(parts),
        };
    }
}
