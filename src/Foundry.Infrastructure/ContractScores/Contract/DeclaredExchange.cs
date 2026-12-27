using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>How the messages of an AsyncAPI document travel: its channels, its operations, its servers, and what it gives beside them.</summary>
internal static partial class DeclaredExchange
{
    /// <summary>The protocols that are always encrypted: their name says so, or their provider accepts nothing else.</summary>
    private static readonly HashSet<string> Encrypted = new(StringComparer.OrdinalIgnoreCase)
    {
        "kafka-secure", "amqps", "mqtts", "secure-mqtt", "wss", "https", "stomps", "ibmmq-secure", "googlepubsub", "sns", "sqs", "anypointmq",
    };

    /// <summary>Those that have an encrypted twin, and are not it. Any other protocol does not say.</summary>
    private static readonly HashSet<string> Clear = new(StringComparer.OrdinalIgnoreCase) { "kafka", "amqp", "amqp1", "mqtt", "mqtt5", "ws", "http", "stomp" };

    /// <summary>The characters of an address, and of the value of a variable of it, that are read: a longer one leads nowhere.</summary>
    private const int LongestAddress = 2048;

    private static readonly string[] Local = ["localhost", "127.0.0.1", "[::1]"];

    internal static EventExchange Of(EventDocument document, DeclaredRoutes routes)
    {
        var access = new ToldOnce<JsonArray, bool>(required => NamesDeclared(document, required));
        var explained = new ToldOnce<JsonNode, bool>(operation => IsExplained(document, operation));
        var covered = routes.Operations.Count > 0 && DeclaredRoutes.Declared(routes.Operations).All(operation => TellsAccess(document, operation.Node, access));
        var traits = new ToldOnce<JsonNode, IReadOnlySet<ServerTrait>>(server => Traits(document, server, covered, access).ToHashSet());
        List<UsedPart> servers = [.. EventDocument.Members(document.Root["servers"]).Select(server => new UsedPart(new ContractPlace(server.Key), document.References.Target(server.Value)))];
        return new EventExchange(
            new EventRoutes(
                [.. routes.Channels.Select(channel => new EventPart(channel.Place, EventDocument.Words(channel.Node, "description") is not null))],
                [.. routes.Operations.Select(operation => new EventPart(operation.Place, operation.Node is { } declared && explained.Of(declared)))]),
            new EventBrokers(
                [.. servers.Select(server => new EventServer(server.Place, traits.Of(server.Node ?? new JsonObject())))],
                Extras(document, routes, servers).ToHashSet()));
    }

    /// <summary>Whether an operation tells why it is, and whether it sends or receives: the second version says it by its place.</summary>
    private static bool IsExplained(EventDocument document, JsonNode? operation) =>
        (!document.IsThird || EventDocument.Words(operation, "action") is "send" or "receive")
        && document.WithTraits(operation).Any(part => EventDocument.Words(part, "summary") is not null || EventDocument.Words(part, "description") is not null);

    private static IEnumerable<ServerTrait> Traits(EventDocument document, JsonNode? server, bool covered, ToldOnce<JsonArray, bool> access)
    {
        var protocol = EventDocument.Words(server, "protocol");
        var address = Address(document, server);
        if (protocol is not null && address is not null && !address.Contains('{', StringComparison.Ordinal))
        {
            yield return ServerTrait.Complete;
        }

        if (covered || TellsAccess(document, server, access))
        {
            yield return ServerTrait.Access;
        }

        if (Protection(protocol, address) is { } protection)
        {
            yield return protection;
        }
    }

    /// <summary>The address of a server, each variable replaced by its default value; one without default stays, in braces.</summary>
    private static string? Address(EventDocument document, JsonNode? server) => (EventDocument.Words(server, "host") ?? EventDocument.Words(server, "url")) is { Length: <= LongestAddress } written
        ? Variable().Replace(written, variable => EventDocument.Words(document.References.Target(EventDocument.Member(EventDocument.Member(server, "variables"), variable.Groups[1].Value)), "default") is { Length: <= LongestAddress } value ? value : variable.Value)
        : null;

    /// <summary>What the protocol, else the scheme of the address, says of the encryption; a server on the machine of the caller crosses no network.</summary>
    private static ServerTrait? Protection(string? protocol, string? address)
    {
        var parts = address?.Split("://", 2) ?? [];
        var scheme = parts.Length == 2 ? parts[0] : string.Empty;
        var host = parts.Length == 0 ? string.Empty : parts[^1];
        return Encrypted.Contains(protocol ?? string.Empty) || Encrypted.Contains(scheme) || Array.Exists(Local, local => IsOn(host, local)) ? ServerTrait.Encrypted
            : Clear.Contains(protocol ?? string.Empty) || Clear.Contains(scheme) ? ServerTrait.Clear
            : null;
    }

    private static bool IsOn(string address, string host) =>
        address.StartsWith(host, StringComparison.OrdinalIgnoreCase) && (address.Length == host.Length || address[host.Length] is ':' or '/');

    /// <summary>
    /// Whether a server or an operation says how to authenticate: each way it names is declared. An empty list says that nothing
    /// is asked; a part that writes nothing tells nothing. The second version names the schemes, the third writes or refers to them.
    /// </summary>
    private static bool TellsAccess(EventDocument document, JsonNode? part, ToldOnce<JsonArray, bool> access) =>
        document.WithTraits(part).Select(one => EventDocument.Member(one, "security")).OfType<JsonArray>().FirstOrDefault() is { } required && access.Of(required);

    private static bool NamesDeclared(EventDocument document, JsonArray required) =>
        required.All(way => document.IsThird
            ? EventDocument.Words(document.References.Target(way), "type") is not null
            : way is JsonObject && EventDocument.Members(way).All(scheme => document.References.Target(EventDocument.Member(EventDocument.Member(document.Root["components"], "securitySchemes"), scheme.Key)) is not null));

    private static IEnumerable<EventExtra> Extras(EventDocument document, DeclaredRoutes routes, IEnumerable<UsedPart> servers)
    {
        var info = document.Root["info"];
        var settings = new ToldOnce<JsonNode, bool>(SetSomething);
        var contact = EventDocument.Member(info, "contact");
        (EventExtra Extra, bool Given)[] extras =
        [
            (EventExtra.ThirdVersion, document.IsThird),
            (EventExtra.Settings, DeclaredRoutes.Declared(servers.Concat(routes.Channels).Concat(routes.Operations).Concat(routes.Messages)).Any(part => HasSettings(document, part.Node, settings))),
            (EventExtra.Contact, EventDocument.Words(contact, "email") is not null || EventDocument.Words(contact, "url") is not null),
            (EventExtra.Licence, EventDocument.Words(EventDocument.Member(info, "license"), "name") is not null || EventDocument.Words(info, "termsOfService") is not null),
        ];
        return extras.Where(extra => extra.Given).Select(extra => extra.Extra);
    }

    /// <summary>Whether a part, or one of its traits, sets something for its protocol (<c>bindings.kafka.key</c>).</summary>
    private static bool HasSettings(EventDocument document, JsonNode? part, ToldOnce<JsonNode, bool> settings) =>
        document.WithTraits(part).Select(one => document.References.Target(EventDocument.Member(one, "bindings"))).OfType<JsonNode>().Any(settings.Of);

    private static bool SetSomething(JsonNode bindings) =>
        EventDocument.Members(bindings).Any(protocol => EventDocument.Members(protocol.Value).Any(setting => setting.Key != "bindingVersion"));

    [GeneratedRegex(@"\{([^{}]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex Variable();
}
