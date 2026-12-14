using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IContractChangeTrace"/>: holds the contract changes journal, the clock and the log, and hands them to
/// the decision of <see cref="ContractChangeTraces"/>. Owns no rule: it decides nothing.
/// </summary>
internal sealed class ContractChangeTraceWriter : IContractChangeTrace
{
    private readonly IContractChangeJournalGateway journal;
    private readonly IDecisionClock clock;
    private readonly IContractChangeLog log;

    public ContractChangeTraceWriter(IContractChangeJournalGateway journal, IDecisionClock clock)
        : this(journal, clock, new SilentContractChangeLog())
    {
    }

    public ContractChangeTraceWriter(IContractChangeJournalGateway journal, IDecisionClock clock, IContractChangeLog log)
    {
        this.journal = journal;
        this.clock = clock;
        this.log = log;
    }

    public void Trace(TeamSpaceId teamSpaceId, Reviewer author, ChangedContract changed, OpenedPullRequest opened) =>
        ContractChangeTraces.Trace(journal, clock, log, teamSpaceId, author, changed, opened);

    /// <summary>The log of an instance that keeps none.</summary>
    private sealed class SilentContractChangeLog : IContractChangeLog
    {
        public void JournalNotKept(string file, string? failure)
        {
        }
    }
}
