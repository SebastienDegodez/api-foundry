namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// One pass of the catalogue projection at a time for the instance (FR-101): in the folder the replicas share
/// (<see cref="CatalogueProjectionLock"/>), in the process when one replica writes the state, or in the PostgreSQL database
/// every replica shares (<see cref="PostgresCatalogueProjectionLock"/>).
/// </summary>
internal interface ICatalogueProjectionLock
{
    /// <summary>
    /// Runs the pass alone, and tells whether it ran: false when another pass, of this replica or another one, holds the
    /// lock. A pass that finds the lock held is skipped, never waited for; the token cancels the taking of the lock and is
    /// the one the pass runs with.
    /// </summary>
    Task<bool> AloneAsync(Func<CancellationToken, Task> pass, CancellationToken cancellationToken);
}
