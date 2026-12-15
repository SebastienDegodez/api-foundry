using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Domain event: a person opened the pull request that corrects or updates a contract file. It carries the pull
/// request's address, its author and time, and is the audit record the contract changes journal keeps (E1.13, PRD
/// §11 Audit). Unlike a decision, it is about no proposal item. <see cref="Opening"/> is the identifier the person opened
/// it by and the branch it was opened from; an entry journaled before it was kept has none.
/// </summary>
public sealed record ContractChangeDelivered
{
    private readonly Audit audit;

    public ContractChangeDelivered(ChangedContract changed, DeliveredBy delivered, OpenedBy? opening = null)
    {
        audit = new Audit(changed, delivered);
        Opening = opening;
    }

    /// <summary>The contract file the pull request changes, and how.</summary>
    public ChangedContract Changed => audit.Changed;

    /// <summary>Where and when the change was delivered.</summary>
    public DeliveredBy Delivered => audit.Delivered;

    /// <summary>The identifier the pull request was opened by, and its branch; none on an entry kept before them.</summary>
    public OpenedBy? Opening { get; init; }

    /// <summary>Whether that delivery is the opening of that change, by that identifier.</summary>
    public bool Opens(ContractChange change, string subject, string previewed) =>
        Changed.Change == change && Opening is { } opening && opening.Subject == subject && opening.Previewed == previewed;

    /// <summary>Where and when the change was delivered.</summary>
    public sealed record DeliveredBy(PullRequestAddress Address, DecisionStamp Stamp);

    /// <summary>
    /// The identifier the person opened the pull request by: what she changed (a contract key, an API) and the digest of
    /// the text her preview showed; and the branch the pull request was opened from.
    /// </summary>
    public sealed record OpenedBy
    {
        private readonly Identifier identifier;

        public OpenedBy(string subject, string previewed, BranchName branch)
        {
            identifier = new Identifier(subject, previewed);
            Branch = branch;
        }

        /// <summary>What the person changed: a contract key, an API.</summary>
        public string Subject => identifier.Subject;

        /// <summary>The digest of the text her preview showed.</summary>
        public string Previewed => identifier.Previewed;

        /// <summary>The branch the pull request was opened from.</summary>
        public BranchName Branch { get; }

        private sealed record Identifier(string Subject, string Previewed);
    }

    private sealed record Audit(ChangedContract Changed, DeliveredBy Delivered);
}
