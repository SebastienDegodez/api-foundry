using System.Net;
using System.Net.Http.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Cli;

/// <summary>The host Karim's command line asks (<see cref="DiscoveryTests"/>, <see cref="OperationSchemaTests"/>), signed in as Karim, of checkout-team and
/// loyalty-team, whose shared directory holds the documents of the last pass.</summary>
internal sealed class DiscoveryHost : FoundryHost
{
    private const string LastPass = "2026-12-09T10:40:00+00:00";

    private static readonly DateTimeOffset Seen = At("2026-12-09T10:20:00+00:00");

    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-discovery-");

    /// <summary>The address of the port the system gave the host: a port chosen beforehand may be taken by the time the host starts.</summary>
    public string Address => ClientOptions.BaseAddress.ToString();

    public static async Task<DiscoveryHost> StartedAsync()
    {
        var host = new DiscoveryHost();
        await host.SeedAsync("2.3.0", contract => contract, TestContext.Current.CancellationToken);
        host.UseKestrel(0);
        host.StartServer();
        return host;
    }

    /// <summary>What a pass keeps, acme-payments in this version, whose contract is the one of 2.3.0 with <paramref name="published"/> applied to it.</summary>
    public async Task SeedAsync(string version, Func<string, string> published, CancellationToken cancellationToken)
    {
        var payments = Entry("acme-payments", version, "payments-team", At("2026-12-03T09:00:00+00:00"));
        await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
        [
            payments,
            Entry("checkout-api", "1.8.0", "checkout-team", At("2026-12-01T09:00:00+00:00")).ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), Seen)),
            Entry("geo-referential", "1.3.0", null, At("2026-12-08T09:40:00+00:00")).ObservedAs(TrafficDivergences.Of(new DivergenceCounts(2, 0, 0), Seen)),
            Entry("loyalty-points", "2.0.1", "loyalty-team", At("2026-12-02T09:00:00+00:00")).ObservedAs(TrafficDivergences.Of(new DivergenceCounts(1, 1, 0), Seen)),
        ], At(LastPass)), cancellationToken);
        var contract = await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/foundry-call/acme-payments-2.3.0.yaml"), cancellationToken);
        var described = await new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), null!).OperationsAsync(published(contract), cancellationToken);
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

    /// <summary>The recette of acme-payments, declared by the team that owns it.</summary>
    public async Task DeclareRecetteAsync(string address)
    {
        using var client = new HttpClient();
        await SpaceAdministrators.NameAsync(client, "payments-team", Address);
        using var declaration = ContractApiTest.Request(HttpMethod.Put, Address + "api/portal/apis/acme-payments/recette", "payments-team");
        declaration.Content = JsonContent.Create(new Dictionary<string, string> { ["address"] = address });
        using var declared = await client.SendAsync(declaration, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, declared.StatusCode);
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
