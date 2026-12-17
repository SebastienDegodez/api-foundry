namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Whether a pass of the catalogue projection, holding the projection lock, is the pass of its interval for the instance
/// (FR-101, #618 Q1): in <c>file</c> and <c>sqlite</c> modes every pass is (<see cref="EveryPassRuns"/>); with several replicas
/// in <c>postgresql</c> mode, only the first of each interval (<see cref="PostgresCatalogueProjectionSlots"/>), so that the
/// replicas project once per interval between them instead of once each.
/// </summary>
internal interface ICatalogueProjectionSlots
{
    /// <summary>Every pass runs: one replica writes, or each projects under the folder's lock.</summary>
    static ICatalogueProjectionSlots EveryPassRuns { get; } = new NoIntervalLimit();

    /// <summary>Claims the slot of the current interval, and tells whether this pass claimed it: false when another pass claimed it already.</summary>
    Task<bool> TryClaimAsync(CancellationToken cancellationToken);

    private sealed class NoIntervalLimit : ICatalogueProjectionSlots
    {
        public Task<bool> TryClaimAsync(CancellationToken cancellationToken) => Task.FromResult(true);
    }
}
