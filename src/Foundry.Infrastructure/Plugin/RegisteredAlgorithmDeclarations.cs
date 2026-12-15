using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Plugin;

/// <summary>
/// The algorithms Foundry declares, in discovery order, each with the full name of its type as source. A Native AOT binary
/// has no type scan, so the core's two algorithms are declared here, first, and the host that composes Foundry adds a
/// company's own by registering them, in the order it registers them, after the core's.
/// </summary>
internal sealed class RegisteredAlgorithmDeclarations : IAlgorithmDeclarationsGateway
{
    private readonly IReadOnlyList<DeclaredAlgorithm> declared;

    /// <summary>The declarations of Foundry's own core.</summary>
    public RegisteredAlgorithmDeclarations()
        : this([])
    {
    }

    /// <summary>The declarations of the core, then the plugins the host registers.</summary>
    public RegisteredAlgorithmDeclarations(IEnumerable<IDesignAlgorithm> plugins)
    {
        declared =
        [
            Declared(new BoundaryValuesV1()),
            Declared(new EquivalencePartitionsV1()),
            .. plugins.Select(Declared),
        ];
    }

    public IReadOnlyList<DeclaredAlgorithm> Declared() => declared;

    private static DeclaredAlgorithm Declared(IDesignAlgorithm algorithm) =>
        new(algorithm, new AlgorithmSource(algorithm.GetType().FullName ?? algorithm.GetType().Name));

    /// <summary>The async twin of <see cref="Declared"/>: the same declarations, held in memory.</summary>
    public ValueTask<IReadOnlyList<DeclaredAlgorithm>> DeclaredAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Declared());
}
