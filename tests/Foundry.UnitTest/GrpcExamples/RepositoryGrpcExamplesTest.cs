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

/// <summary>The examples of a <c>.proto</c> file a repository holds come with their dispatchers, as those of a file a person loads.</summary>
public sealed class RepositoryGrpcExamplesTest
{
    [Fact]
    public async Task The_dispatchers_come_with_the_examples()
    {
        var team = new TeamSpaceId("payments-team");
        var folder = new InMemoryTeamFolder();
        folder.Configure(team, "4211");
        var location = ContractLocation.Of(Forge.GitHub, "payments/refunds", "main", "refund.proto");
        var repositories = new InMemoryRepositoryContracts();
        repositories.Put(location, RefundProto.File());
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

        Assert.Equal(["examples/acme.payments.v1.refundservice-v1.examples.yaml", "examples/acme.payments.v1.refundservice-v1.metadata.yaml"], proposed.Files.Select(file => file.Path));
    }

    private sealed class NoBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }
}
