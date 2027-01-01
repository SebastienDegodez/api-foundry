using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.IntegrationTest.Cli;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The points of the contract of an API over HTTP, from Microcks to the answer: api-paiement, which its administrator gave to
/// paiements, is scored by the pass the host runs; its owner team reads the points of each criterion, another person the totals,
/// and nobody reads anything of an API without contract. Microcks answers over HTTP, so that no port of the host is replaced.
/// </summary>
public sealed class ContractScoreApiTest : IDisposable
{
    private const string Tool = "/api/portal/agents/contract-score";

    private const string Contract = "openapi: 3.0.3\\ninfo: { title: api-paiement, version: 1.0.0 }\\npaths:\\n  /soldes: { get: { operationId: solde.lire, responses: { '200': { description: ok } } } }\\n";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-contract-score-");
    private readonly LocalAnswers microcks;
    private string? contract = Contract;

    public ContractScoreApiTest() => microcks = new LocalAnswers(Answer);

    public void Dispose()
    {
        microcks.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public async Task A_pass_scores_the_contract_read_in_full_by_its_owner_team_and_in_total_by_the_others()
    {
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        var (before, _) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/score", "checkout");
        await PassAsync(replica);

        var (owner, detailed) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/score", "GRP-INES");
        var (other, totals) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/score", "checkout");
        var (unknown, _) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-inconnue/score", "checkout");
        var (listed, statuses) = await replica.SendAsync(HttpMethod.Get, "/api/portal/scores", "checkout");

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.NotFound), (before, owner, other, unknown));
        Assert.Equal(("1.0.0", """{"earned":10,"possible":65,"percent":15,"status":"human-only","limits":[],"families":[{"family":"understand","earned":5,"possible":25},{"family":"call","earned":5,"possible":20},{"family":"recover","earned":0,"possible":10},{"family":"secure","earned":0,"possible":10}],"criteria":[{"criterion":"described-operations","family":"understand","earned":0,"possible":10},{"criterion":"unique-identifiers","family":"understand","earned":5,"possible":5},{"criterion":"described-success","family":"call","earned":0,"possible":10},{"criterion":"complete-address","family":"call","earned":0,"possible":5},{"criterion":"methods-as-defined","family":"call","earned":5,"possible":5},{"criterion":"stable-errors","family":"recover","earned":0,"possible":10},{"criterion":"declared-access","family":"secure","earned":0,"possible":10},{"criterion":"standard-schemas","family":"understand","earned":0,"possible":5},{"criterion":"explained-operations","family":"understand","earned":0,"possible":5}],"grace":null}"""),
            (detailed.GetProperty("version").GetString(), detailed.GetProperty("agents").GetRawText()));
        Assert.Equal(("""{"earned":10,"possible":65,"percent":15,"status":"human-only","limits":[],"families":[{"family":"understand","earned":5,"possible":25},{"family":"call","earned":5,"possible":20},{"family":"recover","earned":0,"possible":10},{"family":"secure","earned":0,"possible":10}],"criteria":null,"grace":null}""", """{"earned":15,"possible":73,"percent":20,"status":"not-ready","limits":[],"families":[{"family":"understand","earned":0,"possible":34},{"family":"call","earned":15,"possible":25},{"family":"secure","earned":0,"possible":10},{"family":"follow","earned":0,"possible":4}],"criteria":null,"grace":null}"""),
            (totals.GetProperty("agents").GetRawText(), totals.GetProperty("humans").GetRawText()));
        Assert.Equal(("""{"criterion":"described-operations","agents":10,"humans":15,"count":1,"places":["GET /soldes"]}""", "null"),
            (detailed.GetProperty("improvements")[0].GetRawText(), totals.GetProperty("improvements").GetRawText()));
        Assert.Equal((HttpStatusCode.OK, """{"scores":[{"api":"api-paiement","agents":{"percent":15,"status":"human-only","keptUntil":null},"humans":{"percent":20,"status":"not-ready","keptUntil":null},"contribution":null}],"page":{"number":1,"size":30,"total":1}}"""),
            (listed, statuses.GetRawText()));
    }

    // #1161 AC-01, AC-03, AC-04: what the score lacks for an agent, but what the audit of the same contract tells, for its team space alone.
    [Fact]
    public async Task A_team_space_lists_what_its_contracts_lack_for_an_agent_without_what_their_audit_tells()
    {
        const string Findings = "/api/agent-findings";
        contract = Contract.Replace("/soldes:", "/soldes/{compte}:", StringComparison.Ordinal);
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        await PassAsync(replica);

        var (listed, before) = await replica.SendAsync(HttpMethod.Get, Findings, "GRP-INES");
        var (audited, _) = await replica.SendAsync(HttpMethod.Post, "/api/audits", "GRP-INES");
        var (_, after) = await replica.SendAsync(HttpMethod.Get, Findings, "GRP-INES");
        var (_, other) = await replica.SendAsync(HttpMethod.Get, Findings, "checkout");

        static string[] Criteria(JsonElement answer) => [.. answer.GetProperty("findings").EnumerateArray().Select(finding => finding.GetProperty("criterion").GetString()!)];
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (listed, audited));
        Assert.Equal("""{"apiName":"api-paiement","apiVersion":"1.0.0","criterion":"described-operations","count":1,"places":["GET /soldes/{compte}"]}""", before.GetProperty("findings")[0].GetRawText());
        Assert.Contains("declared-errors", Criteria(before));
        Assert.Equal(Criteria(before).Except(["declared-errors"]), Criteria(after));
        Assert.Empty(Criteria(other));
    }

    // #1014 AC-04, AC-06, AC-08: opening a score counts nothing; a scoring that failed says so until its owner team has it tried again.
    [Fact]
    public async Task Opening_a_score_counts_nothing_and_the_owner_team_restarts_a_scoring_that_failed()
    {
        const string Scoring = "/api/portal/apis/api-paiement/scoring";
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        var (unplanned, _) = await replica.SendAsync(HttpMethod.Get, Scoring, "GRP-INES");
        await PassAsync(replica);
        var (_, scored) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/score", "GRP-INES");

        contract = Contract.Replace("responses:", "summary: Lire le solde, description: Donne le solde du compte de la personne connectée., responses:", StringComparison.Ordinal);
        var (_, opened) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/score", "GRP-INES");
        var (_, done) = await replica.SendAsync(HttpMethod.Get, Scoring, "checkout");
        var tasks = replica.Services.GetRequiredService<IScoringTaskRepository>();
        var task = await tasks.OfAsync(new ApiName("api-paiement"), TestContext.Current.CancellationToken);
        await tasks.WriteAsync(task! with { Progress = task.Progress with { State = ScoringState.Failed } }, TestContext.Current.CancellationToken);
        var (_, failed) = await replica.SendAsync(HttpMethod.Get, Scoring, "GRP-INES");
        var (_, agent) = await replica.SendAsync(HttpMethod.Get, Tool + "?api=api-paiement", "checkout");
        var (restarted, _) = await replica.SendAsync(HttpMethod.Post, Scoring + "/restart", "GRP-INES");
        var (_, again) = await replica.SendAsync(HttpMethod.Get, Scoring, "GRP-INES");

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (unplanned, restarted));
        Assert.Equal(scored.GetRawText(), opened.GetRawText());
        Assert.Equal("""{"version":"1.0.0","state":"done","canRestart":false}""", done.GetRawText());
        Assert.Equal("""{"version":"1.0.0","state":"failed","canRestart":true}""", failed.GetRawText());
        Assert.Equal("""{"version":"1.0.0","state":"failed","canRestart":false}""", agent.GetProperty("scoring").GetRawText());
        Assert.Equal("""{"version":"1.0.0","state":"to-do","canRestart":false}""", again.GetRawText());
    }

    // #982 AC-01, AC-02: what API Foundry MCP asks for the agent of each person, with the token of that person
    [Fact]
    public async Task An_agent_reads_the_status_of_an_API_it_finds_and_what_earns_points_for_a_person_of_its_owner_team_alone()
    {
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        var (_, unscored) = await replica.SendAsync(HttpMethod.Get, "/api/portal/search?q=paiement", "checkout");
        await PassAsync(replica);

        var (_, found) = await replica.SendAsync(HttpMethod.Get, "/api/portal/search?q=paiement", "checkout");
        var (_, owner) = await replica.SendAsync(HttpMethod.Get, Tool + "?api=api-paiement", "GRP-INES");
        var (_, page) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/score", "GRP-INES");
        var (_, other) = await replica.SendAsync(HttpMethod.Get, Tool + "?api=api-paiement", "checkout");
        var (without, nothing) = await replica.SendAsync(HttpMethod.Get, Tool, "checkout");
        var (unknown, none) = await replica.SendAsync(HttpMethod.Get, Tool + "?api=api-inconnue", "checkout");

        Assert.All(unscored.GetProperty("results").EnumerateArray(), result => Assert.Equal("null", result.GetProperty("score").GetRawText()));
        Assert.Equal("""{"agents":{"percent":15,"status":"human-only","keptUntil":null},"humans":{"percent":20,"status":"not-ready","keptUntil":null},"contribution":null}""",
            found.GetProperty("results")[0].GetProperty("score").GetRawText());
        Assert.Equal(page.GetRawText(), owner.GetProperty("score").GetRawText());
        Assert.Equal(("null", "null"), (other.GetProperty("score").GetProperty("improvements").GetRawText(), other.GetProperty("score").GetProperty("agents").GetProperty("criteria").GetRawText()));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, """{"score":null,"scoring":null,"explained":null,"contribution":null}""", """{"score":null,"scoring":null,"explained":null,"contribution":null}"""), (without, unknown, nothing.GetRawText(), none.GetRawText()));
    }

    // #999: the words of the page beside the codes, what to correct for the owner team alone
    [Fact]
    public async Task An_agent_reads_in_words_what_keeps_the_status_lower_and_for_a_person_of_the_owner_team_why_each_criterion_counts_and_what_to_do()
    {
        // Every point for a person, and two servers in clear http that keep the status lower.
        contract = JsonEncodedText.Encode((await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "ContractScore", "quotes-api-1.0.yaml"), TestContext.Current.CancellationToken))
            .Replace("  - url: https://quotes.example.test", "  - url: http://quotes.example.test\n  - url: http://quotes.example.org", StringComparison.Ordinal)).ToString();
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        await PassAsync(replica);

        var (_, owner) = await replica.SendAsync(HttpMethod.Get, Tool + "?api=api-paiement", "GRP-INES");
        var (_, other) = await replica.SendAsync(HttpMethod.Get, Tool + "?api=api-paiement", "checkout");

        string? Told(string criterion, string word) => owner.GetProperty("explained").GetProperty("criteria").EnumerateArray()
            .Single(line => line.GetProperty("criterion").GetString() == criterion).GetProperty(word).GetString();
        Assert.Equal(("Operations with a unique identifier", "The identifier often becomes the name of the agent's tool.", null),
            (Told("unique-identifiers", "name"), Told("unique-identifiers", "why"), Told("unique-identifiers", "toDo")));
        Assert.Equal(("Encrypted connection", "The token travels with every call: without encryption, it can be read.", "Move 2 servers to https"),
            (Told("encrypted-calls", "name"), Told("encrypted-calls", "why"), Told("encrypted-calls", "toDo")));
        // #1020: how each is proven, and the page that cites the proof.
        Assert.Equal(("Defined by a standard", "https://sebastiendegodez.github.io/api-foundry.io/references/contract-points-proofs#rfc-9110"), (Told("encrypted-calls", "proof"), Told("encrypted-calls", "source")));
        Assert.Equal(("Usage, without direct proof", null), (Told("contact", "proof"), Told("contact", "source")));
        // #1006 AC-02 and AC-03: what the grid checks and what a correction looks like, while points are left to earn.
        Assert.Equal(("Each complete server address is in https, except on the machine itself (localhost).", "servers:\n  - url: https://api.example.com/claims/v1"),
            (Told("encrypted-calls", "expected"), Told("encrypted-calls", "example")));
        Assert.Equal((null, null), (Told("unique-identifiers", "expected"), Told("unique-identifiers", "example")));
        Assert.Equal(owner.GetProperty("score").GetProperty("improvements")[0].GetProperty("criterion").GetString(),
            owner.GetProperty("explained").GetProperty("criteria")[0].GetProperty("criterion").GetString());
        const string Limits = """[{"limit":"encrypted-calls","text":"A server is in clear http: “Machine-readable” at best for the agents, “Basic” for the humans."}]""";
        Assert.Equal(Limits, owner.GetProperty("explained").GetProperty("limits").GetRawText());
        Assert.Equal($$"""{"limits":{{Limits}},"criteria":null,"overloads":null}""", other.GetProperty("explained").GetRawText());
        using var client = replica.CreateClient();
        using var inFrench = Proposals.Request(HttpMethod.Get, Tool + "?api=api-paiement", "checkout", null);
        inFrench.Headers.AcceptLanguage.Clear();
        inFrench.Headers.AcceptLanguage.ParseAdd("fr");
        Assert.Contains("Un serveur est en http non chiffré", (await Proposals.SendAsync(client, inFrench)).Body.GetProperty("explained").GetProperty("limits")[0].GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Equal("understand", other.GetProperty("score").GetProperty("agents").GetProperty("families")[0].GetProperty("family").GetString());
    }

    [Fact]
    public async Task The_contract_a_client_is_generated_from_is_unavailable_while_Microcks_holds_none_readable()
    {
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        await PassAsync(replica);
        contract = "- a list";

        var (status, refusal) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/client-contract", "checkout");

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "CatalogueContractUnavailable"), (status, refusal.GetProperty("reason").GetString()));
    }

    // #1007: the document an agent reads of a contract nobody imported, in the shape of the one of the catalogue
    [Fact]
    public async Task An_agent_scores_a_contract_it_corrected_and_nothing_of_it_is_kept()
    {
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        await PassAsync(replica);
        var (_, before) = await replica.SendAsync(HttpMethod.Get, Tool + "?api=api-paiement", "GRP-INES");
        var text = Contract.Replace("\\n", "\n", StringComparison.Ordinal);

        var (same, unchanged) = await replica.SendAsync(HttpMethod.Post, Tool, "checkout", new { contract = text });
        var (_, corrected) = await replica.SendAsync(HttpMethod.Post, Tool, "checkout", new { contract = text.Replace("responses:", "summary: Lire le solde, responses:", StringComparison.Ordinal) });
        var (unreadable, refusal) = await replica.SendAsync(HttpMethod.Post, Tool, "checkout", new { contract = "info: {}" });
        var (empty, _) = await replica.SendAsync(HttpMethod.Post, Tool, "checkout", new { });
        var (leaving, elsewhere) = await replica.SendAsync(HttpMethod.Post, Tool, "checkout", new { contract = text + "  /a: { $ref: './a.yaml' }\n" });
        var (_, events) = await replica.SendAsync(HttpMethod.Post, Tool, "checkout", new { contract = "asyncapi: 3.0.0\nchannels: { claims: {} }\n" });
        var (_, after) = await replica.SendAsync(HttpMethod.Get, Tool + "?api=api-paiement", "GRP-INES");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity, HttpStatusCode.UnprocessableEntity), (same, unreadable, empty));
        Assert.All(["agents", "humans", "improvements"], part =>
            Assert.Equal(before.GetProperty("score").GetProperty(part).GetRawText(), unchanged.GetProperty("score").GetProperty(part).GetRawText()));
        Assert.Equal(before.GetProperty("explained").GetRawText(), unchanged.GetProperty("explained").GetRawText());
        Assert.True(corrected.GetProperty("score").GetProperty("agents").GetProperty("earned").GetInt32() > unchanged.GetProperty("score").GetProperty("agents").GetProperty("earned").GetInt32());
        Assert.Equal(("ContractNotReadable", """["NEITHER_OPENAPI_NOR_ASYNCAPI"]"""), (Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ContractNotSelfContained", """["./a.yaml"]"""), (leaving, Proposals.Refusal(elsewhere), elsewhere.GetProperty("parameters").GetRawText()));
        Assert.Equal("Channels described", events.GetProperty("explained").GetProperty("criteria").EnumerateArray().Single(line => line.GetProperty("criterion").GetString() == "described-channels").GetProperty("name").GetString());
        Assert.Equal(before.GetRawText(), after.GetRawText());
    }

    // #1021 AC-08: what is too heavy, where, and how to lighten it.
    [Fact]
    public async Task An_agent_learns_what_a_contract_makes_it_carry_and_how_to_lighten_it()
    {
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        var text = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "ContractScore", "shipments-api-1.0.yaml"), TestContext.Current.CancellationToken);

        var (_, read) = await replica.SendAsync(HttpMethod.Post, Tool, "checkout", new { contract = text });

        Assert.Equal(
            """[{"correction":"lighten-sends","count":1,"operations":[{"operation":"POST /shipments","sent":{"fields":3,"levels":6},"received":null}]},{"correction":"write-maximum","count":2,"operations":[{"operation":"GET /carriers","sent":null,"received":{"rowTokens":20,"tooManyRows":501,"maximum":null,"suggestedMaximum":100}},{"operation":"GET /shipments","sent":null,"received":{"rowTokens":10,"tooManyRows":1001,"maximum":null,"suggestedMaximum":100}}]},{"correction":"lower-maximum","count":1,"operations":[{"operation":"GET /parcels","sent":null,"received":{"rowTokens":25,"tooManyRows":401,"maximum":1000,"suggestedMaximum":100}}]}]""",
            read.GetProperty("score").GetProperty("overloads").GetRawText());
        Assert.Equal(
            ["Lighten what is too large to send", "Write the maximum of each list", "Lower the maximum of the pages that are too long"],
            read.GetProperty("explained").GetProperty("overloads").EnumerateArray().Select(line => line.GetProperty("toDo").GetString()));
        Assert.Equal("An agent reads the whole page: beyond 10,000 tokens, it answers less well.", read.GetProperty("explained").GetProperty("overloads")[2].GetProperty("why").GetString());
    }

    [Fact]
    public async Task A_deleted_API_shows_no_points_until_it_is_restored()
    {
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        await PassAsync(replica);

        await replica.DeleteAsync();
        var (deleted, _) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/score", "GRP-INES");
        await replica.RestoreAsync();
        var (restored, _) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/score", "GRP-INES");

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.OK), (deleted, restored));
    }

    private static async Task PassAsync(AssignmentsReplica replica)
    {
        await replica.Services.GetRequiredService<ProjectApiOperationsUseCase>()
            .HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
        await ContractScoresModule.FollowingPassOf(replica.Services)(PassId.New(), TestContext.Current.CancellationToken);
    }

    /// <summary>What a Microcks that holds api-paiement alone answers, without an importer nor an example; an error once it holds no contract.</summary>
    private (int Status, string Body) Answer(string target) => target switch
    {
        _ when contract is null => (503, "{}"),
        _ when target.StartsWith("/api/services?page=0", StringComparison.Ordinal) => (200, """[{"id":"s1","name":"api-paiement","version":"1.0.0","type":"REST"}]"""),
        _ when target.StartsWith("/api/services/", StringComparison.Ordinal) => (200, """{"service":{"id":"s1","name":"api-paiement","version":"1.0.0","type":"REST"},"messagesMap":{}}"""),
        "/api/resources/service/s1" => (200, $$"""[{"type":"OPEN_API_SPEC","name":"openapi.yaml","mainArtifact":true,"content":"{{contract}}"}]"""),
        _ => (200, "[]"),
    };
}
