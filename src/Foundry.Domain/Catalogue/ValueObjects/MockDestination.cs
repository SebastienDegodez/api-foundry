using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// Where Microcks sends the messages of a channel of an Events API (FR-105), as its senders name it: the name of the API without space nor
/// dash, its version and the channel, joined by a dash (« ordersevents-1.0.0-orders-created »), each protocol with the signs it takes; over
/// WebSocket, the path of an address (« /api/ws/orders-events/1.0.0/orders/created »).
/// </summary>
public sealed record MockDestination
{
    private MockDestination(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The destination of this channel over this protocol, as Microcks writes it (<c>KAFKA</c>); none for a protocol Foundry does not know.</summary>
    public static MockDestination? Of(string protocol, ApiIdentity api, string channel)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(channel);
        return protocol switch
        {
            "KAFKA" or "GOOGLEPUBSUB" => new(Joined("-", api, Version(api), Flat(channel))),
            "SQS" or "SNS" => new(Joined("-", api, Without(".", Version(api)), Flat(channel))),
            "MQTT" or "AMQP" or "NATS" => new(Joined("-", api, Version(api), channel)),
            "IBMMQ" => new(Joined("_", api, Version(api), channel)),
            "WS" => new("/api/ws/" + Plus(api.Name.Value) + "/" + Plus(api.Version.Value) + "/" + channel),
            _ => null,
        };
    }

    private static string Joined(string sign, ApiIdentity api, string version, string channel) =>
        Without("-", Without(" ", api.Name.Value)) + sign + version + sign + channel;

    private static string Version(ApiIdentity api) => Without(" ", api.Version.Value);

    private static string Flat(string channel) => channel.Replace('/', '-');

    private static string Plus(string text) => text.Replace(' ', '+');

    private static string Without(string sign, string text) => text.Replace(sign, string.Empty, StringComparison.Ordinal);
}
