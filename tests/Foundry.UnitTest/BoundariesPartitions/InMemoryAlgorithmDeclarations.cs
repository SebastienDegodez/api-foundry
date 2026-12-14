using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.BoundariesPartitions;

/// <summary>
/// Double of the algorithm declarations: the algorithms the core declares, as Foundry finds them at start-up, or the ones a
/// scenario states. The infrastructure adapter that does it in production is proven by its own integration test.
/// </summary>
internal sealed class InMemoryAlgorithmDeclarations(IReadOnlyList<DeclaredAlgorithm> declared) : IAlgorithmDeclarationsGateway
{

    public ValueTask<IReadOnlyList<DeclaredAlgorithm>> DeclaredAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Declared());
    /// <summary>The algorithms the core declares, each from its own type.</summary>
    internal static InMemoryAlgorithmDeclarations OfTheCore() =>
        new(
        [
            new DeclaredAlgorithm(new BoundaryValuesV1(), new AlgorithmSource(typeof(BoundaryValuesV1).FullName!)),
            new DeclaredAlgorithm(new EquivalencePartitionsV1(), new AlgorithmSource(typeof(EquivalencePartitionsV1).FullName!)),
        ]);

    public IReadOnlyList<DeclaredAlgorithm> Declared() => declared;
}
