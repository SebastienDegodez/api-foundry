using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Traces in the team space's contract changes journal the pull request a person opened to correct or update a contract
/// file, in their name, with its address, the identifier she opened it by and its branch, so that the opening is read
/// back by that identifier (E1.13, PRD §11 Audit). An entry the journal could not keep is logged through the
/// journal's own log, the opening stands.
/// </summary>
internal static class ContractChangeTraces
{
    /// <summary>
    /// Keeps the delivery through <paramref name="record"/> (the journal of the team space, awaited by the use case) and tells
    /// <paramref name="notKept"/> what it could not keep; the functions are the journal's own, so no port is held here.
    /// </summary>
    internal static async Task TraceAsync(Func<ContractChangeDelivered, ValueTask> record, Action<string, string?> notKept, DateTimeOffset now,
        Reviewer author, ChangedContract changed, OpenedPullRequest opened, ContractChangeDelivered.OpenedBy opening)
    {
        ContractChangeDelivered delivered = new(
            changed,
            new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(opened.Address.ToString()), new DecisionStamp(author, now)),
            opening);
        try
        {
            await record(delivered);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            notKept(changed.File.Value, failed.Message);
        }
    }
}
