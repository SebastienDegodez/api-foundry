using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Forwarding adapter of the one sources port of the example proposals, <see cref="IScenarioExampleSources"/> (which is also
/// the <see cref="IExampleGenerationSources"/> of the contract and imported API proposals): it serves the generation reads,
/// the ownership reads and the scenario link reads it holds, and decides nothing.
/// </summary>
internal sealed class ExampleGenerationSourceReader(IExampleGenerationReads reads, IExampleOwnershipReads ownership, IScenarioLinkSources scenarios)
    : IScenarioExampleSources
{
    public GenerationSettings Settings(TeamSpaceId teamSpaceId) => reads.Settings(teamSpaceId);

    public ValueTask<GenerationSettings> SettingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        reads.SettingsAsync(teamSpaceId, cancellationToken);

    public RestContract Read(ContractDocument document) => reads.Read(document);

    public IDrawSource Draws() => reads.Draws();

    public AlgorithmCatalog Catalog() => reads.Catalog();

    public IApiExamplesWriterGateway Writer() => reads.Writer();

    public IOwnedApis Owned() => ownership.Owned();

    public IRepositoryOwners Owners() => ownership.Owners();

    public ITeamRepositoryReads TeamReads() => ownership.TeamReads();

    public IRepositoryContractsGateway Repositories() => ownership.Repositories();

    public IMicrocksContractsGateway Microcks() => ownership.Microcks();

    public ScenarioMappings Mappings(TeamSpaceId teamSpaceId) => scenarios.Mappings(teamSpaceId);

    public IReadOnlyList<Scenario> Read(FeatureDocument feature) => scenarios.Read(feature);

    public ValueTask<ScenarioMappings> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        scenarios.MappingsAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) =>
        scenarios.ReadAsync(feature, cancellationToken);

    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => reads.ReadAsync(document, cancellationToken);
}
