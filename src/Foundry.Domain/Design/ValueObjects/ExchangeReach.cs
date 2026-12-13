using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Which API an observed exchange may reach (E2.4, E2.17): the API its flow is bound to, none when it is unmatched or
/// unnamed, and whether a person imported it from a HAR file, which reaches every API its path matches.
/// </summary>
public sealed record ExchangeReach(ApiIdentity? Api, bool Recorded)
{
    /// <summary>Whether that API may take the exchange: bound to it, or recorded. Any other call waits for its flow to be bound.</summary>
    public bool Reaches(ApiIdentity api) => api.Equals(Api) || Recorded;
}
