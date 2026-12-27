using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The API a deletion or a restoration is about (A2.9), as it was then: its name, and who owned it, which tells who may still be told of a
/// private one once Microcks holds it no more (A5.2).
/// </summary>
public sealed record DecidedApi(ApiName Name, ApiOwner Owner)
{
    /// <summary>Whether one of these teams owned it, or nobody did.</summary>
    internal bool WasOfOneOf(IReadOnlyCollection<TeamSpaceId> teams) => Owner.IsCommon() || Owner.FirstTeamAmong(teams) is not null;
}
