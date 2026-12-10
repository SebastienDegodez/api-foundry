namespace Foundry.Domain.Proposal;

/// <summary>
/// When a contract was proposed and, once a person decided on it, the ruling: who, what and when (FR-107, E1.13). A
/// decision is final: a decided contract refuses another one.
/// </summary>
public sealed record ReviewTimeline(DateTimeOffset ProposedAt, Ruling? Ruling)
{
    public static ReviewTimeline ProposedOn(DateTimeOffset proposedAt)
    {
        return new ReviewTimeline(proposedAt, null);
    }

    internal ReviewTimeline Decided(Ruling ruling)
    {
        if (Ruling is not null)
        {
            throw new ProposedContractAlreadyDecidedException();
        }

        return this with { Ruling = ruling };
    }
}
