using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The text of a contract as the agent of Karim reads it through the HTTP API (FR-204, FR-205), for the tool get_contract_text: a part of it, without its comments,
/// with the rights of Karim. The rules are in contract-text.feature.
/// </summary>
public sealed class AgentContractTextApiTest : IDisposable
{
    private const string Cart = "/api/portal/apis/cart-api/contract-text";

    private static readonly PersonAgent Claude = new(new PersonId("https://id.acme.example", "karim"), AgentClient.Named("claude-code")!);

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-agent-contract-text-");
    private readonly PersonalTokenHost host;

    public AgentContractTextApiTest() => host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, "file"), new FakeTimeProvider(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero)));

    public void Dispose()
    {
        host.Dispose();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("", """{"api":"cart-api","version":"1.0.0","from":1,"to":4,"total":4,"found":[],"text":"openapi: 3.0.3\ninfo: {title: cart-api, version: \u00271.0.0\u0027}\n#…\npaths: {}"}""")]
    [InlineData("?containing=&from=", """{"api":"cart-api","version":"1.0.0","from":1,"to":4,"total":4,"found":[],"text":"openapi: 3.0.3\ninfo: {title: cart-api, version: \u00271.0.0\u0027}\n#…\npaths: {}"}""")]
    [InlineData("?containing=paths&from=4", """{"api":"cart-api","version":"1.0.0","from":4,"to":4,"total":4,"found":[4],"text":"paths: {}"}""")]
    public async Task An_agent_reads_the_part_it_asks(string asked, string expected)
    {
        await ConnectAsync();

        var (status, read) = await AsAgentAsync(Cart + asked);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(expected).RootElement, read), read.GetRawText());
    }

    [Theory]
    [InlineData("?from=first")]
    [InlineData("?from=0")]
    [InlineData("?from=-1")]
    [InlineData("?from=%2B1")]
    public async Task A_line_that_is_none_is_refused(string asked)
    {
        await ConnectAsync();

        var (status, refusal) = await AsAgentAsync(Cart + asked);

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task An_API_hidden_from_its_person_is_unknown_to_the_agent()
    {
        await ConnectAsync();
        await host.HidePaymentsAsync();

        var (status, refusal) = await AsAgentAsync("/api/portal/apis/payments-api/contract-text", "checkout");

        Assert.Equal((HttpStatusCode.NotFound, "ApiNotInCatalogue"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("paiements", "paiements", HttpStatusCode.OK)]
    [InlineData("paiements", "checkout,paiements", HttpStatusCode.OK)]
    [InlineData("checkout", "checkout,paiements", HttpStatusCode.NotFound)]
    public async Task An_API_private_to_a_team_is_read_by_the_agents_given_to_that_team_alone(string space, string groups, HttpStatusCode expected)
    {
        await ConnectAsync(space);
        await host.HidePaymentsAsync();

        var (status, read) = await AsAgentAsync("/api/portal/apis/payments-api/contract-text", groups);

        Assert.True(status == expected, read.GetRawText());
    }

    [Fact]
    public async Task The_schema_of_a_GraphQL_API_is_not_offered()
    {
        await ConnectAsync();
        await host.Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(ApiIdentity.Of("films-graph", "1.0"), ApiProtocol.GraphQl), new ApiImport(ApiOwner.Of([new TeamSpaceId("paiements")]), new ImportDate(DateTimeOffset.UnixEpoch)))],
            DateTimeOffset.UnixEpoch), TestContext.Current.CancellationToken);

        var (status, refusal) = await AsAgentAsync("/api/portal/apis/films-graph/contract-text");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ContractTextNotOffered", "films-graph"), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters")[0].GetString()));
    }

    private async Task ConnectAsync(string space = "checkout")
    {
        await host.GiveAsync(SpaceRole.Contributor, space);
        await host.HoldCatalogueAsync();
        await new AgentJournal(host.Services.GetRequiredService<IAgentLines>())
            .RecordAsync(new RoleDecisionId(Guid.NewGuid()), agents => agents.Present(Claude, new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero)), TestContext.Current.CancellationToken);
        var (connected, _, _) = await host.AsKarimAsync(HttpMethod.Post, "/api/my-agents/connections", new { client = "claude-code", space });
        Assert.Equal(HttpStatusCode.NoContent, connected);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> AsAgentAsync(string route, string groups = "paiements")
    {
        var (status, answer, _) = await host.AsKarimAsync(HttpMethod.Get, route, null, groups, ("X-Foundry-Agent", AgentReference.Of(Claude).Text), (TestIdentity.ClientHeader, PersonalTokenHost.Gateway));
        return (status, answer);
    }
}
