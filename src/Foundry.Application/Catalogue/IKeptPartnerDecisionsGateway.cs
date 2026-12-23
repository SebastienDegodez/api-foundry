using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the journal of what the owner teams decided for the partner companies, the openings of their APIs (FR-601) and the
/// masks of what the partners do not see of them (FR-602), as the projection and the page of an API read it.
/// </summary>
public interface IKeptPartnerDecisionsGateway
{
    /// <summary>Every opening and closing, in the order it was traced; none before the first one.</summary>
    Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Every masking and lifting, in the order it was traced; none before the first one.</summary>
    Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken);
}
