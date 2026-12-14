using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The in-memory store of the catalogue in the scenarios of the catalogue filters: the document the last pass of the
/// projection kept. Once no pass verifies the catalogue any more (Microcks stopped), a write is refused: the document
/// read is the one of the last pass.
/// </summary>
internal sealed class KeptCatalogue : ICatalogueStoreGateway
{
    private InternalCatalogue? kept;
    private bool microcksStopped;

    /// <summary>No pass verifies the catalogue again: the document kept stays the one of the last pass.</summary>
    public void KeepTheLastPass() => microcksStopped = true;

    public void Write(InternalCatalogue catalogue) =>
        kept = microcksStopped ? throw new InvalidOperationException("no pass verifies the catalogue after the last one") : catalogue;

    public InternalCatalogue? Read() => kept;

    public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
    {
        Write(catalogue);
        return Task.CompletedTask;
    }

    public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Read());
}

/// <summary>
/// The clock of the instance in the scenarios of the catalogue filters: set at the pass, then moved to the moment the
/// catalogue is opened.
/// </summary>
internal sealed class InstanceClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = PassClock.Now;

    public override DateTimeOffset GetUtcNow() => Now;
}
