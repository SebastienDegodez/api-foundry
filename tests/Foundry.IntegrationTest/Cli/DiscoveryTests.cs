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

        Assert.Equal((1, string.Empty, "geo-referential n'a pas de propriétaire connu : elle n'est pas appelable tant qu'aucune équipe ne la possède\n"), (run.ExitCode, run.Output, run.Errors));
    }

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
