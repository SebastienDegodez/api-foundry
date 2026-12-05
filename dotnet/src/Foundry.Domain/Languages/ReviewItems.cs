using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Languages;

/// <summary>The review items of a proposal, one per operation: those awaiting a decision and those accepted.</summary>
public sealed class ReviewItems
{
    /// <summary>The reason given when an operation has no review item.</summary>
    public const string NotFound = "review-item-not-found";

    private readonly IReadOnlyList<OperationKey> pending;
    private readonly IReadOnlyList<OperationKey> accepted;

    private ReviewItems(IReadOnlyList<OperationKey> pending, IReadOnlyList<OperationKey> accepted)
    {
        this.pending = pending;
        this.accepted = accepted;
    }

    public int PendingCount => pending.Count;

    /// <summary>One item awaiting a decision for each of these operations.</summary>
    public static ReviewItems AwaitingDecision(IEnumerable<OperationKey> operations) => new([.. operations], []);

    /// <summary>The same items, the one of this operation accepted.</summary>
    public ReviewItems Accept(OperationKey operation) =>
        pending.Contains(operation)
            ? new([.. pending.Where(item => item != operation)], [.. accepted, operation])
            : throw new ArgumentException(NotFound, nameof(operation));
}
