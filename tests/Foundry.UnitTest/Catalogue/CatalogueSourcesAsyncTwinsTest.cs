using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The async twins of the catalogue's remaining ports and of their adapters: each answers what its sync member answers, in the
/// thread of the caller, with the token passed to the twin and never awaited underneath.
/// </summary>
public sealed class CatalogueSourcesAsyncTwinsTest
{
    private static readonly ApiIdentity Shop = ApiIdentity.Of("Shop API", "1.0");
    private static readonly RepositoryName ShopRepository = new(Forge.GitHub, "shop/shop-api");
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly OpenPullRequest Open = new(7, new Uri("https://example.test/pull/7"), "feature");

    [Fact]
    public async Task Operation_traffic_answers_what_the_published_query_answers()
    {
        var gateway = new TestDesignOperationTraffic(new NoOperationCalls(), new StalenessThreshold(TimeSpan.FromDays(7)));

        Assert.Equal(gateway.CountedUntil(Pass), await gateway.CountedUntilAsync(Pass, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Audits_answer_what_the_published_query_answers()
    {
        var audits = new ContractGovernanceAudits(new UnchangedAudit());

        Assert.Equal(
            audits.AuditOf(Shop, ApiOwner.Common(), "print"),
            await audits.AuditOfAsync(Shop, ApiOwner.Common(), "print", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Pull_request_reads_answer_what_their_ports_answer()
    {
        var token = TestContext.Current.CancellationToken;
        var sources = Sources();

        Assert.Equal(sources.OpenOn(ShopRepository), await sources.OpenOnAsync(ShopRepository, token));
        Assert.Equal(sources.ContractsOf(ShopRepository, Open), await sources.ContractsOfAsync(ShopRepository, Open, token));
        Assert.Equal(sources.OutcomeOf(ShopRepository, 7), await sources.OutcomeOfAsync(ShopRepository, 7, token));
    }

    [Fact]
    public async Task Version_reads_answer_what_their_ports_answer()
    {
        var token = TestContext.Current.CancellationToken;
        var sources = Sources();

        Assert.Equal(sources.Identify("openapi: 3.0.3"), await sources.IdentifyAsync("openapi: 3.0.3", token));
        Assert.Equal(sources.InForce(Shop), await sources.InForceAsync(Shop, token));
        Assert.Equal(sources.Classify("a", "b").Compatibility, (await sources.ClassifyAsync("a", "b", token)).Compatibility);
    }

    [Fact]
    public async Task Owned_apis_answer_what_their_sync_members_answer()
    {
        var token = TestContext.Current.CancellationToken;
        var owned = new OwnedApis(new Imported(), new Owners(), new InMemoryContractReader());

        Assert.Equal(owned.Imported().Select(api => api.Api), (await owned.ImportedAsync(token)).Select(api => api.Api));
        Assert.Equal(owned.Served().Select(api => api.Api), (await owned.ServedAsync(token)).Select(api => api.Api));
        Assert.Equal(owned.OfImported(Shop), await owned.OfImportedAsync(Shop, token));
        Assert.Equal(owned.OfRepository(ShopRepository), await owned.OfRepositoryAsync(ShopRepository, token));
    }

    private static ProposedVersionSourcesReader Sources() => new(new NoPullRequests(), new NoVersions(), new NoImported(), new NoCompatibility());

    private sealed class NoOperationCalls : IDesignOperationTraffic
    {
        public IReadOnlyList<PublishedApiOperationCalls> CountSince(DateTimeOffset oldestKept) => [];
    }

    private sealed class UnchangedAudit : IImportedContractAudits
    {
        public ImportedContractAudit Audit(AuditImportedContractQuery query) => ImportedContractAudit.Unchanged;
    }

    private sealed class NoPullRequests : IRepositoryPullRequestsGateway
    {
        public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) => [];

        public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) => [];

        public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) => null;
    }

    private sealed class NoVersions : IContractVersions
    {
        public ProposedVersionIdentity? Identify(string content) => null;
    }

    private sealed class NoImported : IImportedContracts
    {
        public ContractDocument InForce(ApiIdentity api) => new(api.Name.Value + ".yaml", "openapi: 3.0.3");
    }

    private sealed class NoCompatibility : IContractCompatibility
    {
        public CatalogueCompatibility Classify(string current, string proposed) => new("diff.classifier v1", "none", current, proposed, []);
    }

    private sealed class Imported : IMicrocksContractsGateway
    {
        public IReadOnlyList<ImportedApi> ImportedApis() => [new ImportedApi(Shop, [ShopRepository], [])];

        public IReadOnlyList<ImportedApi> ServedApis() => ImportedApis();

        public ContractDocument? ContractOf(ApiIdentity api) => null;
    }

    private sealed class Owners : IRepositoryOwners
    {
        public ApiOwner OwnerOf(RepositoryName repository) => ApiOwner.Common();
    }
}
