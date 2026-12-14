using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what an example generation reads, synchronous and without side effect: the team space's generation settings
/// (E1.7, E1.16), the contract, the seeded draws, the algorithm catalogue and the writer of the APIExamples text (a pure
/// serialisation, no I/O). Served by an internal forwarding adapter of Infrastructure that decides nothing.
/// </summary>
public interface IExampleGenerationReads
{
    GenerationSettings Settings(TeamSpaceId teamSpaceId);

    RestContract ReadContract(ContractDocument document);

    IDrawSource Draws();

    AlgorithmCatalog Catalog();

    IApiExamplesWriterGateway Writer();
}
