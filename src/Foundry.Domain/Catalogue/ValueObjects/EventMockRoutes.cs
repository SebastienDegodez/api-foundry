using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Where the messages of an operation go: the protocols its contract names, as Microcks writes them (<c>KAFKA</c>), and the channels its examples are sent on (<c>orders/created</c>).</summary>
public sealed record EventMockRoutes(ValueList<string> Protocols, ValueList<string> Channels)
{
    /// <summary>The destinations of the messages of this API, one target per protocol Foundry knows, in their order, each destination once.</summary>
    public ValueList<EventMockTarget> Of(ApiIdentity api) =>
        Protocols.Select(protocol => new EventMockTarget(protocol, DestinationsOver(protocol, api))).Where(target => target.Destinations.Count > 0).ToValueList();

    /// <summary>Whether Microcks sends a message of this API anywhere, else why not.</summary>
    internal EventMockStanding StandingOf(ApiIdentity api)
    {
        if (Channels.Count == 0)
        {
            return EventMockStanding.NoExample;
        }

        return Of(api) switch
        {
            { Count: 0 } => EventMockStanding.NoProtocol,
            var targets when targets.Any(target => target.Confirmed) => EventMockStanding.Sent,
            _ => EventMockStanding.Unconfirmed,
        };
    }

    private ValueList<MockDestination> DestinationsOver(string protocol, ApiIdentity api) =>
        Channels.Select(channel => MockDestination.Of(protocol, api, channel)).OfType<MockDestination>().Distinct().ToValueList();
}
