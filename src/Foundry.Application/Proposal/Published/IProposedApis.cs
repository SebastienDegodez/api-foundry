namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published query interface of Proposal and decision's proposed contracts (EP-001-S15, FR-107, NFR-02): the contracts proposed
/// from traffic in every team space, as plain records, never the reason of a decision nor who decided. Synchronous while the
/// downstream port it serves is (the catalogue's <c>IProposedApisGateway</c>). Implemented by ProposedApiList of Proposal and decision.
/// </summary>
public interface IProposedApis
{
    /// <summary>Every contract proposed from traffic, team space by team space in a stable order.</summary>
    IReadOnlyList<ProposedApiViewModel> Proposed();
}
