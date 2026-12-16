namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Whether a pass of the catalogue projection, holding the projection lock, is the pass of its interval for the instance
/// (FR-101, #618 Q1): in <c>file</c> and <c>sqlite</c> modes every pass is (<see cref="EveryPass"/>); with several replicas
/// in <c>postgresql</c> mode, only the first of each interval (<see cref="PostgresCatalogueProjectionTurns"/>), so that the
/// replicas project once per interval between them instead of once each.
/// </summary>
internal interface ICatalogueProjectionTurns
{
    /// <summary>Every pass is the pass of its interval: one replica writes, or each projects under the folder's lock.</summary>
    static ICatalogueProjectionTurns EveryPass { get; } = new Every();

    /// <summary>Takes the turn of the current interval, and tells whether this pass took it: false when another pass took it already.</summary>
    Task<bool> TakeAsync(CancellationToken cancellationToken);

    private sealed class Every : ICatalogueProjectionTurns
    {
        public Task<bool> TakeAsync(CancellationToken cancellationToken) => Task.FromResult(true);
    }
}
