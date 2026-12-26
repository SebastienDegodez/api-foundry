using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Forges;
using Foundry.SharedKernel.Events;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// One replica of an instance on the Azure DevOps a test holds (<see cref="AzureDevOpsServer"/>), its state in the storage given: acme-payments of payments-team,
/// its SDK repository on Azure Repos given by Thomas, and contoso, the organisation of both, declared among the trusted forges.
/// </summary>
internal sealed class AzureDevOpsSdkHost(AzureDevOpsServer forge, IReadOnlyDictionary<string, string> storage, TimeProvider clock, string microcks = "http://microcks.acme.example:8080",
    string publicAddress = SdkContractHost.Foundry) : FoundryHost
{
    public const string Contract = "/api/portal/apis/acme-payments/sdk-repositories/csharp/contract";

    /// <summary>What the instance logs with its own settings, a line for each.</summary>
    public ConcurrentQueue<string> Logged { get; } = new();

    private static readonly DateTimeOffset Decided = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly SdkTarget Payments = new(new ApiName("acme-payments"), ClientLanguage.CSharp);

    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>(storage)
    {
        ["foundry.azure-devops.token-path"] = AzureDevOpsSimulation.TokenFile(AzureDevOpsSimulation.WriteToken),
        ["foundry.azure-devops.url"] = forge.Address,
        ["foundry.azure-devops.pipelines-issuer"] = forge.Issuers.Address,
        ["foundry.public-url"] = publicAddress,
        ["foundry.microcks.url"] = microcks,
        ["foundry.azure-devops.team-bindings"] = "payments-team=contoso/payments/*",
        ["foundry.catalogue.projection-interval"] = "PT0S",
    };

    public async Task<AzureDevOpsSdkHost> SeededAsync()
    {
        await OwnedAsync(ApiOwner.Of([new TeamSpaceId("payments-team")]));
        await Services.GetRequiredService<ISdkRepositoryWriterGateway>().RecordAsync(new SdkRepositoryId(Guid.NewGuid()),
            new SdkRepository(Payments, Azure(AzureDevOpsServer.SdkRepository)).GivenBy(new SdkGift("Thomas", Decided)), Stop);
        await Services.GetRequiredService<IForgeTrustJournalGateway>().RecordAsync(new RoleDecisionId(Guid.NewGuid()), trusted => trusted.Declare(
            new ForgeOrganisation(ForgeOrganisationId.Read(AzureDevOpsServer.Organisation)!, ForgeOrganisationName.Named("contoso")!), new RoleTrace("Thomas", Decided)), Stop);
        return this;
    }

    /// <summary>acme-payments is of this owner, or of none, from now on.</summary>
    public Task OwnedAsync(ApiOwner owner) => Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of(
    [
        new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.4.0"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null))),
        new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-ledger", "1.0.0"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null))),
    ], Decided), Stop);

    /// <summary>Foundry imported this version of the contract of acme-payments, whose file at this commit holds these bytes.</summary>
    public async Task ImportedAsync(string version, string commit, byte[] contract)
    {
        forge.Files[(AzureDevOpsServer.ContractRepository, commit, AzureDevOpsServer.ContractPath)] = contract;
        var origin = new ContractOrigin(new ContractSource(Azure(AzureDevOpsServer.ContractRepository), new RepositoryPath(AzureDevOpsServer.ContractPath)), new ContractCommit(commit));
        await Services.GetRequiredService<ISdkContractImportJournalGateway>().RecordAsync(new SdkContractImportId(PassId.New(), Payments),
            new SdkContractImported(new KnownSdk(Payments, SdkRepositoryIdentity.In(AzureDevOpsServer.Organisation, AzureDevOpsServer.SdkId)), new ContractRevision(new ApiVersion(version), origin)), Stop);
    }

    /// <summary>What Foundry follows for the SDK of acme-payments: the version and the commit.</summary>
    public async Task<(string Version, string Commit)?> FollowedAsync() =>
        (await Services.GetRequiredService<ISdkContractImportsGateway>().ReadAsync(Stop)).LastOf(Payments) is { } last ? (last.Version.Value, last.Origin.Commit.Value) : null;

    /// <summary>What this person asks signed in to the page, in French.</summary>
    public async Task<(HttpStatusCode Status, JsonElement Body)> AsAsync(string person, HttpMethod method, string route, object? body = null)
    {
        using var request = Proposals.Request(method, route, person == "thomas" ? "foundry-admins" : "payments-team", body);
        request.Headers.Remove("Accept-Language");
        request.Headers.Add("Accept-Language", "fr");
        request.Headers.Add(TestIdentity.SubjectHeader, person);
        request.Headers.Add(TestIdentity.EmailHeader, person + "@acme.example");
        request.Headers.Add(TestIdentity.IssuerHeader, "https://id.acme.example");
        request.Headers.Add(TestIdentity.IssuedAtHeader, clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        using var client = CreateClient();
        return await Proposals.SendAsync(client, request);
    }

    /// <summary>What a pipeline asks with this token.</summary>
    public async Task<(HttpStatusCode Status, string Body)> WithAsync(string bearer, string route = Contract, HttpMethod? method = null)
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(method ?? HttpMethod.Get, route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        using var answer = await client.SendAsync(request, Stop);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync(Stop));
    }

    /// <summary>The host listening on this port, for a program out of the test to call.</summary>
    public void Listening(int port)
    {
        UseKestrel(port);
        StartServer();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureLogging(logging => logging.AddProvider(new Kept(Logged)));
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton(clock)));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RepositoryName Azure(string name) => new(Domain.SharedKernel.Forge.AzureDevOps, name);

    private sealed class Kept(ConcurrentQueue<string> lines) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue(formatter(state, exception));

        public void Dispose()
        {
        }
    }
}
