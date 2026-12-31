using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.ClientGeneration;
using Foundry.UnitTest.Catalogue;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// <c>foundry client generate</c> run by Léa of Lumen Bank (EP-006-S10, FR-601, FR-607, FR-401), her company federated by the realm
/// <c>lumen-bank</c> of a real Keycloak, the token of that realm in <c>FOUNDRY_TOKEN</c>: the host serves her the contract the pass wrote
/// for her company, without what payments-team masked; the pinned Kiota writes the client; a small program calls, without any
/// address, the mock of her company in a real Microcks, which holds the very files Foundry wrote for it.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class PartnerClientGenerationTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Mock = "acme-payments--lumen-bank";
    private const string Refund = "POST /payments/{paymentId}/refunds";
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly PartnerCompanyId LumenBank = new("lumen-bank");
    private static readonly string[] Internal = ["internalRiskScore", "methods", "payments-team", "payments-platform", "internal.acme.example", "PaymentsTeam"];

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("lumen-checkout-");
    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-partner-client-");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        repository.Delete(recursive: true);
        decisions.Delete(recursive: true);
    }

    // AC-01, AC-02 and the regeneration.
    [Fact]
    public async Task Lea_generates_the_client_of_the_operations_open_to_Lumen_Bank_and_learns_nothing_of_the_rest()
    {
        using var host = await StartedAsync("https://sandbox.acme.example");
        var masked = await LeaRunsAsync(host, "client", "generate", "acme-payments", "--ops", "methods.delete", "--lang", "csharp");
        var nowhere = await LeaRunsAsync(host, "client", "generate", "acme-payments", "--ops", "methods.purge", "--lang", "csharp");
        var ledger = await LeaRunsAsync(host, "client", "generate", "acme-ledger", "--lang", "csharp");

        Assert.True((masked.ExitCode, nowhere.ExitCode, ledger.ExitCode) == (1, 1, 1), masked.Described);
        Assert.Contains("methods.delete", masked.Errors, StringComparison.Ordinal);
        Assert.Equal(nowhere.Errors.Replace("methods.purge", "methods.delete", StringComparison.Ordinal), masked.Errors);
        Assert.Equal(nowhere.Output, masked.Output);
        Assert.Equal("no API of this name in the catalogue\n", ledger.Errors);
        Assert.Empty(repository.EnumerateFileSystemInfos());

        var run = await LeaRunsAsync(host, "client", "generate", "acme-payments", "--ops", "payments.get", "--lang", "csharp");

        Assert.True(run.ExitCode == 0, run.Described);
        var generated = Path.Combine(repository.FullName, "src", "Generated", "AcmePayments");
        using var locked = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(generated, "kiota-lock.json"), Token));
        Assert.Equal("../AcmePayments-2.3.0.openapi.yaml", locked.RootElement.GetProperty("descriptionLocation").GetString());
        Assert.Equal(["/payments/{paymentId}#GET"], locked.RootElement.GetProperty("includePatterns").EnumerateArray().Select(filter => filter.GetString()));
        var written = Files();
        Assert.Contains(written.Values, code => code.Contains("\"paymentId\", n =>", StringComparison.Ordinal) && code.Contains("\"amount\", n =>", StringComparison.Ordinal));
        Assert.All(Internal, hidden =>
        {
            Assert.DoesNotContain(hidden, run.Output + run.Errors, StringComparison.OrdinalIgnoreCase);
            Assert.All(written, file => Assert.DoesNotContain(hidden, file.Key + file.Value, StringComparison.OrdinalIgnoreCase));
        });
        Assert.Contains("https://sandbox.acme.example/rest/" + Mock + "/2.3.0", written["src/Generated/AcmePayments/AcmePaymentsClient.cs"], StringComparison.Ordinal);

        var again = await LeaRunsAsync(host, "client", "generate", "acme-payments", "--lang", "csharp");
        var updated = await LeaRunsAsync(host, "client", "generate", "acme-payments", "--lang", "csharp", "--update");
        var refused = await LeaRunsAsync(host, "client", "generate", "acme-payments", "--ops", "methods.delete", "--lang", "csharp");

        Assert.True((again.ExitCode, updated.ExitCode, refused.ExitCode) == (0, 0, 1), again.Described + updated.Described);
        Assert.Equal(masked.Errors, refused.Errors);
        Assert.Equal(written, Files());
    }

    // AC-03: without any address, the client of refunds.create reaches the mock of Lumen Bank. Its types bear the names of the
    // contract, but the one of the answer, which cites payments-team: it bears the name of its place.
    [Fact]
    public async Task A_program_using_the_client_of_Lea_calls_the_mock_of_Lumen_Bank_without_any_address()
    {
        using var host = await StartedAsync(null);
        var files = (await host.Services.GetRequiredService<IKeptPartnerMocksGateway>().MocksOfAsync(LumenBank, Token))!.Of(Payments.Name)!.Files;
        var folder = decisions.CreateSubdirectory("mock").FullName;
        await File.WriteAllTextAsync(Path.Combine(folder, "openapi.json"), files.Contract, Token);
        await File.WriteAllTextAsync(Path.Combine(folder, "examples.yaml"), files.Examples, Token);
        infrastructure.Microcks.ImportAsMainArtifact(Path.Combine(folder, "openapi.json"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(folder, "examples.yaml"));
        try
        {
            var run = await LeaRunsAsync(host, "client", "generate", "acme-payments", "--ops", "refunds.create", "--lang", "csharp");
            Assert.True(run.ExitCode == 0, run.Described);

            var published = await AotClientProject.PublishAsync(repository.FullName, "lumen-checkout", """
                using AcmePayments;
                using AcmePayments.Models;
                using Microsoft.Kiota.Abstractions.Authentication;
                using Microsoft.Kiota.Bundle;
                using Microsoft.Kiota.Http.HttpClientLibrary;

                var recorder = new Recorder();
                var handlers = KiotaClientFactory.CreateDefaultHandlers();
                handlers.Add(recorder);
                var client = new AcmePaymentsClient(new DefaultRequestAdapter(new AnonymousAuthenticationProvider(), httpClient: KiotaClientFactory.Create(handlers)));
                Schema_RefundsCreateResponse201? refund = await client.Payments["pay_31Fz9c"].Refunds.PostAsync(new RefundRequest { Amount = 2500 });
                Console.WriteLine($"{recorder.Called} {refund?.RefundId}");

                internal sealed class Recorder : DelegatingHandler
                {
                    public string? Called { get; private set; }

                    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                    {
                        var response = await base.SendAsync(request, cancellationToken);
                        Called = $"{request.RequestUri} {(int)response.StatusCode}";
                        return response;
                    }
                }
                """, Token);
            Assert.True(published.ExitCode == 0, published.Output);
            var called = await ProcessRun.Of(AotClientProject.Executable(repository.FullName, "lumen-checkout"), [], repository.FullName, TimeSpan.FromMinutes(1), Token);

            Assert.True(called.ExitCode == 0, called.Output);
            Assert.Equal($"{Microcks}/rest/{Mock}/2.3.0/payments/pay_31Fz9c/refunds 201 rf_7Hk2Qa", called.Output.Trim());
        }
        finally
        {
            await RemoveMockAsync();
        }
    }

    private string Microcks => infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/');

    /// <summary>Every file of the repository of Léa, by its path, with its content.</summary>
    private SortedDictionary<string, string> Files() => new(Directory.EnumerateFiles(repository.FullName, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
        .ToDictionary(file => Path.GetRelativePath(repository.FullName, file).Replace('\\', '/'), File.ReadAllText), StringComparer.Ordinal);

    private async Task<CliRun> LeaRunsAsync(PartnerHost host, params string[] arguments) => await CliRun.In(
        repository.FullName,
        new Dictionary<string, string>(ClientGenerateTests.Variables(host.ClientOptions.BaseAddress.ToString(), ClientGenerateTests.MachinePath()))
        {
            ["FOUNDRY_TOKEN"] = await KeycloakSignIn.BearerAsync(infrastructure, "lumen-bank", "lea"),
        },
        arguments);

    /// <summary>The host whose catalogue holds acme-payments, open to Lumen Bank but what is masked, once the passes of the partners ran.</summary>
    private async Task<PartnerHost> StartedAsync(string? partnersReach)
    {
        await SeedAsync();
        var host = new PartnerHost(KeycloakSignIn.RealmOf(infrastructure, "foundry"), KeycloakSignIn.RealmOf(infrastructure, "lumen-bank"), decisions.FullName, Microcks, partnersReach);
        host.UseKestrel();
        host.StartServer();
        await CatalogueModule.PartnerProjectionPassOf(host.Services)(PassId.New(), Token);
        await host.Services.GetRequiredService<ProjectPartnerMocksUseCase>().HandleAsync(new ProjectPartnerMocksCommand(PassId.New()), Token);
        return host;
    }

    /// <summary>What the pass of the catalogue, payments-team and an administrator wrote in the state before.</summary>
    private async Task SeedAsync()
    {
        var now = DateTimeOffset.UtcNow;
        var text = await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-partners-2.3.0.yaml"), Token);
        text = text.Replace("schemas/Refund\"", "schemas/PaymentsTeamRefund\"", StringComparison.Ordinal).Replace("    Refund:\n", "    PaymentsTeamRefund:\n", StringComparison.Ordinal);
        Assert.All(Internal, held => Assert.Contains(held, text, StringComparison.Ordinal));
        var example = new ImportedExampleRequest(Refund, "remboursement-nominal", "POST", "/payments/pay_31Fz9c/refunds", string.Empty, new Dictionary<string, string>(), """{"amount":2500}""")
        {
            Response = new ImportedExampleResponse("201", """{"refundId":"rf_7Hk2Qa","status":"ACCEPTED"}"""),
        };
        var described = await new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance).OperationsAsync(text, Token);
        await new FileApiOperationsStore(decisions.FullName).WriteAsync(Payments, described! with { Text = text }, new OperationsTraffic(now, []), [example], Token);
        await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of([
            new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))
                .ExaminedAs(ApiExamples.Of([new DeliveredApiExample(example.ExampleOf(),
                    new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), new ValueList<string>(["contract"])),
                        new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Lucas", now.AddDays(-1)), now.AddDays(-1)), new ExampleReplay(ReplayOutcome.Passed, now.AddHours(-1)))))])),
        ], now), Token);
        var trace = new PartnerDecisionTrace(new PartnerDecider("Inès"), now.AddMinutes(-5));
        var journal = new FilePartnerDecisionJournal(decisions.FullName);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(new PartnerMove(new PartnerOpening(Payments.Name, LumenBank), PartnerDecisionKind.Opening), trace), Token);
        foreach (var part in (MaskedPart[])[
            new MaskedField(new OperationKey("GET /payments/{paymentId}"), new FieldSpot(MaskableField.PlaceOf("200"), "internalRiskScore")),
            new MaskedOperation(new OperationKey("DELETE /methods/{methodId}"))])
        {
            await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerMaskDecision(new PartnerMaskMove(new ApiMask(Payments.Name, new PartnerMask(part, null)), PartnerMaskKind.Masking), trace), Token);
        }

        await new FileSandboxRepositoryJournal(decisions.FullName).RecordAsync(
            new SandboxDeclarationId(Guid.NewGuid()), new SandboxRepository(new RepositoryName(Forge.GitHub, "acme-org/sandbox"), trace), Token);
    }

    /// <summary>The mock taken away again: other tests of this Microcks import theirs under the same name.</summary>
    private async Task RemoveMockAsync()
    {
        using var client = new HttpClient();
        var services = JsonNode.Parse(await client.GetStringAsync(new Uri(Microcks + "/api/services?page=0&size=1000"), Token))!.AsArray();
        foreach (var id in services.Where(service => service!["name"]!.GetValue<string>() == Mock).Select(service => service!["id"]!.GetValue<string>()))
        {
            using var removed = await client.DeleteAsync(new Uri(Microcks + "/api/services/" + id), Token);
            removed.EnsureSuccessStatusCode();
        }
    }

    /// <summary>The host of the platform, Lumen Bank federated by its own realm, on a real port.</summary>
    private sealed class PartnerHost(string realm, string partnerRealm, string decisions, string microcks, string? partnersReach) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            builder.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("foundry:decisions:directory", decisions);
            builder.UseSetting("foundry:catalogue:projection-interval", "PT0S");
            builder.UseSetting("foundry:microcks:url", microcks);
            builder.UseSetting("foundry:microcks:console-url", microcks);
            builder.UseSetting("foundry:microcks:partners-url", partnersReach);
            builder.UseSetting("foundry:partner-issuers:test-network", "true");
            builder.UseSetting("FOUNDRY_OIDC_AUTH_SERVER_URL", realm);
            // Its people act themselves with their token here, as from the page of Microcks: another token would administer nothing.
            builder.UseSetting("FOUNDRY_OIDC_PERSON_CLIENTS", "microcks-foundry");
            builder.UseSetting("foundry:partners", "lumen-bank");
            builder.UseSetting("foundry:partner:lumen-bank:name", "Lumen Bank");
            builder.UseSetting("foundry:partner:lumen-bank:issuer", partnerRealm);
        }
    }
}
