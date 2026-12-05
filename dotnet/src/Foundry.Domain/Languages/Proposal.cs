using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Languages;

/// <summary>
/// The proposal of the examples of a contract: the files it would deliver and one review item per operation (E1.8).
/// The slice of the Proposal aggregate the <c>languages</c> feature needs; the rest comes with the proposal feature.
/// </summary>
public sealed class Proposal
{
    private ReviewItems items;

    private Proposal(IReadOnlyList<ProposedFile> files, ReviewItems items)
    {
        Files = files;
        this.items = items;
    }

    public IReadOnlyList<ProposedFile> Files { get; }

    /// <summary>A proposal of these files, every operation awaiting a decision.</summary>
    public static Proposal Submit(IEnumerable<ProposedFile> files, IEnumerable<OperationKey> operations) =>
        new([.. files], ReviewItems.AwaitingDecision(operations));

    /// <summary>The example of this operation is accepted.</summary>
    public void Accept(OperationKey operation) => items = items.Accept(operation);

    /// <summary>Approves the proposal, refused with <see cref="ApprovalRefusedException"/> while an item awaits a decision (P-I1).</summary>
    public void Approve()
    {
        if (items.PendingCount > 0)
        {
            throw new ApprovalRefusedException(items.PendingCount);
        }
    }
}
