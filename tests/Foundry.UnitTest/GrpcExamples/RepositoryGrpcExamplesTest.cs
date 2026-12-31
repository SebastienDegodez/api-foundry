using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.GitHubRepositories;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamContext;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.GrpcExamples;

/// <summary>The examples of a <c>.proto</c> file a repository holds come with their dispatchers, as those of a file a person loads; those of a REST API come alone, as before.</summary>
public sealed class RepositoryGrpcExamplesTest
{
    private const string Rest = """
        openapi: 3.0.3
        info: { title: Refunds, version: 1.0.0 }
        paths:
          /refunds/{id}:
            get:
              parameters:
                - { name: id, in: path, required: true, schema: { type: string } }
                - { name: X-Tenant, in: header, required: true, schema: { type: string } }
              responses:
                "200": { description: ok, content: { application/json: { schema: { type: object, properties: { id: { type: string } } } } } }
                "400": { description: refused, content: { application/json: { schema: { type: object, properties: { code: { type: string } } } } } }
                "404": { description: unknown, content: { application/json: { schema: { type: object, properties: { code: { type: string } } } } } }
        """;

    [Fact]
    public async Task The_dispatchers_come_with_the_examples() => Assert.Equal(
        ["examples/acme.payments.v1.refundservice-v1.examples.yaml", "examples/acme.payments.v1.refundservice-v1.metadata.yaml"],
        await PathsOfAsync("refund.proto", RefundProto.File()));

    [Fact]
    public async Task The_examples_of_a_rest_api_come_alone() =>
        Assert.Equal(["examples/refunds-1.0.0.examples.yaml"], await PathsOfAsync("refunds.yaml", new ContractDocument("refunds.yaml", Rest)));

    private static async Task<IEnumerable<string>> PathsOfAsync(string path, ContractDocument contract)
    {
        var team = new TeamSpaceId("payments-team");
        var folder = new InMemoryTeamFolder();
        folder.Configure(team, "4211");
        var location = ContractLocation.Of(Forge.GitHub, "payments/refunds", "main", path);
        var repositories = new InMemoryRepositoryContracts();
        repositories.Put(location, contract);
        var reader = new GeneratedContractReader(new OpenApiContractReader());
        var owners = new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings()));
        var access = AdminBindings.DeclaredAndBound(AdminBindings.Settings(_ => new AllowedRepositories([location.Branch.Repository])));
        var sources = new ExampleGenerationSourceReader(
            new ExampleGenerationReads(new TeamGenerationSettings(new TeamSpaceSettings(folder, new NoTeamAiChoices())), reader, new YamlApiExamplesWriter(), new SeededDrawSource(),
                AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared())),
            new ExampleOwnershipReads(new AdmittingOwnedApis(), owners, access, repositories, new UnreadMicrocks()),
            new UnreadScenarioLinks());

        var proposed = await new ProposeRepositoryContractExamplesUseCase(sources, new NoGapAnswers(), Contributor.OfTheTeam)
            .HandleAsync(new ProposeRepositoryContractExamplesQuery("p-1", team, location, []), TestContext.Current.CancellationToken);

        return proposed.Files.Select(file => file.Path);
    }

    private sealed class NoBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }
}
