using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the operations of an AsyncAPI document (<see cref="EventOperations"/>), each with its channel.
/// An operation beyond the bounds of the reading is told as such, without content.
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
        return new ContractChannels([.. new EventOperations(document).All().Select(Described)], servers);
    }

    private DescribedChannel Described(EventOperation written)
    {
        var named = new DescribedChannel(names.Kept(written.Name), written.Direction, null) { Unresolved = written.Unresolved };
        var (channel, operation) = (written.Channel, written.Operation);
        try
        {
            var parts = document.WithTraits(operation);
            weight.Parts(1 + parts.Count);
            IReadOnlyList<JsonNode> declared = channel is null ? [] : [channel];
            return named with
            {
                Address = weight.Kept(written.Address),
                Description = weight.Text(declared, "description", "summary"),
                Purpose = weight.Text(parts, "description", "summary"),
                Parameters = [.. EventDocument.Members(EventDocument.Member(channel, "parameters")).Select(parameter => Messages.Parameter(parameter.Key, parameter.Value))],
                Messages = [.. written.Messages().Select(message => Messages.Message(message.Written, message.Place))],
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
