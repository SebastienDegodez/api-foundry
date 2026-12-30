using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The mock of an operation of an Events API (FR-105): when Microcks sends its messages, and where. An address is given only for messages
/// it does send.
/// </summary>
public sealed record EventMock(EventMockPace Pace, EventMockRoutes Routes)
{
    /// <summary>Whether this sender sends the messages of this API, else why not.</summary>
    public EventMockStanding StandingWith(EventMockSender sender, ApiIdentity api)
    {
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(api);
        var kept = Pace.With(sender);
        return kept == EventMockStanding.Sent ? Routes.StandingOf(api) : kept;
    }
}
