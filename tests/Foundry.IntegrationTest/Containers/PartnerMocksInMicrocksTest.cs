using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.IntegrationTest.Api;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerMocks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The mocks of the partner companies as a real Microcks serves them (EP-006-S04, FR-604, FR-602, NFR-07): the host writes them
/// every second from what the catalogue kept, proposes them to the sandbox repository (<see cref="SandboxFolder"/>), whose CI
/// runs the very commands of the delivered workflow; the partner calls Microcks directly. Every request Foundry sends to
/// Microcks goes through <see cref="MicrocksRelay"/>: only GET is ever sent. The delay of 15 minutes is proven with the clock
/// of <c>partner-mocks.feature</c>, not here. The internal mock holds the same contract under a name of its own, so that the
/// acme-payments other tests import stays as it is.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class PartnerMocksInMicrocksTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Lumen = "acme-payments--lumen-bank";
    private const string Norda = "acme-payments--norda-bank";
    private const string Internal = "acme-payments-interne";
    private const string Tab = "/api/portal/apis/acme-payments";
    private const string Team = "payments-team";
    private const string Risk = "internalRiskScore";
    private static readonly HttpClient Caller = new();

    // AC-02, AC-03, AC-04 and the technical notes: one version served, the masks kept.
    [Fact]
    public async Task S2_The_mock_of_Lumen_Bank_serves_neither_a_masked_field_nor_a_masked_operation_nor_a_former_version()
    {
        using var relay = new MicrocksRelay(Microcks);
        using var sandbox = new SandboxFolder(Ci(Microcks));
        using var host = new MocksHost(relay.Address, sandbox);
        using var ines = await PreparedAsync(host, sandbox);
        ImportInternal();
        await MaskAsync(ines, """{"operation":"GET /payments/{id}","field":{"place":"response","status":"200","path":"internalRiskScore"},"masked":true}""");
        await SendAsync(ines, HttpMethod.Put, Tab + "/partners/lumen-bank");

        Assert.Equal(("2.3.0", 14, 12), await ImportedAsync(ines, sandbox, "lumen-bank", "2.3.0", 14));
        var (status, payment) = await CallAsync(HttpMethod.Get, Lumen, "2.3.0", "/payments/pay_31Fz9c");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("pay_31Fz9c", JsonNode.Parse(payment)!["id"]!.GetValue<string>());
        Assert.DoesNotContain(Risk, payment, StringComparison.Ordinal);
        Assert.Contains(Risk, (await CallAsync(HttpMethod.Get, Internal, "2.3.0", "/payments/pay_31Fz9c")).Body, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await CallAsync(HttpMethod.Post, Lumen, "2.3.0", "/refunds", """{"payment":"pay_1mCap","amount":999999}""")).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await CallAsync(HttpMethod.Delete, Lumen, "2.3.0", "/methods/pm_8Wd2Kc")).Status);
        Assert.All([Risk, Team, "acme.example"], told => Assert.DoesNotContain(told, ResourcesOf(Lumen), StringComparison.OrdinalIgnoreCase));

        await MaskAsync(ines, """{"operation":"DELETE /methods/{id}","masked":true}""");

        Assert.Equal(("2.3.0", 13, 11), await ImportedAsync(ines, sandbox, "lumen-bank", "2.3.0", 13));
        var nowhere = await CallAsync(HttpMethod.Delete, Lumen, "2.3.0", "/purge/pm_8Wd2Kc");
        Assert.Equal(HttpStatusCode.NotFound, nowhere.Status);
        Assert.Equal(nowhere, await CallAsync(HttpMethod.Delete, Lumen, "2.3.0", "/methods/pm_8Wd2Kc"));

        await host.ServeAsync("2.4.0");

        Assert.Equal(("2.4.0", 13, 11), await ImportedAsync(ines, sandbox, "lumen-bank", "2.4.0", 13));
        Assert.Equal(HttpStatusCode.NotFound, (await CallAsync(HttpMethod.Get, Lumen, "2.3.0", "/payments/pay_31Fz9c")).Status);
        Assert.Equal(HttpStatusCode.OK, (await CallAsync(HttpMethod.Get, Lumen, "2.4.0", "/payments/pay_31Fz9c")).Status);

        await SendAsync(ines, HttpMethod.Delete, Tab + "/partners/lumen-bank");
        await GoneAsync(ines, sandbox, "lumen-bank");
        Assert.NotEmpty(relay.Requests);
        Assert.All(relay.Requests, request => Assert.StartsWith("GET ", request, StringComparison.Ordinal));
    }

    // AC-05: the mock of one partner is removed, that of the other and every other service stay.
    [Fact]
    public async Task S5_Closing_to_Lumen_Bank_removes_its_mock_alone()
    {
        using var relay = new MicrocksRelay(Microcks);
        using var sandbox = new SandboxFolder(Ci(Microcks));
        using var host = new MocksHost(relay.Address, sandbox);
        using var ines = await PreparedAsync(host, sandbox);
        ImportInternal();
        var others = await OthersAsync();
        await SendAsync(ines, HttpMethod.Put, Tab + "/partners/lumen-bank");
        await SendAsync(ines, HttpMethod.Put, Tab + "/partners/norda-bank");
        await ImportedAsync(ines, sandbox, "lumen-bank", "2.3.0", 14);
        await ImportedAsync(ines, sandbox, "norda-bank", "2.3.0", 14);

        await SendAsync(ines, HttpMethod.Delete, Tab + "/partners/lumen-bank");

        await GoneAsync(ines, sandbox, "lumen-bank");
        var removed = await CallAsync(HttpMethod.Get, Lumen, "2.3.0", "/payments/pay_31Fz9c");
        Assert.Equal(HttpStatusCode.NotFound, removed.Status);
        Assert.Equal(HttpStatusCode.OK, (await CallAsync(HttpMethod.Get, Norda, "2.3.0", "/payments/pay_31Fz9c")).Status);
        Assert.Equal(HttpStatusCode.OK, (await CallAsync(HttpMethod.Get, Internal, "2.3.0", "/payments/pay_31Fz9c")).Status);
        Assert.Contains(Internal, others.Keys);
        Assert.Equal(others, await OthersAsync());
        Assert.DoesNotContain(await sandbox.FilesAsync(), path => path.Contains(Lumen, StringComparison.Ordinal));

        await SendAsync(ines, HttpMethod.Delete, Tab + "/partners/norda-bank");
        await GoneAsync(ines, sandbox, "norda-bank");
        Assert.All(relay.Requests, request => Assert.StartsWith("GET ", request, StringComparison.Ordinal));
    }

    // The import with the service account of the CI, on a Microcks that Keycloak protects: the role user reads and cannot
    // import; with manager besides, it imports, imports nothing twice, and removes. No secret is ever printed.
    [Fact]
    public async Task The_import_signs_in_with_the_least_account_that_may_import_and_prints_no_secret()
    {
        var microcks = (await infrastructure.ProtectedMicrocksAsync(Token)).GetHttpEndpoint();
        using var relay = new MicrocksRelay(microcks);
        using var reader = await FilledSandbox.OfAsync(Ci(relay.Address, "foundry-reader"));
        using var importer = await FilledSandbox.OfAsync(Ci(relay.Address, "sandbox-ci"));

        var refused = await Assert.ThrowsAnyAsync<Exception>(reader.MinuteAsync);
        Assert.Contains("an import in Microcks was answered 403", refused.Message, StringComparison.Ordinal);
        await importer.MinuteAsync();
        Assert.Contains("imported " + Lumen, importer.Log, StringComparison.Ordinal);
        var writes = relay.Requests.Count(IsWrite);
        await importer.ImportAgainAsync();
        Assert.Equal(writes, relay.Requests.Count(IsWrite));
        await importer.RemoveAsync("mocks/" + Lumen);
        await importer.MinuteAsync();

        Assert.Contains("removed " + Lumen, importer.Log, StringComparison.Ordinal);
        Assert.All([refused.Message, importer.Log], log => Assert.All(["-secret", "eyJ"], secret => Assert.DoesNotContain(secret, log, StringComparison.Ordinal)));
    }

    private static bool IsWrite(string request) => !request.StartsWith("GET ", StringComparison.Ordinal);

    private Uri Microcks => infrastructure.Microcks.GetHttpEndpoint();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The variables of the import, told as GitHub Actions tells them: a command of the runner would show a secret in the log too.</summary>
    private static Dictionary<string, string> Ci(Uri microcks) => new() { ["MICROCKS_URL"] = microcks.ToString(), ["GITHUB_ACTIONS"] = "true" };

    private Dictionary<string, string> Ci(Uri microcks, string account) => new(Ci(microcks))
    {
        ["MICROCKS_TOKEN_URL"] = new Uri(new Uri(infrastructure.Keycloak.GetBaseAddress()), "realms/microcks/protocol/openid-connect/token").ToString(),
        ["MICROCKS_CLIENT_ID"] = account,
        ["MICROCKS_CLIENT_SECRET"] = account + "-secret",
    };

    /// <summary>The repository declared by an administrator and its workflow merged by a person, Inès administering the space of the owner team.</summary>
    private static async Task<HttpClient> PreparedAsync(MocksHost host, SandboxFolder sandbox)
    {
        await sandbox.CreateAsync();
        await host.ServeAsync("2.3.0");
        var client = host.CreateClient();
        await SpaceAdministrators.NameAsync(client, Team);
        var (status, body) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sandbox-repository", "foundry-admins", new { repository = "acme-org/sandbox" }));
        Assert.True(status == HttpStatusCode.OK, body.ToString());
        await UntilAsync(sandbox.MergeWorkflowAsync, () => Task.FromResult("the workflow is not proposed"));
        return client;
    }

    private static async Task SendAsync(HttpClient client, HttpMethod method, string path, object? content = null)
    {
        var (status, body) = await Proposals.SendAsync(client, Proposals.Request(method, path, Team, content));
        Assert.True(status == HttpStatusCode.OK, body.ToString());
    }

    private static Task MaskAsync(HttpClient client, string mask) => SendAsync(client, HttpMethod.Put, Tab + "/partner-masks", JsonNode.Parse(mask));

    /// <summary>What the tab tells of the mock once it is told imported in this version, with that many operations.</summary>
    private static async Task<(string? Version, int Operations, int Examples)> ImportedAsync(HttpClient client, SandboxFolder sandbox, string company, string version, int operations)
    {
        (string? Version, int Operations, int Examples) served = default;
        await UntilAsync(async () =>
        {
            await sandbox.MinuteAsync();
            if (await MockOfAsync(client, company) is not { } mock || mock.GetProperty("standing").GetString() != "imported")
            {
                return false;
            }

            var told = mock.GetProperty("served");
            served = (told.GetProperty("version").GetString(), told.GetProperty("operations").GetInt32(), told.GetProperty("examples").GetInt32());
            return (served.Version, served.Operations) == (version, operations);
        }, async () => await MockOfAsync(client, company) + "\n" + sandbox.Log);
        return served;
    }

    private static Task GoneAsync(HttpClient client, SandboxFolder sandbox, string company) => UntilAsync(async () =>
    {
        await sandbox.MinuteAsync();
        return await MockOfAsync(client, company) is null;
    }, async () => await MockOfAsync(client, company) + "\n" + sandbox.Log);

    private static async Task<JsonElement?> MockOfAsync(HttpClient client, string company)
    {
        var (status, body) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, Tab + "/partner-mocks"));
        Assert.Equal(HttpStatusCode.OK, status);
        return body.GetProperty("mocks").EnumerateArray().Where(mock => mock.GetProperty("company").GetString() == company).Select(mock => (JsonElement?)mock).SingleOrDefault();
    }

    private static async Task UntilAsync(Func<Task<bool>> reached, Func<Task<string>> told)
    {
        var until = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(60);
        while (!await reached())
        {
            Assert.True(DateTimeOffset.UtcNow < until, await told());
            await Task.Delay(200, Token);
        }
    }

    private async Task<(HttpStatusCode Status, string Body)> CallAsync(HttpMethod method, string mock, string version, string path, string? body = null)
    {
        using var request = new HttpRequestMessage(method, new Uri(Microcks, $"rest/{mock}/{version}{path}"));
        request.Content = body is null ? null : new StringContent(body, Encoding.UTF8, "application/json");
        using var answer = await Caller.SendAsync(request, Token);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync(Token));
    }

    /// <summary>Every service but the mocks of the partners, by name and version, with the instant of its last change.</summary>
    private async Task<SortedDictionary<string, string>> OthersAsync() => new((await ServicesAsync())
        .Where(service => !service["name"]!.GetValue<string>().Contains("--", StringComparison.Ordinal))
        .GroupBy(service => service["name"]!.GetValue<string>())
        .ToDictionary(named => named.Key, named => string.Join(',', named.Select(service => service["version"] + "@" + service["metadata"]!["lastUpdate"]).Order(StringComparer.Ordinal))));

    private async Task<IReadOnlyList<JsonNode>> ServicesAsync() =>
        [.. JsonNode.Parse(await Caller.GetStringAsync(new Uri(Microcks, "api/services?page=0&size=1000"), Token))!.AsArray().Select(service => service!)];

    private string ResourcesOf(string mock)
    {
        var id = ServicesAsync().GetAwaiter().GetResult().Single(service => service["name"]!.GetValue<string>() == mock)["id"];
        return Caller.GetStringAsync(new Uri(Microcks, "api/resources/service/" + id), Token).GetAwaiter().GetResult();
    }

    /// <summary>The internal mock: the same contract, its examples beside, under a name no other test reads.</summary>
    private void ImportInternal()
    {
        var folder = Directory.CreateTempSubdirectory("foundry-internal-mock-");
        try
        {
            var reference = Path.Combine(AppContext.BaseDirectory, "PartnerMocks", "reference");
            var contract = Path.Combine(folder.FullName, Internal + ".yaml");
            File.WriteAllText(contract, File.ReadAllText(Path.Combine(reference, "acme-payments-2.3.0.yaml")).Replace("title: acme-payments\n", $"title: {Internal}\n", StringComparison.Ordinal));
            var examples = Path.Combine(folder.FullName, Internal + ".examples.yaml");
            File.WriteAllText(examples, $"apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata: {{name: {Internal}, version: 2.3.0}}\noperations: "
                + JsonNode.Parse(File.ReadAllText(Path.Combine(reference, "examples.json")))!.ToJsonString() + "\n");
            infrastructure.Microcks.ImportAsMainArtifact(contract);
            infrastructure.Microcks.ImportAsSecondaryArtifact(examples);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>The host on Microcks behind the relay, the pass of the partners every second, the sandbox repository in a folder.</summary>
    private sealed class MocksHost(Uri microcks, SandboxFolder sandbox) : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-partner-mocks-");

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.microcks.url"] = microcks.ToString().TrimEnd('/'),
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.catalogue.projection-interval"] = "PT0S",
            ["foundry.catalogue.partner-projection-interval"] = "PT1S",
            ["foundry.partners"] = "lumen-bank,norda-bank",
            ["foundry.partner.lumen-bank.name"] = "Lumen Bank",
            ["foundry.partner.lumen-bank.issuer"] = "https://id.lumenbank.example",
            ["foundry.partner.norda-bank.name"] = "Norda Bank",
            ["foundry.partner.norda-bank.issuer"] = "https://id.nordabank.example",
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            // The same instance behind both ports, given and not built by the host, which disposes only what it builds.
            builder.ConfigureTestServices(services => services
                .AddSingleton<ISandboxRepositoryForgeGateway>(sandbox).AddSingleton<ISandboxRepositoryStateGateway>(sandbox));
        }

        /// <summary>payments-team published this version: the pass of the catalogue kept it, its contract and its verified examples.</summary>
        internal async Task ServeAsync(string version)
        {
            var api = ApiIdentity.Of("acme-payments", version);
            var now = DateTimeOffset.UtcNow;
            var text = MockTrialExamples.Contract(version);
            var described = await new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance).OperationsAsync(text, Token);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(api, described! with { Text = text }, new OperationsTraffic(now, []), MockTrialExamples.Requests, Token);
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of([
                new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(Team)]), new ImportDate(null)))
                    .ExaminedAs(ApiExamples.Of(MockTrialExamples.Requests.Select(example => Reviewed(example, now)))),
            ], now), Token);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }

        private static DeliveredApiExample Reviewed(ImportedExampleRequest example, DateTimeOffset now) => new(example.ExampleOf(),
            new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", example.Response!.Status), new ValueList<string>(["contract"])),
                new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Lucas", now.AddDays(-1)), now.AddDays(-1)), new ExampleReplay(ReplayOutcome.Passed, now.AddHours(-1)))));
    }
}
