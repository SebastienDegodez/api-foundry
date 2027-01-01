using System.Net;
using System.Text.Json;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What the agent of Karim proposes to paiements through the HTTP API (FR-204), for the tool propose_contract_change, and what paiements reads of it. The rules are in
/// contract-evolutions.feature.
/// </summary>
public sealed class AgentContractEvolutionApiTest : IDisposable
{
    private const string Proposing = "/api/portal/agents/contract-evolutions";
    private const string Listing = "/api/contract-evolutions";
    private const string Paths = "{\"before\":\"paths: {}\",\"after\":\"paths: {/refunds: {}}\"}";

    private static readonly PersonAgent Claude = new(new PersonId("https://id.acme.example", "karim"), AgentClient.Named("claude-code")!);

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-agent-evolutions-");
    private readonly Dictionary<string, PersonalTokenHost> hosts = [];

    public void Dispose()
    {
        foreach (var host in hosts.Values)
        {
            host.Dispose();
        }

        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_owner_team_reads_what_an_agent_of_another_team_proposes(string storage)
    {
        var host = await ConnectedAsync(storage: storage);

        var (status, proposed) = await AsAgentAsync(host, Asked(Paths));
        var (again, repeated) = await AsAgentAsync(host, Asked(Paths));
        var (read, listed, _) = await host.AsKarimAsync(HttpMethod.Get, Listing, headers: ("Foundry-Team-Space", "paiements"));
        var (_, ofCheckout, _) = await host.AsKarimAsync(HttpMethod.Get, Listing, headers: ("Foundry-Team-Space", "checkout"));

        Assert.True(status == HttpStatusCode.OK, proposed.GetRawText());
        Assert.Equal(("payments-api", "inReview"), (proposed.GetProperty("api").GetString(), proposed.GetProperty("state").GetString()));
        Assert.Equal((HttpStatusCode.OK, proposed.GetRawText()), (again, repeated.GetRawText()));
        Assert.Equal(HttpStatusCode.OK, read);
        var expected = $$$"""
            {"evolutions":[{"id":"{{{proposed.GetProperty("id").GetString()}}}","api":"payments-api","version":"1.0.0","proposedAt":"2027-01-12T09:00:00Z","teamSpace":"checkout","person":"karim","agent":"claude-code",
            "reason":"checkout refunds","changes":[{"line":1,"lines":[{"kind":"UNCHANGED","text":"openapi: 3.0.3"},{"kind":"UNCHANGED","text":"info: {title: payments-api, version: '1.0.0'}"},{"kind":"UNCHANGED","text":"# ask Nadia first"},
            {"kind":"REMOVED","text":"paths: {}"},{"kind":"ADDED","text":"paths: {/refunds: {}}"}]}]}],"page":{"number":1,"size":30,"total":1}}
            """;
        Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(expected).RootElement, listed), listed.GetRawText());
        Assert.Equal(0, ofCheckout.GetProperty("evolutions").GetArrayLength());
    }

    [Theory]
    [InlineData("""{"before":"ask Nadia","after":"x"}""", HttpStatusCode.UnprocessableEntity, "EvolutionPassageNotFound", "[\"1\"]")]
    [InlineData("""{"before":"api","after":"x"}""", HttpStatusCode.UnprocessableEntity, "EvolutionPassageAmbiguous", "[\"1\"]")]
    [InlineData("""{"before":"paths","after":"paths"}""", HttpStatusCode.UnprocessableEntity, "EvolutionChangesNothing", "[\"1\"]")]
    [InlineData("""{"before":"paths: {","after":"x"},{"before":"{}","after":"y"}""", HttpStatusCode.UnprocessableEntity, "EvolutionEditsOverlap", "[\"1\",\"2\"]")]
    [InlineData("""{"before":"paths: {}","after":"paths: {"}""", HttpStatusCode.UnprocessableEntity, "EvolutionBreaksContract", "[\"payments-api\"]")]
    [InlineData("", HttpStatusCode.BadRequest, "MalformedRequest", "[\"edits\"]")]
    [InlineData("null", HttpStatusCode.BadRequest, "MalformedRequest", "[\"edits[0]\"]")]
    [InlineData("""{"before":"paths","after":"x"},{"before":"","after":"x"}""", HttpStatusCode.BadRequest, "MalformedRequest", "[\"edits[1].before\"]")]
    [InlineData("""{"after":"x"}""", HttpStatusCode.BadRequest, "MalformedRequest", "[\"edits[0].before\"]")]
    [InlineData("""{"before":"paths: {}"}""", HttpStatusCode.BadRequest, "MalformedRequest", "[\"edits[0].after\"]")]
    public async Task A_change_that_cannot_be_made_is_refused_with_its_place(string edits, HttpStatusCode expected, string reason, string parameters)
    {
        var host = await ConnectedAsync();

        var (status, refusal) = await AsAgentAsync(host, Asked(edits));

        Assert.Equal((expected, reason, parameters), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
    }

    [Theory]
    [InlineData("""{"reason":"why","edits":[]}""", "[\"api\"]")]
    [InlineData("""{"api":"payments-api","edits":[]}""", "[\"reason\"]")]
    [InlineData("""{"api":"payments-api","reason":"why"}""", "[\"edits\"]")]
    public async Task What_is_not_said_is_named(string asked, string parameters)
    {
        var host = await ConnectedAsync();

        var (status, refusal) = await AsAgentAsync(host, JsonDocument.Parse(asked).RootElement);

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest", parameters), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
    }

    [Fact]
    public async Task The_line_ends_of_the_agent_do_not_matter()
    {
        var host = await ConnectedAsync();

        var (_, unix) = await AsAgentAsync(host, Asked("""{"before":"openapi: 3.0.3\ninfo","after":"openapi: 3.0.4\ninfo"}"""));
        var (status, windows) = await AsAgentAsync(host, Asked("""{"before":"openapi: 3.0.3\r\ninfo","after":"openapi: 3.0.4\r\ninfo"}"""));

        Assert.Equal((HttpStatusCode.OK, unix.GetRawText()), (status, windows.GetRawText()));
    }

    [Theory]
    [InlineData("paiements", HttpStatusCode.OK, 1)]
    [InlineData("checkout", HttpStatusCode.NotFound, 0)]
    public async Task A_private_API_is_proposed_a_change_by_its_own_team_alone(string space, HttpStatusCode expected, int toReview)
    {
        var host = await ConnectedAsync(space: space);
        await host.HidePaymentsAsync();

        var (status, _) = await AsAgentAsync(host, Asked(Paths));
        var (_, listed, _) = await host.AsKarimAsync(HttpMethod.Get, Listing, headers: ("Foundry-Team-Space", "paiements"));

        Assert.Equal((expected, toReview), (status, listed.GetProperty("evolutions").GetArrayLength()));
    }

    [Theory]
    [InlineData("payments-api", "why", 20, HttpStatusCode.UnprocessableEntity, "EvolutionPassageNotFound")]
    [InlineData("payments-api", "why", 21, HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData(" ", "why", 1, HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("payments-api", " ", 1, HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("unknown-api", "why", 1, HttpStatusCode.NotFound, "NoContractToEvolve")]
    public async Task What_is_asked_has_its_bounds(string api, string why, int edits, HttpStatusCode expected, string reason)
    {
        var host = await ConnectedAsync();

        var (status, refusal) = await AsAgentAsync(host, Asked(string.Join(',', Enumerable.Repeat("""{"before":"absent","after":"x"}""", edits)), api, why));

        Assert.Equal((expected, reason), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData(1_000, 20_000, 20_000, "EvolutionPassageNotFound")]
    [InlineData(1_001, 1, 1, "TextTooLong")]
    [InlineData(1, 20_001, 1, "TextTooLong")]
    [InlineData(1, 1, 20_001, "TextTooLong")]
    public async Task Each_text_has_its_size(int why, int before, int after, string reason)
    {
        var host = await ConnectedAsync();

        var (_, refusal) = await AsAgentAsync(host, Asked($$"""{"before":"{{new string('b', before)}}","after":"{{new string('a', after)}}"}""", why: new string('w', why)));

        Assert.Equal(reason, Proposals.Refusal(refusal));
    }

    [Fact]
    public async Task A_team_space_has_twenty_proposals_in_review_for_an_API()
    {
        var host = await ConnectedAsync();
        for (var number = 0; number < 20; number++)
        {
            Assert.Equal(HttpStatusCode.OK, (await AsAgentAsync(host, Asked(Paths, why: $"why {number}"))).Status);
        }

        var (status, refusal) = await AsAgentAsync(host, Asked(Paths));

        Assert.Equal((HttpStatusCode.Conflict, "TooManyEvolutionsInReview", "[\"payments-api\",\"20\"]"), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
    }

    [Fact]
    public async Task A_contract_Microcks_no_longer_holds_is_asked_again_later()
    {
        var host = await ConnectedAsync();
        await host.HoldCatalogueAsync(PersonalTokenHost.Lost);

        var (status, refusal) = await AsAgentAsync(host, Asked(Paths, PersonalTokenHost.Lost));

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "ContractToEvolveUnreadable", "[\"lost-api\"]"), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
    }

    [Fact]
    public async Task An_agent_its_person_does_not_let_propose_is_refused()
    {
        var host = await ConnectedAsync(mayPropose: false);

        var (status, refusal) = await AsAgentAsync(host, Asked(Paths));

        Assert.Equal((HttpStatusCode.Forbidden, "AgentMayNotPropose"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_person_without_an_agent_does_not_propose_as_one()
    {
        var host = await ConnectedAsync();

        var (status, refusal, _) = await host.AsKarimAsync(HttpMethod.Post, Proposing, Asked(Paths), headers: ("Foundry-Team-Space", "checkout"));

        Assert.Equal((HttpStatusCode.Forbidden, "AgentNotRecognised"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task No_agent_reads_what_is_proposed_to_a_team()
    {
        var host = await ConnectedAsync();

        var (status, refusal, _) = await host.AsKarimAsync(HttpMethod.Get, Listing, headers: AgentHeaders());

        Assert.Equal((HttpStatusCode.Forbidden, "AgentNotAccepted"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task What_is_proposed_is_read_page_by_page()
    {
        var host = await ConnectedAsync();
        await AsAgentAsync(host, Asked(Paths, why: "first"));
        await AsAgentAsync(host, Asked(Paths, why: "second"));

        var (_, listed, _) = await host.AsKarimAsync(HttpMethod.Get, Listing + "?page=2&size=1", headers: ("Foundry-Team-Space", "paiements"));

        Assert.Equal((1, 2), (listed.GetProperty("evolutions").GetArrayLength(), listed.GetProperty("page").GetProperty("total").GetInt32()));
    }

    private static JsonElement Asked(string edits, string api = "payments-api", string why = "checkout refunds") =>
        JsonDocument.Parse($$"""{"api":"{{api}}","reason":"{{why}}","edits":[{{edits}}]}""").RootElement;

    private static (string, string)[] AgentHeaders() => [("X-Foundry-Agent", AgentReference.Of(Claude).Text), (TestIdentity.ClientHeader, PersonalTokenHost.Gateway)];

    private async Task<PersonalTokenHost> ConnectedAsync(bool mayPropose = true, string storage = "file", string space = "checkout")
    {
        var now = new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);
        var host = hosts[storage] = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, storage), new FakeTimeProvider(now));
        await host.GiveAsync(SpaceRole.Contributor);
        await host.HoldCatalogueAsync();
        await new AgentJournal(host.Services.GetRequiredService<IAgentLines>())
            .RecordAsync(new RoleDecisionId(Guid.NewGuid()), agents => agents.Present(Claude, now), TestContext.Current.CancellationToken);
        var (connected, _, _) = await host.AsKarimAsync(HttpMethod.Post, "/api/my-agents/connections", new { client = "claude-code", space, mayPropose });
        Assert.Equal(HttpStatusCode.NoContent, connected);
        return host;
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> AsAgentAsync(PersonalTokenHost host, JsonElement asked)
    {
        var (status, answer, _) = await host.AsKarimAsync(HttpMethod.Post, Proposing, asked, "paiements", AgentHeaders());
        return (status, answer);
    }
}
