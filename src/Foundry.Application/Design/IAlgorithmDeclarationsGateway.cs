using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Port: which algorithms are declared, with their sources, in discovery order. The adapter finds them where the product
/// is composed (the registrations of the host) and names the source of each.
/// </summary>
public interface IAlgorithmDeclarationsGateway
{
    IReadOnlyList<DeclaredAlgorithm> Declared();

    /// <summary>The async twin of <see cref="Declared"/>: the same declarations, in the same order, without blocking.</summary>
    ValueTask<IReadOnlyList<DeclaredAlgorithm>> DeclaredAsync(CancellationToken cancellationToken);
}
