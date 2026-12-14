using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the checks of E1.10 for a use case that awaits them. The domain keeps its synchronous
/// <see cref="IDeliveryChecks"/>, which an aggregate takes as a parameter and which Domain cannot make async; this is
/// its twin, with a <see cref="CancellationToken"/> last. A check that only computes answers at once, as the default does;
/// one that reads something awaits it.
/// </summary>
public interface IAsyncDeliveryChecks : IDeliveryChecks
{
    /// <summary>The async twin of <see cref="IDeliveryChecks.Check"/>: the same report, for a caller that awaits.</summary>
    ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Check(candidate));
    }

    /// <summary>The async twin of <see cref="IDeliveryChecks.CheckEach"/>: each candidate checked, in order.</summary>
    ValueTask<IReadOnlyList<CheckReport>> CheckEachAsync(IReadOnlyList<DeliveryCandidate> candidates, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(CheckEach(candidates));
    }
}
