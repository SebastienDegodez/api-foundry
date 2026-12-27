using Foundry.Infrastructure.Catalogue;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The passes that do the scorings, one at a time across the replicas: under a lock of their own, by the means of the projection of the
/// catalogue (<see cref="ICatalogueProjectionLock"/>). A replica that is not the one passes its turn, and its next pass tries again.
/// </summary>
internal sealed class ScoringPasses(ICatalogueProjectionLock projection)
{
    /// <summary>The file of the lock in the folder the replicas share.</summary>
    internal const string LockFile = "scorings.lock";

    internal Task AloneAsync(Func<CancellationToken, Task> pass, CancellationToken cancellationToken) => projection.AloneAsync(pass, cancellationToken);
}
