using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Plugin;

/// <summary>
/// The algorithms Foundry declares, in discovery order, each with its provider's type name as source. Java's
/// <c>ServiceLoaderAlgorithmDeclarations</c> read <c>META-INF/services</c> of the class path
/// (<c>BoundaryValuesV1</c> then <c>EquivalencePartitionsV1</c> for the core); a Native AOT binary has no reflection to
/// discover types and no class path to scan, so the core's two algorithms are declared statically, in the same order and
/// with the same kind of source (the full name of the provider type: <c>Foundry.Domain.Design.BoundaryValuesV1</c> where Java
/// wrote <c>io.github.qa.foundry.domain.design.BoundaryValuesV1</c>), and the host that composes Foundry adds a company's own
/// algorithms by registering them (in the order it registers them, after the core's), as Java's plugins were found after it.
/// </summary>
public sealed class RegisteredAlgorithmDeclarations : IAlgorithmDeclarationsGateway
{
    private readonly IReadOnlyList<DeclaredAlgorithm> declared;

    /// <summary>The declarations of Foundry's own core.</summary>
    public RegisteredAlgorithmDeclarations()
        : this([])
    {
    }

    /// <summary>The declarations of the core, then the plugins the host registers, each from its own type.</summary>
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
}
