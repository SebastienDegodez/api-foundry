namespace Foundry.Domain.Proposal;

/// <summary>
/// Gateway of the checks of E1.10, given to <c>approve</c>: « What do the checks find in this candidate? » It
/// answers the candidate's own report (<see cref="DeliveryCandidatereport"/>). The format checks are an adapter's
/// (infrastructure.checks); the text checks, the domain's.
/// </summary>
public interface IDeliveryChecks
{
    CheckReport Check(DeliveryCandidate candidate);

    IReadOnlyList<CheckReport> CheckEach(IReadOnlyList<DeliveryCandidate> candidates)
    {
        return [.. candidates.Select(Check)];
    }
}
