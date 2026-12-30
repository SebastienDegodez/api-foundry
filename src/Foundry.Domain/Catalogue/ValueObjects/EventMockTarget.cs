using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Where to listen over one protocol, named as Microcks writes it (<c>KAFKA</c>): the destinations of the messages.</summary>
public sealed record EventMockTarget(string Protocol, ValueList<MockDestination> Destinations)
{
    /// <summary>Whether Microcks sends over this protocol as it is shipped: Kafka and WebSocket. It does not tell whether an instance adds another.</summary>
    public bool Confirmed => Protocol is "KAFKA" or "WS";
}
