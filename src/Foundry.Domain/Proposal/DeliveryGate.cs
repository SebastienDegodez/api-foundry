namespace Foundry.Domain.Proposal;

/// <summary>
/// What decides what may leave Foundry (E1.10, E1.13): the examples of rejected items taken out, the pull request text
/// written by the writer it is given, the checks run. The preview, the published verdict, the approval and a pipeline's
/// export read the same candidate through it, and the approval freezes exactly what the checks read (P-I5). The writer
/// comes from the caller, which knows the team space's language; the rule itself reads the proposal alone.
/// </summary>
public sealed class DeliveryGate(IRejectionFilter rejectionFilter, IDeliveryChecks checks)
{
    /// <summary>What would leave now: the files and the pull request text.</summary>
    public DeliveryCandidate Candidate(Proposal proposal, IPullRequestWriter writer)
    {
        return proposal.DeliveryCandidate(rejectionFilter, writer);
    }

    /// <summary>The report of the checks on what would leave now.</summary>
    public CheckReport Check(Proposal proposal, IPullRequestWriter writer)
    {
        return checks.Check(Candidate(proposal, writer));
    }

    /// <summary>
    /// What a pipeline generation lets out: the content of the candidate, once the checks found no failure in it (P-I5);
    /// nothing is frozen (E1.6).
    /// </summary>
    public DeliveryContent Export(Proposal proposal, IPullRequestWriter writer)
    {
        return Candidate(proposal, writer).CheckedWith(checks);
    }

    /// <summary>Approves: the checks run on what would leave, and exactly that is frozen.</summary>
    public void Approve(Proposal proposal, IPullRequestWriter writer)
    {
        proposal.Approve(rejectionFilter, writer, checks);
    }

    /// <summary>The snapshot a pull request leaves from: approves first, as <see cref="Approve"/> does, only when nobody approved yet (P-I7).</summary>
    public ApprovedSnapshot ApprovedForDelivery(Proposal proposal, IPullRequestWriter writer)
    {
        return proposal.ApprovedForDelivery(rejectionFilter, writer, checks);
    }
}
