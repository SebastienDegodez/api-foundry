using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of Proposal (E1.9, E1.15): the corrected version of an audited contract, read from Contract governance. The async
/// twin is the one an async use case awaits; the synchronous member stays for the callers that are synchronous. Its adapter, <c>GovernedCorrections</c> in Infrastructure, calls the published query
/// of Contract governance and translates its answer into <see cref="ContractCorrectionDraft"/>.
/// </summary>
public interface IContractCorrectionAnswers
{
    /// <summary>Refuses what the audit of the contract refuses (not audited, a secondary source, no longer found, Microcks unavailable).</summary>
    ContractCorrectionDraft Correct(TeamSpaceId teamSpaceId, string contract);

    /// <summary>The async twin of <see cref="Correct"/>: the same draft, the same refusals.</summary>
    ValueTask<ContractCorrectionDraft> CorrectAsync(TeamSpaceId teamSpaceId, string contract, CancellationToken cancellationToken);
}
