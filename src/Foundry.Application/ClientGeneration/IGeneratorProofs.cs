using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the last successful proof of the client generator the CI of API Foundry published on its main branch (FR-404,
/// EP-004-S03 Q3), as this build of Foundry carries it; none before the first one.
/// </summary>
public interface IGeneratorProofs
{
    GeneratorProof? Last();
}
