using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Port: which algorithms are declared, with their sources, in discovery order. Java's <c>AlgorithmDeclarations</c>: the
/// adapter finds them where the product is composed (in Java the classpath, through <c>ServiceLoader</c>; here the
/// registrations of the host) and names the source of each.
/// </summary>
public interface IAlgorithmDeclarationsGateway
{
    IReadOnlyList<DeclaredAlgorithm> Declared();
}
