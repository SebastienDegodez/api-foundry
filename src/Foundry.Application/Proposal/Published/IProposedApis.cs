namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published query interface of Proposal and decision's proposed contracts (EP-001-S15, FR-107, NFR-02): the contracts proposed
/// from traffic in every team space, as plain records, never the reason of a decision nor who decided. Implemented by ProposedApiList
/// of Proposal and decision, for the catalogue's <c>IProposedApisGateway</c>.
/// </summary>
public interface IProposedApis
{
    /// <summary>Every contract proposed from traffic, team space by team space in a stable order.</summary>
    ValueTask<IReadOnlyList<ProposedApi>> ProposedAsync(CancellationToken cancellationToken);
}
