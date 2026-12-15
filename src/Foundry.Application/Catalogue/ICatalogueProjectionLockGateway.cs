namespace Foundry.Application.Catalogue;

/// <summary>Port: one replica projects the catalogue at a time (FR-101); a pass that finds the lock held is skipped, never waited for.</summary>
public interface ICatalogueProjectionLockGateway
{
    /// <summary>Runs the pass alone, and tells whether it ran: false when another pass holds the lock.</summary>
    Task<bool> AloneAsync(Func<CancellationToken, Task> pass, CancellationToken cancellationToken);
}
