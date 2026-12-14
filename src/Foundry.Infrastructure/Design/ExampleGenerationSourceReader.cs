using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Forwarding adapter of the one sources port of the example proposals, <see cref="IExampleGenerationSources"/>: it serves
/// the generation reads and the ownership reads it holds, and decides nothing.
/// </summary>
internal sealed class ExampleGenerationSourceReader(IExampleGenerationReads reads, IExampleOwnershipReads ownership) : IExampleGenerationSources
{
    public GenerationSettings Settings(TeamSpaceId teamSpaceId) => reads.Settings(teamSpaceId);

    public RestContract ReadContract(ContractDocument document) => reads.ReadContract(document);

    public IDrawSource Draws() => reads.Draws();

    public AlgorithmCatalog Catalog() => reads.Catalog();

    public IApiExamplesWriterGateway Writer() => reads.Writer();

    public IOwnedApis Owned() => ownership.Owned();

    public IRepositoryOwners Owners() => ownership.Owners();

    public ITeamRepositoryReads TeamReads() => ownership.TeamReads();

    public IRepositoryContractsGateway Repositories() => ownership.Repositories();

    public IMicrocksContractsGateway Microcks() => ownership.Microcks();
}
