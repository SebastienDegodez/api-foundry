using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Traces in the team space's contract changes journal the pull request a person opened to correct or update a contract
/// file, in their name, with its address (E1.13, PRD §11 Audit). An entry the journal could not keep is logged, the
/// opening stands.
/// </summary>
public sealed class ContractChangeTrace
{
    private readonly IContractChangeJournalGateway journal;
    private readonly IDecisionClock clock;
    private readonly IContractChangeLog log;

    public ContractChangeTrace(IContractChangeJournalGateway journal, IDecisionClock clock)
        : this(journal, clock, new NoContractChangeLog())
    {
    }

    /// <summary>A trace that tells <paramref name="log"/> each entry the journal could not keep.</summary>
    public ContractChangeTrace(IContractChangeJournalGateway journal, IDecisionClock clock, IContractChangeLog log)
    {
        this.journal = journal;
        this.clock = clock;
        this.log = log;
    }

    internal void Trace(TeamSpaceId teamSpaceId, Reviewer author, ChangedContract changed, OpenedPullRequest opened)
    {
        ContractChangeDelivered delivered = new(
            changed,
            new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(opened.Address.ToString()), new DecisionStamp(author, clock.Now())));
        try
        {
            journal.Record(teamSpaceId, delivered);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            log.JournalNotKept(changed.File.Value, failed.Message);
        }
    }
}
