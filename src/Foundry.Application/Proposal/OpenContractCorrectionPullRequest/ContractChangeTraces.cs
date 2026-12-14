using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Traces in the team space's contract changes journal the pull request a person opened to correct or update a contract
/// file, in their name, with its address (E1.13, PRD §11 Audit). An entry the journal could not keep is logged through the
/// journal's own log, the opening stands.
/// </summary>
internal static class ContractChangeTraces
{
    internal static void Trace(IContractChangeJournal journal, TeamSpaceId teamSpaceId, Reviewer author, ChangedContract changed,
        OpenedPullRequest opened)
    {
        ContractChangeDelivered delivered = new(
            changed,
            new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(opened.Address.ToString()), new DecisionStamp(author, journal.Now())));
        try
        {
            journal.Record(teamSpaceId, delivered);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            journal.NotKept(changed.File.Value, failed.Message);
        }
    }
}
