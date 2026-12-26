using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Contract;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// No private record of a team in what the catalogue answers another team (EP-001-S03 AC-04, NFR-02, §11 Isolation),
/// against the shared Microcks of the run, through the .NET host and its projection at start. The space of payments-team
/// holds, written by the real adapters, a dictionary, a note of its memory journal, the detail of the audit of acme-payments
/// in its <c>audits.json</c> and a rejection reason in its decision journal; the test first finds each string there. None
/// of them is in the whole answer the catalogue makes to checkout-team, under each scope, without and with the protocol
/// REST: each answer lists its APIs with the summary of their audit, so that the absence proves something. The answers are
/// a table that the page of an API, its operations and the search join (#534, #535). The space of labelling-team keeps the
/// proposed contract of label-printer, rejected with a reason (EP-001-S15 AC-04): neither the reason nor who rejected it is
/// in any answer of the catalogue, under each state, nor in the page of that proposed contract.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueIsolationApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string CheckoutTeam = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves.</summary>
    private const string GitHub = "http://github.invalid";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>The private records of payments-team, as AC-04 names them, and the detail of the audit of acme-payments.</summary>
    private static readonly string[] Private =
    [
        "montantTTC", "montant toutes taxes comprises", "ne jamais exposer l'IBAN", "valeur fictive non représentative",
        "audit.error-responses", "POST /refunds", "refunds.create", "codeAntiFraudeR12",
    ];

    /// <summary>Every answer of the catalogue to checkout-team, and the API each one lists at least.</summary>
    private static readonly (string Answer, string[] Lists)[] Answers =
    [
        ("?scope=all", ["acme-payments", "checkout-carts", "geo-referential"]),
        ("?scope=all&protocol=REST", ["acme-payments", "checkout-carts", "geo-referential"]),
        ("?scope=mine", ["checkout-carts"]),
        ("?scope=mine&protocol=REST", ["checkout-carts"]),
        ("?scope=common", ["geo-referential"]),
        ("?scope=common&protocol=REST", ["geo-referential"]),
    ];

    /// <summary>
    /// EP-001-S15 AC-04: the reason labelling-team gave when it rejected the proposed contract of label-printer, and who
    /// rejected it; and the answers that list label-printer, an API without contract.
    /// </summary>
    private static readonly string[] Rejection = ["nom de dépôt interne visible dans les exemples", "lea"];

    private static readonly string[] WithoutContract =
    [
        "?state=without-contract", "?state=without-contract&protocol=REST", "?scope=all&state=without-contract", "?state=proposed",
    ];

    private readonly string teamSpaces = Directory.CreateTempSubdirectory("foundry-team-spaces-").FullName;
    private readonly string decisions = Directory.CreateTempSubdirectory("foundry-decisions-").FullName;

    public void Dispose()
    {
        Directory.Delete(teamSpaces, recursive: true);
        Directory.Delete(decisions, recursive: true);
    }

    [Fact]
    public async Task No_private_record_of_payments_team_is_in_any_answer_of_the_catalogue_to_checkout_team()
    {
        var token = TestContext.Current.CancellationToken;
        await HoldThePrivateRecordsOfPaymentsTeam();
        Copy(Simulation("reference/catalogue-without-contract/labelling-team"), Path.Combine(decisions, "labelling-team"));
        Assert.All(Rejection, text => Assert.Contains(text, File.ReadAllText(Directory.GetFiles(Path.Combine(decisions, "labelling-team", "proposed-contracts")).Single()), StringComparison.Ordinal));
        Assert.All(Private, text => Assert.Contains(PrivateTexts(), held => held.Contains(text, StringComparison.Ordinal)));
        infrastructure.ImportAsMainArtifact(Contract("acme-payments-2.3.0-audited.yaml"), "acme-payments-2.3.0.yaml");
        infrastructure.Microcks.ImportAsMainArtifact(Contract("checkout-carts-1.0.0.yaml"));
        infrastructure.Microcks.ImportAsMainArtifact(Contract("geo-referential-1.3.0.yaml"));
        var importers = new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint());
        await importers.DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        await importers.DeclareAsync(GitHub + "/repos/acme/checkout-contracts/contents/checkout-carts-1.0.0.yaml", "checkout-carts", "1.0.0", cancellation: token);
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), teamSpaces, decisions);
        using var client = host.CreateClient();
        await OnceProjected(client, ["acme-payments", "checkout-carts", "geo-referential", "label-printer"], token);

        foreach (var (answer, lists) in Answers)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue + answer, CheckoutTeam);
            using var response = await client.SendAsync(request, token);
            var body = await response.Content.ReadAsStringAsync(token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var apis = JsonNode.Parse(body)?["apis"]?.AsArray() ?? [];
            // geo-referential, which no team owns, is listed without the summary of its audit (A4.2).
            Assert.All(lists, name => Assert.Equal(name == "geo-referential" ? null : Pass, AuditedAt(apis, name)));
            var texts = Texts(JsonNode.Parse(body));
            Assert.All(Private, text => Assert.DoesNotContain(texts, found => found.Contains(text, StringComparison.Ordinal)));
            AssertNoRejection(texts);
        }

        foreach (var answer in WithoutContract)
        {
            var texts = await TextsOf(client, Catalogue + answer, token);
            Assert.Equal(answer != "?state=proposed", texts.Contains("label-printer"));
            AssertNoRejection(texts);
        }

        var proposed = await TextsOf(client, "/api/portal/apis/label-printer/proposed-contract", token);
        Assert.Contains("rejected", proposed);
        AssertNoRejection(proposed);

        // EP-001-S04: the pages of acme-payments and of refunds.create show its contract, which every team reads (the key
        // and the id of refunds.create among them), and no other record of payments-team.
        string[] records = [.. Private.Except(["POST /refunds", "refunds.create"])];
        foreach (var page in (string[])["/api/portal/apis/acme-payments/operations", "/api/portal/apis/acme-payments/operations/refunds.create"])
        {
            var texts = Texts(JsonNode.Parse(await OnceDescribed(client, page, token)));
            Assert.All(records, text => Assert.DoesNotContain(texts, found => found.Contains(text, StringComparison.Ordinal)));
            AssertNoRejection(texts);
        }

        // EP-001-S05 AC-03: the search finds every name of the contract of acme-payments, and no other record of payments-team:
        // each record searched answers, byte for byte, as a term that exists nowhere.
        var refunds = Texts(JsonNode.Parse(await RawOf(client, "/api/portal/search?q=refunds", token)));
        Assert.Contains("refunds.create", refunds);
        Assert.All(records, text => Assert.DoesNotContain(refunds, found => found.Contains(text, StringComparison.Ordinal)));
        var nowhere = await RawOf(client, "/api/portal/search?q=xyzzy", token);
        Assert.Equal("""{"results":[],"total":0}""", nowhere);
        foreach (var record in records)
        {
            Assert.Equal(nowhere, await RawOf(client, "/api/portal/search?q=" + Uri.EscapeDataString(record), token));
        }
    }

    private static async Task<string> RawOf(HttpClient client, string address, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, CheckoutTeam);
        using var response = await client.SendAsync(request, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(token);
    }

    /// <summary>The page once the pass described the operations of the API, or as it last answered when the patience of the test runs out.</summary>
    private static async Task<string> OnceDescribed(HttpClient client, string page, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        var body = string.Empty;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, page, CheckoutTeam);
            using var response = await client.SendAsync(request, token);
            body = await response.Content.ReadAsStringAsync(token);
            if (response.StatusCode == HttpStatusCode.OK && JsonNode.Parse(body)?["operations"]?.AsArray().Count > 0)
            {
                return body;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
        Assert.Fail("the page " + page + " was not described in time: " + body);
        return body;
    }

    /// <summary>Neither the reason of the rejection of label-printer nor who rejected it: a text equal to the name, or holding the reason.</summary>
    private static void AssertNoRejection(List<string> texts)
    {
        Assert.DoesNotContain(texts, found => found.Contains(Rejection[0], StringComparison.Ordinal));
        Assert.DoesNotContain(Rejection[1], texts);
    }

    private static async Task<List<string>> TextsOf(HttpClient client, string address, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, CheckoutTeam);
        using var response = await client.SendAsync(request, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Texts(JsonNode.Parse(await response.Content.ReadAsStringAsync(token)));
    }

    /// <summary>
    /// The team folders of the tests, with a dictionary of payments-team; its memory note, the audit of acme-payments with
    /// its ruleset and a rejection reason in the folder of its decisions, each written by the adapter that keeps it.
    /// </summary>
    private async Task HoldThePrivateRecordsOfPaymentsTeam()
    {
        Copy(SharedInfrastructure.Simulation("team-spaces"), teamSpaces);
        File.WriteAllText(
            Path.Combine(teamSpaces, PaymentsTeam.Value, ".foundry", "dictionaries", "montants.yaml"),
            "montantTTC:\n  - montant toutes taxes comprises\ncodeAntiFraudeR12:\n  - règle antifraude R12\n");
        await new FileMemoryJournal(decisions).RecordAsync(
            PaymentsTeam, MemoryEntry.Confirmed(LearnedValue.Named("note", "ne jamais exposer l'IBAN")!, "proposal-1"), "ines", TestContext.Current.CancellationToken);
        await new FileDecisionJournal(decisions).RecordAsync(PaymentsTeam, new ProposalItemDecided(
            new DecidedItem(new ProposalId("proposal-1"), new ReviewItemKey(new OperationKey("refunds.create"), new ItemName("refund-1"))),
            new Ruling(new Verdict(VerdictKind.Rejected, new DecisionReason("valeur fictive non représentative")), new DecisionStamp(new Reviewer("ines"), Pass))), TestContext.Current.CancellationToken);
        var ruleset = (await new TeamAuditRuleChoices(new TeamSpaceAuditRules(new FileSystemTeamAuditRules(teamSpaces)))
            .OfAsync(PaymentsTeam, TestContext.Current.CancellationToken)).RulesetOf(PaymentsTeam);
        var audit = new AuditContractUseCase(new YamlContractOutlines(), ruleset)
            .Audit(new ContractOrigin(SourceKind.Microcks, "acme-payments-2.3.0.yaml"), File.ReadAllText(Contract("acme-payments-2.3.0-audited.yaml")));
        await new FileContractAudits(decisions).ReplaceAsync(PaymentsTeam, SourceKind.Microcks, null, [new ContractAudited(audit, Pass)], TestContext.Current.CancellationToken);
    }

    /// <summary>Every text the space of payments-team holds: its files as written, and the texts of its JSON documents unescaped.</summary>
    private List<string> PrivateTexts() =>
    [
        .. Directory.EnumerateFiles(Path.Combine(teamSpaces, PaymentsTeam.Value), "*", SearchOption.AllDirectories).Select(File.ReadAllText),
        .. Directory.EnumerateFiles(Path.Combine(decisions, PaymentsTeam.Value), "*.json*").SelectMany(file =>
            File.ReadAllLines(file).Where(line => line.Length > 0).SelectMany(line => Texts(JsonNode.Parse(line)))),
        .. Texts(JsonNode.Parse(File.ReadAllText(Path.Combine(decisions, PaymentsTeam.Value, "audits.json")))),
    ];

    private static DateTimeOffset? AuditedAt(JsonArray apis, string name) =>
        apis.FirstOrDefault(api => api?["name"]?.GetValue<string>() == name)?["audit"]?["auditedAt"]?.GetValue<DateTimeOffset>();

    /// <summary>Every text of a JSON answer, its names and its values, unescaped.</summary>
    private static List<string> Texts(JsonNode? node) => node switch
    {
        JsonObject fields => [.. fields.SelectMany(field => (List<string>)[field.Key, .. Texts(field.Value)])],
        JsonArray items => [.. items.SelectMany(Texts)],
        JsonValue value => [value.ToString()],
        _ => [],
    };

    private static string Contract(string file) => Simulation("reference/api-catalogue/" + file);

    private static string Simulation(string path) => SharedInfrastructure.Simulation(path);

    private static void Copy(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var copy = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
    }

    /// <summary>Waits until the projection at start of the host lists these APIs, or the patience of the test runs out.</summary>
    private static async Task OnceProjected(HttpClient client, string[] names, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, CheckoutTeam);
            using var response = await client.SendAsync(request, token);
            var listed = response.StatusCode == HttpStatusCode.OK && (await ContractApiTest.Body(response)).TryGetProperty("apis", out var apis)
                ? apis.EnumerateArray().Select(api => api.GetProperty("name").GetString()).ToList()
                : [];
            if (names.All(listed.Contains))
            {
                return;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team and that of
    /// checkout-carts to checkout-team, its team folders and its decisions those the test wrote; its clock fixed at the pass.
    /// </summary>
    private sealed class CatalogueHost(string url, string teamSpaces, string decisions) : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Pass))));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github.url"] = GitHub,
            ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts,checkout-team=acme/checkout-contracts",
            ["foundry.team-spaces.directory"] = teamSpaces,
            ["foundry.decisions.directory"] = decisions,
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
