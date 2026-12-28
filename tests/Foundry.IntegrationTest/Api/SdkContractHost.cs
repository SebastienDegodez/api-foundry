using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Forges;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The host on a GitHub Enterprise Server the test holds (<see cref="EnterpriseServer"/>), with a decisions folder of its own:
/// acme-payments, owned by payments-team, its SDK repository given to Foundry, and the contracts Foundry imported for it, one
/// line of the journal each.
/// </summary>
internal sealed class SdkContractHost(EnterpriseServer forge, string? publicAddress = SdkContractHost.Foundry, string microcks = "http://microcks.acme.example:8080", TimeProvider? clock = null) : FoundryHost
{
    /// <summary>The address of this Foundry, the audience of the tokens it accepts.</summary>
    public const string Foundry = "https://foundry.acme.example";

    /// <summary>The language of the SDK of acme-payments.</summary>
    public ClientLanguage Language { get; init; } = ClientLanguage.CSharp;

    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-sdk-contracts-");

    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
    {
        ["foundry.github-app.id"] = GitHubSimulation.AppId,
        ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
        ["foundry.github.url"] = forge.Api,
        ["foundry.github.timeout"] = "5s",
        ["foundry.public-url"] = publicAddress ?? string.Empty,
        ["foundry.microcks.url"] = microcks,
        ["foundry.github.team-bindings"] = "payments-team=" + EnterpriseServer.ContractRepository,
        ["foundry.decisions.directory"] = decisions.FullName,
        ["foundry.catalogue.projection-interval"] = "PT0S",
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        if (clock is not null)
        {
            builder.ConfigureTestServices(services => services.AddSingleton(clock));
        }
    }

    /// <summary>acme-payments and its SDK repository, and acme-ledger, of the same team, without one.</summary>
    public async Task<SdkContractHost> SeededAsync(CancellationToken cancellationToken)
    {
        var owner = new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null));
        await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.4.0"), ApiProtocol.Rest), owner),
            new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-ledger", "1.0.0"), ApiProtocol.Rest), owner),
        ], new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero)), cancellationToken);
        await new FileSdkRepositories(decisions.FullName).RecordAsync(new SdkRepositoryId(Guid.NewGuid()),
            new SdkRepository(new SdkTarget(new ApiName("acme-payments"), Language), new RepositoryName(Forge.GitHub, EnterpriseServer.SdkRepository)), cancellationToken);
        return this;
    }

    /// <summary>No team owns acme-payments any more, its SDK repository still given to Foundry (A4.2).</summary>
    public Task LeftWithoutOwnerAsync(CancellationToken cancellationToken) =>
        new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.4.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null)))],
            new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero)), cancellationToken);

    /// <summary>Foundry imported this version of the contract of acme-payments, whose file at this commit holds these bytes.</summary>
    public async Task ImportedAsync(string version, string commit, byte[] contract, CancellationToken cancellationToken)
    {
        forge.Files[(EnterpriseServer.ContractRepository, commit, EnterpriseServer.ContractPath)] = contract;
        var folder = decisions.CreateSubdirectory(".client-generation").FullName;
        await File.AppendAllTextAsync(Path.Combine(folder, "sdk-contracts.jsonl"),
            $$"""{"id":"{{Guid.NewGuid():N}}","api":"acme-payments","language":"{{Language.Value}}","version":"{{version}}","forge":"github","repository":"{{EnterpriseServer.ContractRepository}}","path":"{{EnterpriseServer.ContractPath}}","commit":"{{commit}}","sdkRepository":"812734","at":"2026-12-20T09:00:00Z"}""" + "\n", cancellationToken);
    }

    /// <summary>The comparison of acme-payments 2.4.0, merged, removed refundId and status from the answer of refunds.create; the team published the guide of refundId.</summary>
    public async Task GuidePublishedAsync(CancellationToken cancellationToken)
    {
        var at = new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
        var payments = new ApiName("acme-payments");
        var operation = new OperationName(new OperationKey("POST /payments/{paymentId}/refunds"), new OperationId("refunds.create"));
        var (guided, other) = (Removed("refundId"), Removed("status"));
        var comparison = new VersionComparison(
            new ComparisonSubject(payments, new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, EnterpriseServer.ContractRepository), new PullRequestNumber(42)),
                new PullRequestHead(new Uri("https://github.com/payments-team/acme-payments-api/pull/42"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.3.0"), new ApiVersion("2.4.0")), new ComparisonPrint(new OperationsPrint("sha256:2.3.0"), new OperationsPrint("sha256:2.4.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(at), ChangedOperations.Of([new ChangedOperation(operation, new OperationChanges([guided, other]))])))).MergedOn(at);
        await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
            [new CatalogueEntry(new ServedApi(ApiIdentity.Of(payments.Value, "2.4.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))], []),
            new CataloguePass(at, VersionComparisons.Of([comparison]))), cancellationToken);
        await new FileMigrationGuideJournal(decisions.FullName).RecordAsync(payments, new MigrationGuideReview(
            MigrationGuideId.Of(comparison, new NamedChange(operation, guided)),
            new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), at), new PublishedGuide(new GuideExplanation("lire id"), null))), cancellationToken);
    }

    private static OperationChange Removed(string field) => new(
        new ChangeSite(new ChangePlace(new MessagePart("201"), ["body", field]), new ChangeFacet(new ChangeKind("property"), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign("removed"), new ChangeVerdict("breaking")));

    /// <summary>The lines of the journal of the contracts followed.</summary>
    public IReadOnlyList<string> Followed() =>
        Path.Combine(decisions.FullName, ".client-generation", "sdk-contracts.jsonl") is var journal && File.Exists(journal) ? File.ReadAllLines(journal) : [];

    /// <summary>The host listening on this port, for a program out of the test to call.</summary>
    public string Listening(int port)
    {
        UseKestrel(port);
        StartServer();
        return "http://127.0.0.1:" + port.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(decisions.FullName))
        {
            decisions.Delete(recursive: true);
        }
    }
}

/// <summary>The time of the machine, which a test moves on at once.</summary>
internal sealed class ShiftedTime : TimeProvider
{
    private TimeSpan shift = TimeSpan.Zero;

    public void Advance(TimeSpan by) => shift += by;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + shift;
}
