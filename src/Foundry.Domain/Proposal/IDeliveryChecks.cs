namespace Foundry.Domain.Proposal;

/// <summary>
/// Gateway of the checks of E1.10, given to <c>approve</c>: « What do the checks find in this candidate? » It
/// answers the candidate's own report (<see cref="DeliveryCandidate.Report"/>). The format checks are an adapter's
/// (infrastructure.checks); the text checks, the domain's.
/// </summary>
/// <remarks>
/// Kept in Domain on purpose: the proposal receives the checks as a parameter of <c>approve</c>, and Domain cannot reference Application, so a port declared there could not be named
/// by an aggregate method.
/// </remarks>
public interface IDeliveryChecks
{
    CheckReport Check(DeliveryCandidate candidate);

    IReadOnlyList<CheckReport> CheckEach(IReadOnlyList<DeliveryCandidate> candidates)
    {
        return [.. candidates.Select(Check)];
    }
}
