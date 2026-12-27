using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry apis</c> and <c>foundry call &lt;api&gt;</c> without operation (FR-501): the command line asks a Foundry host
/// started on a real port, signed in as Karim, of checkout-team and loyalty-team. The host reads the documents a last pass kept
/// in its shared directory: checkout-api, loyalty-points, geo-referential which no team owns, and acme-payments of
/// payments-team with the 14 operations of its contract (tests/Resources/reference/foundry-call); Microcks is at an address
/// where nothing answers, as the command line never reads it.
/// </summary>
public sealed class DiscoveryTests
{
    private const string LastPass = "2026-12-09T10:40:00+00:00";

    // Walking skeleton of S1_Karim liste ses API, celles sans propriétaire, puis toutes, avec leur équipe, leur version et leurs écarts datés (AC-01)
    [Theory]
    [InlineData("--mine",
        "checkout-api v1.8.0 · REST · checkout-team · 0 écart contrat / trafic · vu le 2026-12-09 à 10:20 UTC\n"
        + "loyalty-points v2.0.1 · REST · loyalty-team · 2 écarts contrat / trafic dont 1 cassant · vu le 2026-12-09 à 10:20 UTC\n"
        + "2 API · catalogue lu le 2026-12-09 à 10:40 UTC\n")]
    [InlineData("--unowned",
        "geo-referential v1.3.0 · REST · sans propriétaire · importée le 2026-12-08 à 09:40 UTC\n"
        + "1 API · catalogue lu le 2026-12-09 à 10:40 UTC\n")]
    [InlineData("--all",
        "acme-payments v2.3.0 · REST · payments-team · pas de trafic observé\n"
        + "checkout-api v1.8.0 · REST · checkout-team · 0 écart contrat / trafic · vu le 2026-12-09 à 10:20 UTC\n"
        + "geo-referential v1.3.0 · REST · sans propriétaire · importée le 2026-12-08 à 09:40 UTC\n"
        + "loyalty-points v2.0.1 · REST · loyalty-team · 2 écarts contrat / trafic dont 1 cassant · vu le 2026-12-09 à 10:20 UTC\n"
        + "4 API · catalogue lu le 2026-12-09 à 10:40 UTC\n")]
    public async Task Karim_lists_the_APIs_of_the_scope_he_chooses(string scope, string listed)
    {
        using var host = await StartedAsync();

        var run = await CliRun.In(Variables(host), "apis", scope);

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal((listed, string.Empty), (run.Output, run.Errors));
    }

    // AC-02
    [Fact]
    public async Task Without_operation_foundry_call_lists_the_14_operations_of_acme_payments_by_group()
    {
        using var host = await StartedAsync();

        var run = await CliRun.In(Variables(host), "call", "acme-payments");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal(
            """
            acme-payments v2.3.0 · 14 opérations
            paiements
              payments.list
              payments.create (amount, currency)
              payments.get (paymentId)
              payments.capture (paymentId, amount)
              payments.cancel (paymentId)
            remboursements
              refunds.list (paymentId)
              refunds.create (paymentId, amount, currency, reason)
              refunds.get (refundId)
              refunds.cancel (refundId)
            moyens de paiement
              paymentMethods.list
              paymentMethods.create (methodId, kind, [label])
              paymentMethods.get (methodId)
              paymentMethods.delete (methodId)
              paymentMethods.update (methodId, methodId, kind, [label])

            """.ReplaceLineEndings("\n"), run.Output);
        Assert.Equal(string.Empty, run.Errors);
    }

    // AC-03: with an operation, without one, as a line or as JSON, an API private to another team and one kept for a partner
    // answer byte for byte as one that does not exist, but for the name typed.
    [Theory]
    [InlineData("refunds.create", "pay_31Fz9c")]
    [InlineData("refunds.create", "pay_31Fz9c", "--json")]
    [InlineData]
    [InlineData("--json")]
    public async Task An_API_out_of_the_view_of_Karim_is_refused_as_one_that_does_not_exist(params string[] typed)
    {
        using var host = await StartedAsync();
        await host.MakePrivateAsync("acme-payments", "payments-team");

        var runs = new List<CliRun>();
        foreach (var api in new[] { "acme-paiments", "acme-payments--lumen-bank", "acme-payments" })
        {
            var run = await CliRun.In(Variables(host), ["call", api, .. typed]);
            runs.Add(run with { Output = run.Output.Replace("\"api\":\"" + api + "\"", "\"api\":\"?\"", StringComparison.Ordinal) });
        }

        Assert.Single(runs.Distinct());
        Assert.Equal(1, runs[0].ExitCode);
        Assert.StartsWith("API inconnue", typed.Contains("--json") ? Message(runs[0].Output) : runs[0].Errors, StringComparison.Ordinal);
        Assert.DoesNotContain("acme-p", runs[0].Described, StringComparison.Ordinal);
    }

    // Nothing tells Karim that an API is hidden from him: no line, no count, in any scope.
    [Theory]
    [InlineData("--all")]
    [InlineData("--unowned")]
    [InlineData("--mine")]
    public async Task An_API_private_to_another_team_changes_no_list(string scope)
    {
        using var host = await StartedAsync();
        await host.MakePrivateAsync("acme-payments", "payments-team");

        var line = await CliRun.In(Variables(host), "apis", scope);
        var json = await CliRun.In(Variables(host), "apis", scope, "--json");

        Assert.Equal(line.Output.Split('\n').Length - 2, Count(json.Output));
        Assert.DoesNotContain("acme-payments", line.Described + json.Described, StringComparison.Ordinal);
        Assert.DoesNotContain("4 API", line.Output, StringComparison.Ordinal);
    }

    // The unowned API is discovered, not its operations: it is not called until a team owns it (A4.2).
    [Fact]
    public async Task The_operations_of_an_API_no_team_owns_are_not_listed()
    {
        using var host = await StartedAsync();

        var run = await CliRun.In(Variables(host), "call", "geo-referential");

        Assert.Equal((1, string.Empty, "geo-referential n'a pas de propriétaire\n"), (run.ExitCode, run.Output, run.Errors));
    }

    // A4.2: the command line, the JSON the tool search_apis gives an agent, the page and the Markdown say the same four facts and
    // that no team owns it, nothing else of what the pass kept: neither its divergences nor its operations.
    [Fact]
    public async Task An_API_no_team_owns_has_the_same_four_facts_for_the_command_line_the_agents_and_the_pages()
    {
        using var host = await StartedAsync();
        using var client = new HttpClient();

        var line = await CliRun.In(Variables(host), "apis", "--unowned");
        var found = await Read(client, host, "api/portal/search?q=geo-referential");
        var page = await Read(client, host, "api/portal/apis/geo-referential/operations");
        var markdown = await Read(client, host, "api/portal/apis/geo-referential/context.md");
        var index = await Read(client, host, "llms.txt");

        Assert.StartsWith("geo-referential v1.3.0 · REST · sans propriétaire · importée le 2026-12-08 à 09:40 UTC\n", line.Output, StringComparison.Ordinal);
        Assert.Equal(
            """{"results":[{"kind":"api","api":"geo-referential","version":"1.3.0","owner":{"kind":"common","teams":[]},"operation":null,"field":null,"divergences":null,"protocol":"REST","importedAt":"2026-12-08T09:40:00+00:00","score":null}],"total":1}""",
            found.Body);
        using var read = JsonDocument.Parse(page.Body);
        Assert.Equal(
            ["importedAt 2026-12-08T09:40:00+00:00", "name geo-referential", """owner {"kind":"common","teams":[]}""", "protocol REST", "version 1.3.0"],
            read.RootElement.EnumerateObject().Where(Says).Select(field => field.Name + " " + field.Value).Order(StringComparer.Ordinal));
        Assert.Equal(
            """
            ## API

            Texte du contrat :

            ```text
            geo-referential
            Sans propriétaire · version 1.3.0
            ```

            Protocole : REST

            importée le 2026-12-08 à 09:40 UTC

            """, markdown.Body[markdown.Body.IndexOf("## API", StringComparison.Ordinal)..]);
        Assert.Contains("geo-referential", index.Body, StringComparison.Ordinal);
    }

    // A4.2: no other address gives its detail; each refuses for the same reason, which names the API.
    [Theory]
    [InlineData("api/portal/apis/geo-referential/changes")]
    [InlineData("api/portal/apis/geo-referential/client-contract")]
    [InlineData("api/portal/apis/geo-referential/operations/refunds.create")]
    [InlineData("api/portal/apis/geo-referential/operations/refunds.create/context.md")]
    public async Task No_address_gives_the_detail_of_an_API_no_team_owns(string address)
    {
        using var host = await StartedAsync();
        using var client = new HttpClient();

        var (status, body) = await Read(client, host, address);

        using var refusal = JsonDocument.Parse(body);
        Assert.Equal((HttpStatusCode.Forbidden, "ApiWithoutOwner"), (status, refusal.RootElement.GetProperty("reason").GetString()));
        Assert.Equal("geo-referential n'a pas de propriétaire", refusal.RootElement.GetProperty("detail").GetString());
    }

    // FR-106: its name is found, never an operation nor a field of it.
    [Fact]
    public async Task The_operations_and_fields_of_an_API_no_team_owns_are_not_found()
    {
        using var host = await StartedAsync();
        using var client = new HttpClient();

        var (_, body) = await Read(client, host, "api/portal/search?q=refund");

        Assert.Contains("acme-payments", body, StringComparison.Ordinal);
        Assert.DoesNotContain("geo-referential", body, StringComparison.Ordinal);
    }

    /// <summary>What an agent of Karim, of checkout-team, reads in French at this address of the host.</summary>
    private static async Task<(HttpStatusCode Status, string Body)> Read(HttpClient client, DiscoveryHost host, string address)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, host.Address + address, "checkout-team");
        request.Headers.AcceptLanguage.ParseAdd("fr");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>Whether a field of the page says something: neither null, nor false, nor empty, whatever it nests.</summary>
    private static bool Says(JsonProperty field) => field.Value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.False => false,
        JsonValueKind.Array => field.Value.GetArrayLength() > 0,
        JsonValueKind.Object => field.Value.EnumerateObject().Any(Says),
        _ => true,
    };

    private static string Message(string document)
    {
        using var read = JsonDocument.Parse(document);
        return read.RootElement.GetProperty("refusal").GetProperty("message").GetString()!;
    }

    private static int Count(string document)
    {
        using var read = JsonDocument.Parse(document);
        return read.RootElement.GetProperty("apis").GetArrayLength();
    }

    private static Dictionary<string, string> Variables(DiscoveryHost host) => new() { ["LANG"] = "fr_FR.UTF-8", ["FOUNDRY_URL"] = host.Address };

    private static async Task<DiscoveryHost> StartedAsync()
    {
        var host = new DiscoveryHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        host.UseKestrel(0);
        host.StartServer();
        return host;
    }

    /// <summary>The host Karim's command line asks, whose shared directory holds the documents of the last pass.</summary>
    private sealed class DiscoveryHost : FoundryHost
    {
        private static readonly DateTimeOffset Seen = At("2026-12-09T10:20:00+00:00");

        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-discovery-");

        /// <summary>The address of the port the system gave the host: a port chosen beforehand may be taken by the time the host starts.</summary>
        public string Address => ClientOptions.BaseAddress.ToString();

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            var payments = Entry("acme-payments", "2.3.0", "payments-team", At("2026-12-03T09:00:00+00:00"));
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
            [
                payments,
                Entry("checkout-api", "1.8.0", "checkout-team", At("2026-12-01T09:00:00+00:00")).ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), Seen)),
                Entry("geo-referential", "1.3.0", null, At("2026-12-08T09:40:00+00:00")).ObservedAs(TrafficDivergences.Of(new DivergenceCounts(2, 0, 0), Seen)),
                Entry("loyalty-points", "2.0.1", "loyalty-team", At("2026-12-02T09:00:00+00:00")).ObservedAs(TrafficDivergences.Of(new DivergenceCounts(1, 1, 0), Seen)),
            ], At(LastPass)), cancellationToken);
            var contract = await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/foundry-call/acme-payments-2.3.0.yaml"), cancellationToken);
            var described = await new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), null!).OperationsAsync(contract, cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(payments.Api.Identity, described!, new OperationsTraffic(At(LastPass), []), [], cancellationToken);
            // The detail of the API no team owns, that Foundry keeps and gives nobody.
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(ApiIdentity.Of("geo-referential", "1.3.0"), described!, new OperationsTraffic(At(LastPass), []), [], cancellationToken);
        }

        public async Task MakePrivateAsync(string api, string team)
        {
            using var client = new HttpClient();
            await SpaceAdministrators.NameAsync(client, team, Address);
            using var choice = ContractApiTest.Request(HttpMethod.Put, Address + "api/portal/apis/" + api + "/visibility", team);
            choice.Content = JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "private" });
            using var chosen = await client.SendAsync(choice, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, chosen.StatusCode);
        }

        protected override string? Groups => "checkout-team,loyalty-team";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.microcks.url"] = "http://127.0.0.1:" + ClientGenerateTests.FreePort(),
            ["foundry.microcks.timeout"] = "1s",
            ["foundry.catalogue.projection-interval"] = "PT0S",
        };

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }

        private static CatalogueEntry Entry(string name, string version, string? team, DateTimeOffset importedAt) => new(
            new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest),
            new ApiImport(team is null ? ApiOwner.Common() : ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(importedAt)));

        private static DateTimeOffset At(string text) => DateTimeOffset.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
    }
}
