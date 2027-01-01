using Foundry.Application.Design;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The async members of the catalogue's remaining ports and of their adapters: each answers what its published query or its
/// port answers, in the thread of the caller, with the token passed to the member and never awaited underneath. The
/// synchronous members of these ports are gone: the fixtures answer empty or fixed values, asserted as such.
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

        Assert.Empty(await gateway.CountedUntilAsync(Pass, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Audits_answer_what_the_published_query_answers()
    {
        var audits = new ContractGovernanceAudits(new UnchangedAudit());

        Assert.Equal(
            new CatalogueAuditSummary(CatalogueAuditOutcome.Unchanged, null, 0, 0, null),
            await audits.AuditOfAsync(Shop, ApiOwner.Common(), "print", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Pull_request_reads_answer_what_their_ports_answer()
    {
        var token = TestContext.Current.CancellationToken;
        var sources = Sources();

        Assert.Empty(await sources.OpenOnAsync(ShopRepository, token));
        Assert.Empty(await sources.ContractsOfAsync(ShopRepository, Open, token));
        Assert.Null(await sources.OutcomeOfAsync(ShopRepository, 7, token));
    }

    [Fact]
    public async Task Version_reads_answer_what_their_ports_answer()
    {
        var token = TestContext.Current.CancellationToken;
        var sources = Sources();

        Assert.Null(await sources.IdentifyAsync("openapi: 3.0.3", token));
        Assert.Equal(new ContractDocument("Shop API.yaml", "openapi: 3.0.3"), await sources.InForceAsync(Shop, token));
        Assert.Equal("none", (await sources.ClassifyAsync("a", "b", token)).Compatibility);
    }

    [Fact]
    public async Task Owned_apis_answer_what_their_ports_answer()
    {
        var token = TestContext.Current.CancellationToken;
        var owned = new OwnedApis(new Imported(), new Owners(), new InMemoryContractReader());

        Assert.Equal([Shop], (await owned.ImportedAsync(token)).Select(api => api.Api));
        Assert.Equal([Shop], (await owned.ServedAsync(token)).Select(api => api.Api));
        Assert.Equal(await owned.OfImportedAsync(Shop, TestContext.Current.CancellationToken), await owned.OfImportedAsync(Shop, token));
        Assert.Equal(ApiOwner.Common(), await owned.OfRepositoryAsync(ShopRepository, token));
    }

    private static ProposedVersionSourcesReader Sources() => new(new NoPullRequests(), new NoVersions(), new NoImported(), new NoCompatibility(), new NoAudits(), new NoTraffic());

    private sealed class NoOperationCalls : IDesignOperationTraffic
    {
        public ValueTask<IReadOnlyList<PublishedApiOperationCalls>> CountSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PublishedApiOperationCalls>>([]);
    }

    private sealed class UnchangedAudit : IImportedContractAudits
    {
        public ValueTask<ImportedContractAudit> AuditAsync(AuditImportedContractQuery query, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ImportedContractAudit.Unchanged);
    }

    private sealed class NoPullRequests : IRepositoryPullRequestsGateway
    {
        public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PullRequestContract>>([]);

        public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<OpenPullRequest>>([]);

        public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
            ValueTask.FromResult<PullRequestOutcome?>(null);



    }

    private sealed class NoVersions : IContractVersions
    {
        public IReadOnlyList<string> GrpcServices(IReadOnlyList<PullRequestContract> files) => [];

        public string? GrpcProposal(ProposedGrpcFiles proposed) => null;

        public ProposedVersionIdentity? Identify(string content) => null;
    }

    private sealed class NoImported : IImportedContracts
    {
        public ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new ContractDocument(api.Name.Value + ".yaml", "openapi: 3.0.3"));
    }

    private sealed class NoCompatibility : IContractCompatibility
    {
        public ValueTask<CatalogueCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new CatalogueCompatibility("diff.classifier v1", "none", current, proposed, []));
    }

    private sealed class NoAudits : ICatalogueAudits
    {
        public ValueTask<CatalogueAuditSummary> AuditOfAsync(ApiIdentity api, ApiOwner owner, string? auditedPrint, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new CatalogueAuditSummary(CatalogueAuditOutcome.Unchanged, null, 0, 0, null));
    }

    private sealed class NoTraffic : ITrafficDivergencesGateway
    {
        public ValueTask<IReadOnlyList<CountedApiDivergences>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<CountedApiDivergences>>([]);
    }

    private sealed class Imported : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(null);

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>([new ImportedApi(Shop, [ShopRepository], [])]);

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>([new ImportedApi(Shop, [ShopRepository], [])]);
    }

    private sealed class Owners : ITeamHoldings
    {
        public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) => ValueTask.FromResult(ApiOwner.Common());

        public ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyDictionary<RepositoryName, ApiOwner>>(repositories.ToDictionary(repository => repository, _ => ApiOwner.Common()));

        public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(AssignedApis.None);
    }
}
