namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The passes that write the mocks of the partners and propose them to the sandbox repository (FR-604), one at a time across the
/// replicas: under a lock of their own, by the means of the projection of the catalogue (<see cref="ICatalogueProjectionLock"/>),
/// so that a long pass of the catalogue never delays a closing; and, in <c>postgresql</c> mode, one per interval between them
/// (<see cref="ICatalogueProjectionSlots"/>). A replica that is not the one passes its turn, and its next pass tries again.
/// </summary>
internal sealed class PartnerMockPasses(ICatalogueProjectionLock projection, ICatalogueProjectionSlots slots)
{
    /// <summary>The file of the lock in the folder the replicas share.</summary>
    internal const string LockFile = "partner-mocks.lock";

    /// <summary>The row of <c>catalogue_passes</c> of these passes.</summary>
    internal const int Slot = 2;

    internal Task AloneAsync(Func<CancellationToken, Task> pass, CancellationToken cancellationToken) => projection.AloneAsync(async token =>
    {
        if (await slots.TryClaimAsync(token))
        {
            await pass(token);
        }
    }, cancellationToken);
}
