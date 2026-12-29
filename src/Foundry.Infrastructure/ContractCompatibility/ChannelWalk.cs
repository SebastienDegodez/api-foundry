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
    private readonly AccessWalk accesses = new(document);
    private MessageWalk? messages;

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
        where operation is not null
        select Described(
            new DescribedChannel(way.ToUpperInvariant() + " " + channel.Key, way == "subscribe" ? ChannelDirection.Sends : ChannelDirection.Receives, channel.Key),
            declared, operation, () => EventDocument.MessagesOf(operation).Select(message => (message, (string?)null)));

    private IEnumerable<DescribedChannel> OfTheThird() =>
        from written in EventDocument.Members(document.Root["operations"])
        let operation = document.References.Target(written.Value)
        let action = EventDocument.Words(operation, "action")
        let declared = document.References.Target(EventDocument.Member(operation, "channel"))
        select Described(
            new DescribedChannel(action?.ToUpperInvariant() + " " + written.Key, DirectionOf(action), EventDocument.Words(declared, "address")),
            declared, operation, () => MessagesOf(operation, declared));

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

    private DescribedChannel Described(DescribedChannel named, JsonNode? channel, JsonNode? operation, Func<IEnumerable<(JsonNode? Written, string? Place)>> carried)
    {
        try
        {
            var parts = document.WithTraits(operation);
            weight.Parts(1 + parts.Count);
            IReadOnlyList<JsonNode> declared = channel is null ? [] : [channel];
            return named with
            {
                Description = weight.Text(declared, "description", "summary"),
                Purpose = weight.Text(parts, "description", "summary"),
                Parameters = [.. EventDocument.Members(EventDocument.Member(channel, "parameters")).Select(parameter => Messages.Parameter(parameter.Key, parameter.Value))],
                Messages = [.. carried().Select(message => Messages.Message(message.Written, message.Place))],
                Servers = ServersOf(channel),
                Access = accesses.Of(parts),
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
        List<string> named = [.. EventDocument.Elements(EventDocument.Member(channel, "servers")).Select(NameOf).Where(name => name.Length > 0)];
        weight.Parts(named.Count);
        return named.Count == 0 ? null : named;
    }

    private static string NameOf(JsonNode? server) => server is JsonValue text && text.TryGetValue<string>(out var name) ? name : EventReferences.NameOf(server, string.Empty);

    private DescribedServer Server(string name, JsonNode? written)
    {
        var parts = document.WithTraits(written);
        weight.Parts(1);
        var address = ServerLocation.WithPath(document, document.References.Target(written));
        weight.Parts((address?.Length ?? 0) / 50);
        return new DescribedServer(name, address, weight.Text(parts, "protocol"))
        {
            Description = weight.Text(parts, "description", "summary"),
            Access = accesses.Of(parts),
        };
    }
}
