using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.TrafficDeduplication;
using Foundry.UnitTest.TrafficReception;

namespace Foundry.UnitTest.GraphQlTraffic;

/// <summary>The schemas the traffic of a team space is read against: its own only, and an answer nested beyond any schema.</summary>
public sealed class SchemasOfTheTeamTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task The_schema_of_another_team_and_the_contract_of_a_REST_API_are_not_even_read()
    {
        var microcks = new Microcks([Served("claims-graph", new TeamSpaceId("claims-team")), Served("payments-graph", Payments), Served("payments-api", Payments, ImportedApiProtocol.Rest)]);
        var reader = new GeneratedContractReader(new OpenApiContractReader());

        await new ListTrafficCandidatesUseCase(TrafficProposalWiring.Sources(new InMemoryContracts(), reader, new InMemoryObservedCalls()), microcks, Contributor.OfTheTeam)
            .ListAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["payments-graph"], microcks.Read);
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(100_000, false)]
    public void An_answer_that_nests_its_lists_without_end_is_kept_as_it_is(int lists, bool followed)
    {
        var (opened, closed) = (new string('[', lists), new string(']', lists));
        var kept = new AskedFields([new AnswerField("number", new AskedFields([]))]).Of(new ExampleValue(opened + "{\"number\":1,\"other\":2}" + closed));

        Assert.Equal(opened + (followed ? "{\"number\":1}" : "{\"number\":1,\"other\":2}") + closed, kept.Json);
    }

    [Fact]
    public void A_scalar_answered_as_an_object_is_kept_whole() =>
        Assert.Equal("{\"details\":{\"photos\":[1]}}",
            new AskedFields([new AnswerField("details", new AskedFields([]))]).Of(new ExampleValue("{\"details\":{\"photos\":[1]}}")).Json);

    private static OwnedApi Served(string name, TeamSpaceId team, ImportedApiProtocol protocol = ImportedApiProtocol.GraphQl) =>
        OwnedApi.Of(new ImportedApi(ApiIdentity.Of(name, "1.0"), [new RepositoryName(Forge.GitHub, "acme/" + name)], []) { Protocol = protocol },
            _ => ApiOwner.Of([team]), AssignedApis.None);

    /// <summary>The APIs served, and the names of those whose schema was read.</summary>
    private sealed class Microcks(IReadOnlyList<OwnedApi> served) : IGraphQlTrafficSources
    {
        public List<string> Read { get; } = [];

        public ValueTask<IReadOnlyList<OwnedApi>> ServedApisAsync(CancellationToken cancellationToken) => new(served);

        public ValueTask<ContractDocument?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            Read.Add(api.Name.Value);
            return new((ContractDocument?)null);
        }

        public ValueTask<GraphQlContract?> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => new((GraphQlContract?)null);

        public AskedGraphQl? Asked(string query) => null;
    }
}
