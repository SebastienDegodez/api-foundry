using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the journal of the openings of the APIs to partner companies (FR-601), as the projection and the page of an API read it.</summary>
public interface IKeptPartnerDecisionsGateway
{
    /// <summary>Every decision, in the order it was traced; none before the first one.</summary>
    Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken);
}
