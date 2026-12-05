namespace Foundry.Domain.Proposal;

/// <summary>
/// Domain event: a person opened the pull request that corrects or updates a contract file. It carries the pull
/// request's address, its author and time, and is the audit record the contract changes journal keeps (E1.13, PRD
/// §11 Audit). Unlike a decision, it is about no proposal item.
/// </summary>
public sealed record ContractChangeDelivered(ChangedContract Changed, ContractChangeDelivered.DeliveredBy Delivered)
{
    /// <summary>Where and when the change was delivered.</summary>
    public sealed record DeliveredBy(PullRequestAddress Address, DecisionStamp Stamp);
}
