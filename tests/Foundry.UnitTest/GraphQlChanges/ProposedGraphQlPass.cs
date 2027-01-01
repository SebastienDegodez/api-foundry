using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.EventChanges;

namespace Foundry.UnitTest.GraphQlChanges;

/// <summary>One pass of the projection over one GraphQL API and one pull request that proposes a schema of it.</summary>
internal static class ProposedGraphQlPass
{
    internal static ProjectCatalogueUseCase Over(ProposedVersionSources sources, Func<string?> schema, TimeProvider clock) =>
        ProposedEventPass.Over(sources, Shapes(), new HeldEvents(() => null), clock, new HeldSchema(schema));

    /// <summary>The readers of the host.</summary>
    internal static ContractShapesByKind Shapes() => new(new YamlContractShapes(), new EventContractShapes(), new GraphQlContractShapes(), new GrpcContractShapes());

    /// <summary>The comparisons of the version proposed by this schema, films-graph being in force with that one.</summary>
    internal static async Task<InternalCatalogue> ComparedAsync(string inForce, string proposed)
    {
        var sources = new ProposedVersionSources();
        sources.Bind(new TeamBinding(new TeamSpaceId("films-team"), new RepositoryScope(Forge.GitHub, ProposedEventPass.Repository.Value)));
        sources.ImportWithoutContract(new ImportedApi(ApiIdentity.Of("films-graph", "1.0.0"), [ProposedEventPass.Repository], []) { Protocol = ImportedApiProtocol.GraphQl });
        sources.Open(ProposedEventPass.Repository, 7, "a1b2c3d", "films-graph.graphql", proposed);
        await Over(sources, () => inForce, new PassTime()).HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        return (await sources.ReadAsync(TestContext.Current.CancellationToken))!;
    }
}

/// <summary>The schema Microcks holds of the version in force; none, or no answer, as the test says.</summary>
internal sealed class HeldSchema(Func<string?> content) : IDesignGraphQl
{
    public ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<string>>([]);

    public ValueTask<PublishedImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(content() is { } text ? new PublishedImportedContractText("films-graph.graphql", text) : null);

    public ValueTask<IReadOnlyList<GraphQlOperationMock>?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<GraphQlOperationMock>?>(null);
}
