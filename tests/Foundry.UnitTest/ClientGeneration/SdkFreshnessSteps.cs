using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of sdk-freshness.feature: whether an SDK is up to date (EP-007), at the use-case level. ReadApiSdkRepositoriesUseCase
// reads the catalogue the last pass kept (in memory) through its published SeenApis and ContractsInForce, the SDK repositories
// in the real FileSdkRepositories of a folder of their own, and their state through the real KeptSdkRepositoryStates and
// ForgeSdkInitialisations, the forge a double that holds the manifests and the pull request. What Karim reads is written with
// the French labels the tab is served. GitHub and Azure DevOps simulated by Microcks are Foundry.IntegrationTest; the tab
// itself is webui/e2e/sdk.spec.ts.

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "sdk-freshness")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class SdkFreshnessSteps : IDisposable
{
    private static readonly Uri PullRequest = new("https://github.com/payments-team/acme-payments-sdk-dotnet/pull/7");
    private static readonly SdkTarget Dotnet = new(new ApiName("acme-payments"), ClientLanguage.CSharp);
    private static readonly TeamSpaceId Owner = new("payments-team");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-freshness-").FullName;
    private readonly Clock clock = new();
    private readonly SdkForge forge = new();
    private readonly KeptSdkRepositoryStates states;
    private InternalCatalogue served = InternalCatalogue.Of([], default);
    private IReadOnlyList<SdkRepositoryViewModel> tab = [];

    public SdkFreshnessSteps()
    {
        var forges = new Dictionary<Forge, ISdkRepositoryForge> { [Forge.GitHub] = forge };
        states = new KeptSdkRepositoryStates(new RegeneratedSdkRepositoryStates(new ForgeSdkInitialisations(forges, null!, new Uri("https://github.com/")), forges), clock);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Given(@"^([\w/.-]+) donné comme dépôt SDK \.NET d'acme-payments, généré sur le contrat ([\d.]+)$")]
    public Task Given(string repository, string contract)
    {
        forge.Main = contract;
        return new FileSdkRepositories(folder).RecordAsync(new SdkRepositoryId(Guid.NewGuid()),
            new SdkRepository(Dotnet, new RepositoryName(Forge.GitHub, repository)), TestContext.Current.CancellationToken);
    }

    [Given(@"^acme-payments ([\d.]+) en vigueur$")]
    public void InForce(string version) =>
        served = Pass(version, VersionComparisons.None);

    [Given(@"^le mock d'acme-payments sert ([\d.]+), qu'une PR de contrat propose encore$")]
    public void TheMockServesAProposal(string version)
    {
        var pullRequest = new ProposingPullRequest(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")));
        var versions = new ComparedVersions(Assert.Single(served.Entries).Version(), new ApiVersion(version));
        served = Pass(version, VersionComparisons.Of([new VersionComparison(new ComparisonSubject(Dotnet.Api, pullRequest),
            new ComparisonOutcome(new ComparisonBasis(versions, new ComparisonPrint(new OperationsPrint("before"), new OperationsPrint("after"))),
                new ComparisonFindings(ComparisonState.ProposedAt(clock.Now), ChangedOperations.Of([]))))]));
    }

    [Given("^acme-payments sans contrat en vigueur$")]
    public void NothingInForce() => served = InternalCatalogue.Of([], clock.Now);

    [Given(@"^la PR de régénération ([\d.]+) ouverte dans le dépôt SDK$")]
    public void ARegenerationIsOpen(string version) => forge.Proposed = version;

    [Given("^l'application Foundry retirée du dépôt SDK$")]
    public void TheApplicationIsRemoved() => forge.Installed = false;

    [Given("^l'application Foundry de nouveau installée sur le dépôt SDK$")]
    public void TheApplicationIsInstalledAgain() => forge.Installed = true;

    [Given("^Karim a ouvert l'onglet « SDK » d'acme-payments$")]
    [When("^Karim ouvre l'onglet « SDK » d'acme-payments$")]
    public async Task OpensTheTab()
    {
        var catalogue = new Kept(served);
        tab = await new ReadApiSdkRepositoriesUseCase(new FileSdkRepositories(folder),
                new CatalogueSdkApiSightings(new SeenApis(catalogue), new ContractsInForce(catalogue, null!, null)), SignedInUser.MemberOf("checkout-team"), states, NeverInitialised.Repositories)
            .HandleAsync(new ReadApiSdkRepositoriesQuery(Dotnet.Api), TestContext.Current.CancellationToken);
    }

    [When(@"^Karim ouvre l'onglet « SDK » d'acme-payments (\d+) minutes? plus tard$")]
    public Task OpensTheTabLater(int minutes)
    {
        clock.Now += TimeSpan.FromMinutes(minutes);
        return OpensTheTab();
    }

    [Then("^il lit « (.+) »$")]
    public void Reads(string text)
    {
        var (shown, labels) = (Assert.Single(tab), MessageBundle.For(Language.French));
        Assert.Equal(text, labels.Text("ui.sdk.repository.line", labels.Text("ui.sdk.language." + shown.Language),
            labels.Text("ui.sdk.state." + shown.State, shown.Contract ?? string.Empty, shown.Regeneration ?? string.Empty)));
    }

    [Then("^aucune PR n'est montrée$")]
    public void NoPullRequest() => Assert.Null(Assert.Single(tab).PullRequest);

    [Then("^le lien mène à la PR de régénération$")]
    public void TheLinkLeadsToThePullRequest() => Assert.Equal(PullRequest.AbsoluteUri, Assert.Single(tab).PullRequest);

    [Then(@"^le dépôt reste un lien vers (\S+)$")]
    public void TheRepositoryIsStillALink(string address) => Assert.Equal(address, Assert.Single(tab).Address);

    [Then("^la forge n'a été lue qu'une fois$")]
    public void TheForgeWasReadOnce() => Assert.Equal(1, forge.Reads);

    /// <summary>The catalogue of a pass that finds this version on the mock, after the one before.</summary>
    private InternalCatalogue Pass(string version, VersionComparisons comparisons) =>
        InternalCatalogue.Of(
            CatalogueEntries.Of([new(new ServedApi(ApiIdentity.Of("acme-payments", version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Owner]), new ImportDate(clock.Now)))], []),
            new CataloguePass(clock.Now, comparisons)).RememberingInForce(served);

    /// <summary>GitHub as Foundry's application sees the SDK repository: the contract of its default branch, and of the pull request open from the branch of the regeneration.</summary>
    private sealed class SdkForge : ISdkRepositoryForge
    {
        public string Main { get; set; } = string.Empty;

        public string? Proposed { get; set; }

        public bool Installed { get; set; } = true;

        public int Reads { get; private set; }

        public Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken)
        {
            Reads++;
            return Task.FromResult(Installed ? new SdkRepositoryReading(ManifestOf(Main), null) : null);
        }

        public Task<SdkRegenerationReading?> RegenerationAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken)
        {
            Assert.Equal("foundry/regenerate-sdk-dotnet", branch.Value);
            return Task.FromResult(Proposed is null ? null : new SdkRegenerationReading(PullRequest, ManifestOf(Proposed)));
        }

        public Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();

        private static string ManifestOf(string contract) => $$"""{"api": "acme-payments", "contract": "{{contract}}"}""";
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Kept(InternalCatalogue catalogue) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(catalogue);
    }
}
