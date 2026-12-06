using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull requests each team space opened to correct or update a contract, an append-only log (E1.13, PRD §11 Audit).
/// Additions only: a reader ignores what it does not know. Port of the Java <c>ContractChangeJournal</c>.
/// </summary>
public interface IContractChangeJournalGateway
{
    /// <summary>Keeps this delivery in the team space's journal.</summary>
    void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered);

    /// <summary>The deliveries the team space's journal holds, in the order they were kept.</summary>
    IReadOnlyList<ContractChangeDelivered> Deliveries(TeamSpaceId teamSpaceId);
}
