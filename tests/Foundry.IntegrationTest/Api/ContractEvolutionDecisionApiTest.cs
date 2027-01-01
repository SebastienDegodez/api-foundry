using System.Net;
using System.Text.Json;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What Inès, of paiements, decides through the HTTP API of the contract change the agent of Karim, of checkout, proposed (FR-204), and what each team then reads. The
/// rules are in contract-evolution-review.feature.
/// </summary>
public sealed class ContractEvolutionDecisionApiTest : IDisposable
{
    private const string Listing = "/api/contract-evolutions";
    private const string PullRequest = "https://github.com/acme/checkout/pull/7";

    private static readonly PersonAgent Claude = new(new PersonId("https://id.acme.example", "karim"), AgentClient.Named("claude-code")!);

    private static readonly string[] DecisionFields = ["state", "decidedBy", "decidedByTeamSpace", "decidedAt", "pullRequest", "rejectionReason"];

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-evolution-decisions-");
    private PersonalTokenHost? started;

    private PersonalTokenHost Host => started!;

    public void Dispose()
    {
        started?.Dispose();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task Accepting_a_change_opens_its_pull_request_which_the_team_that_asked_reads(string storage)
    {
        var id = await ProposedAsync(storage);
        var (_, waiting, _) = await AsInesAsync(HttpMethod.Get, Listing);

        var (status, accepted, _) = await AsInesAsync(HttpMethod.Post, $"{Listing}/{id}/accept");

        AssertSame("""{"state":"inReview","decidedBy":null,"decidedByTeamSpace":null,"decidedAt":null,"pullRequest":null,"rejectionReason":null}""", Decision(Single(waiting)));
        Assert.True(status == HttpStatusCode.OK, accepted.GetRawText());
        AssertSame($$"""{"state":"pullRequestOpened","decidedBy":"ines","decidedByTeamSpace":"paiements","decidedAt":"2027-01-12T09:00:00Z","pullRequest":"{{PullRequest}}","rejectionReason":null}""", Decision(accepted));
        Assert.Equal((id, 1), (accepted.GetProperty("id").GetString(), Host.Forge.Opened));
        var (_, listed, _) = await AsInesAsync(HttpMethod.Get, Listing);
        AssertSame(accepted.GetRawText(), Single(listed));
        var (_, sent, _) = await Host.AsKarimAsync(HttpMethod.Get, Listing + "/sent", headers: ("Foundry-Team-Space", "checkout"));
        AssertSame($$"""
            {"id":"{{id}}","api":"payments-api","version":"1.0.0","proposedAt":"2027-01-12T09:00:00Z","person":"karim","agent":"claude-code","reason":"checkout refunds","state":"pullRequestOpened","pullRequest":"{{PullRequest}}"}
            """, Single(sent));
        AssertSame($$"""{"id":"{{id}}","api":"payments-api","state":"pullRequestOpened","pullRequest":"{{PullRequest}}"}""", await ProposeAsync());
        var (_, changes, _) = await AsInesAsync(HttpMethod.Get, "/api/contract-changes");
        var change = Assert.Single(changes.GetProperty("changes").EnumerateArray());
        Assert.Equal(("evolution", "apis/payments.yaml", PullRequest, "ines"),
            (change.GetProperty("change").GetString(), change.GetProperty("file").GetString(), change.GetProperty("address").GetString(), change.GetProperty("reviewer").GetString()));
    }

    [Fact]
    public async Task The_reason_of_a_rejection_is_in_nothing_the_team_that_asked_reads()
    {
        var id = await ProposedAsync();

        var (status, rejected, _) = await AsInesAsync(HttpMethod.Post, $"{Listing}/{id}/reject", new { reason = "  budget-gele  " });

        Assert.True(status == HttpStatusCode.OK, rejected.GetRawText());
        AssertSame("""{"state":"rejected","decidedBy":"ines","decidedByTeamSpace":"paiements","decidedAt":"2027-01-12T09:00:00Z","pullRequest":null,"rejectionReason":"budget-gele"}""", Decision(rejected));
        Assert.Equal(0, Host.Forge.Opened);
        AssertSame($$"""{"id":"{{id}}","api":"payments-api","state":"rejected","pullRequest":null}""", await ProposeAsync());
        foreach (var route in new[] { Listing, Listing + "/sent", "/api/contract-changes", "/api/decisions", "/api/portal/apis/payments-api" })
        {
            var (_, read, _) = await Host.AsKarimAsync(HttpMethod.Get, route, groups: "none", headers: ("Foundry-Team-Space", "checkout"));
            Assert.DoesNotContain("budget-gele", read.ValueKind == JsonValueKind.Undefined ? "" : read.GetRawText(), StringComparison.Ordinal);
        }

        Assert.DoesNotContain(Host.Logged, line => line.Contains("budget-gele", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{}")]
    [InlineData("""{"reason":"  "}""")]
    public async Task A_change_is_rejected_without_a_reason_too(string? body)
    {
        var id = await ProposedAsync();

        var (status, rejected, _) = await AsInesAsync(HttpMethod.Post, $"{Listing}/{id}/reject", body is null ? null : JsonDocument.Parse(body).RootElement);

        Assert.Equal((HttpStatusCode.OK, JsonValueKind.Null), (status, rejected.GetProperty("rejectionReason").ValueKind));
    }

    [Theory]
    [InlineData("accept")]
    [InlineData("reject")]
    public async Task Another_team_decides_nothing_whether_the_change_exists_or_not(string decision)
    {
        var id = await ProposedAsync();

        foreach (var asked in new[] { id, new string('0', 64), "nothing" })
        {
            var (status, refusal, _) = await Host.AsKarimAsync(HttpMethod.Post, $"{Listing}/{asked}/{decision}", headers: ("Foundry-Team-Space", "checkout"));
            Assert.Equal((HttpStatusCode.Forbidden, "EvolutionReservedToOwnerTeam"), (status, Proposals.Refusal(refusal)));
        }

        var (_, listed, _) = await AsInesAsync(HttpMethod.Get, Listing);
        Assert.Equal("inReview", Single(listed).GetProperty("state").GetString());
    }

    [Theory]
    [InlineData("accept")]
    [InlineData("reject")]
    public async Task No_agent_decides(string decision)
    {
        var id = await ProposedAsync();

        var (status, refusal, _) = await Host.AsKarimAsync(HttpMethod.Post, $"{Listing}/{id}/{decision}", headers: AgentHeaders());

        Assert.Equal((HttpStatusCode.Forbidden, "AgentNotAccepted"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task No_agent_lists_what_its_team_sent()
    {
        await ProposedAsync();

        var (status, refusal, _) = await Host.AsKarimAsync(HttpMethod.Get, Listing + "/sent", headers: AgentHeaders());

        Assert.Equal((HttpStatusCode.Forbidden, "AgentNotAccepted"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("accept")]
    [InlineData("reject")]
    public async Task A_decision_is_final(string again)
    {
        var id = await ProposedAsync();
        await AsInesAsync(HttpMethod.Post, $"{Listing}/{id}/reject");

        var (status, refusal, _) = await AsInesAsync(HttpMethod.Post, $"{Listing}/{id}/{again}");

        Assert.Equal((HttpStatusCode.Conflict, "EvolutionAlreadyDecided", "[\"payments-api\"]"), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
    }

    [Theory]
    [InlineData("openapi: 3.0.3\ninfo: {title: payments-api, version: '1.0.0'}\npaths: {/refunds: {}}\n", "EvolutionOutdated")]
    [InlineData("openapi: 3.0.3\ninfo: {title: orders-api, version: '1.0.0'}\npaths: {}\n", "ContractFileNotFound")]
    public async Task A_change_without_its_place_in_the_repository_is_not_accepted(string repository, string reason)
    {
        var id = await ProposedAsync();
        Host.RepositoryContract = repository;

        var (status, refusal, _) = await AsInesAsync(HttpMethod.Post, $"{Listing}/{id}/accept");

        Assert.Equal((HttpStatusCode.Conflict, reason, "[\"payments-api\"]", 0), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText(), Host.Forge.Opened));
    }

    [Fact]
    public async Task A_forge_that_does_not_answer_decides_nothing()
    {
        var id = await ProposedAsync();
        Host.ForgeSilent = true;

        var (status, refusal, _) = await AsInesAsync(HttpMethod.Post, $"{Listing}/{id}/accept");

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "ForgeUnavailable", "[\"GitHub\"]"), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
        var (_, listed, _) = await AsInesAsync(HttpMethod.Get, Listing);
        Assert.Equal("inReview", Single(listed).GetProperty("state").GetString());
    }

    [Fact]
    public async Task What_a_team_sent_is_read_page_by_page()
    {
        await ProposedAsync();
        await ProposeAsync("second");

        var (_, sent, _) = await Host.AsKarimAsync(HttpMethod.Get, Listing + "/sent?page=2&size=1", headers: ("Foundry-Team-Space", "checkout"));

        Assert.Equal((1, 2), (sent.GetProperty("evolutions").GetArrayLength(), sent.GetProperty("page").GetProperty("total").GetInt32()));
    }

    private static (string, string)[] AgentHeaders() => [("X-Foundry-Agent", AgentReference.Of(Claude).Text), (TestIdentity.ClientHeader, PersonalTokenHost.Gateway)];

    private static JsonElement Single(JsonElement listed) => Assert.Single(listed.GetProperty("evolutions").EnumerateArray());

    /// <summary>The fields of an evolution that tell the decision.</summary>
    private static JsonElement Decision(JsonElement evolution) => JsonSerializer.SerializeToElement(
        DecisionFields.ToDictionary(field => field, evolution.GetProperty));

    private static void AssertSame(string expected, JsonElement read) => Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(expected).RootElement, read), read.GetRawText());

    private async Task<string> ProposedAsync(string storage = "file")
    {
        started = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, storage), new FakeTimeProvider(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero)))
        {
            RepositoryContract = "openapi: 3.0.3\ninfo: {title: payments-api, version: '1.0.0'}\npaths: {}\n",
        };
        await Host.ConnectClaudeAsync(Claude);
        return (await ProposeAsync()).GetProperty("id").GetString()!;
    }

    private async Task<JsonElement> ProposeAsync(string why = "checkout refunds")
    {
        var asked = new { api = "payments-api", reason = why, edits = new[] { new { before = "paths: {}", after = "paths: {/refunds: {}}" } } };
        var (status, proposed, _) = await Host.AsKarimAsync(HttpMethod.Post, "/api/portal/agents/contract-evolutions", asked, headers: AgentHeaders());
        Assert.True(status == HttpStatusCode.OK, proposed.GetRawText());
        return proposed;
    }

    private Task<(HttpStatusCode Status, JsonElement Body, string? Cache)> AsInesAsync(HttpMethod method, string route, object? body = null) =>
        Host.AsKarimAsync(method, route, body, "paiements", (TestIdentity.SubjectHeader, "ines"), (TestIdentity.EmailHeader, "ines@acme.example"), ("Foundry-Team-Space", "paiements"));
}
