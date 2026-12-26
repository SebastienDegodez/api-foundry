using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>
/// How a pass of the partner views reads the names no partner may read (FR-607), beyond the scenarios: once for all the APIs open
/// and all the companies, not at all while no guide is published; and where each name comes from.
/// </summary>
public sealed class PartnerTextsTest : IDisposable
{
    private static readonly PartnerCompany Lumen = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly PartnerCompany Norda = new(new PartnerCompanyId("norda-bank"), "Norda Bank");
    private static readonly DateTimeOffset Pass = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly RepositoryName Contracts = new(Forge.GitHub, "acme/payments-contracts");
    private static readonly ChangedOperation Refunds = new(new OperationName(new OperationKey("POST /refunds"), new OperationId("refunds.create")),
        new OperationChanges([PaymentsProposal.Change("request", "body.reason", "required", string.Empty, "added", "breaking")]));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-texts-").FullName;
    private readonly TeamsKnown teams = new("cart-team") { Repositories = [new RepositoryName(Forge.GitHub, "acme/stock-contracts")] };

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task The_names_are_read_once_for_a_pass_and_only_when_a_guide_is_published(bool published, int reads)
    {
        await ReadAsync("Envoyez reason.", published);

        Assert.Equal(reads, teams.Reads);
    }

    [Theory]
    [InlineData("Envoyez reason.", true)]
    // Bound to a team, of an API private to its team, of a comparison replaced since, and the last of its segments.
    [InlineData("Voir acme/stock-contracts.", false)]
    [InlineData("Voir stock-contracts.", false)]
    [InlineData("Voir acme/ledger-contracts.", false)]
    [InlineData("Voir acme/former-contracts.", false)]
    // A team, an API seen in force once, a service calling a version.
    [InlineData("Voir cart-team.", false)]
    [InlineData("Voir acme-former.", false)]
    [InlineData("Voir batch-service.", false)]
    public async Task A_text_that_writes_a_name_from_any_of_their_sources_is_withheld(string explanation, bool shown)
    {
        var text = await ReadAsync(explanation, published: true);

        Assert.Equal(shown ? explanation : null, text);
    }

    // An API open to the company, which it reads no more once it is deleted from the catalogue (A2.9).
    [Theory]
    [InlineData(null, true)]
    [InlineData("acme-orders", false)]
    public async Task A_text_that_names_a_deleted_API_is_withheld(string? deleted, bool shown)
    {
        var text = await ReadAsync("Voir acme-orders.", published: true, deleted);

        Assert.Equal(shown ? "Voir acme-orders." : null, text);
    }

    /// <summary>What Lumen Bank reads of the guide of acme-payments, open to it and to Norda Bank as acme-orders is.</summary>
    private async Task<string?> ReadAsync(string explanation, bool published, string? deleted = null)
    {
        var (payments, orders) = (new ApiName("acme-payments"), new ApiName("acme-orders"));
        var catalogue = new FileCatalogueStore(folder);
        var reviews = new FileMigrationGuideJournal(folder);
        var journal = new FilePartnerDecisionJournal(folder);
        var views = new FilePartnerCatalogueStore(folder);
        var proposal = PaymentsProposal.Of(new PullRequestKey(Contracts, new PullRequestNumber(42)), "3.0.0", Pass, [Refunds]);
        var former = PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/former-contracts"), new PullRequestNumber(7)), "2.3.0", Pass.AddYears(-1), [Refunds]).MergedOn(Pass);
        var before = InternalCatalogue.Of(CatalogueEntries.Of([Entry(new ApiName("acme-former"), null)], []), new CataloguePass(Pass.AddDays(-1), VersionComparisons.None));
        await catalogue.WriteAsync(InternalCatalogue.Of(
                CatalogueEntries.Of([Entry(payments, null), Entry(orders, null), Entry(new ApiName("acme-ledger"), new RepositoryName(Forge.GitHub, "acme/ledger-contracts"))], []),
                new CataloguePass(Pass, VersionComparisons.Of([proposal]).Replacing([former])))
            .RememberingInForce(before)
            .WithVersionCalls(VersionCalls.Counted(Pass, [new VersionCall(ApiIdentity.Of("acme-orders", "2.3.0"), new ServiceName("batch-service"), 3)])), Token);
        foreach (var opening in from api in new[] { payments, orders } from company in new[] { Lumen, Norda } select new PartnerOpening(api, company.Id))
        {
            await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(new PartnerMove(opening, PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Inès"), Pass)), Token);
        }

        if (published)
        {
            await reviews.RecordAsync(payments, new MigrationGuideReview(MigrationGuideId.Of(proposal, new NamedChange(Refunds.Name, Refunds.Changes.First())),
                new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), Pass), new PublishedGuide(new GuideExplanation(explanation), null))), Token);
        }

        await new ProjectPartnerCataloguesUseCase(new CatalogueWrittenForPartners(new VisibleKeptCatalogue(catalogue, new FileVisibilityJournal(folder)), new Deleted(deleted)),
                PartnerContentOf.Of(new NoKeptOperations(), reviews, teams: teams), journal, new PartnersOf(Lumen, Norda), views)
            .HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
        return (await views.ReadAsync(Lumen.Id, Token))!.Content(payments)!.Changes.SelectMany(version => version.Changes).SingleOrDefault()?.Guide.Text.Explanation;
    }

    private static CatalogueEntry Entry(ApiName api, RepositoryName? repository) =>
        new(new ServedApi(ApiIdentity.Of(api.Value, "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportOrigin(new ImportDate(null), repository)));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class Deleted(string? api) : IDeletedApis
    {
        public Task<IReadOnlySet<ApiName>> DeletedAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlySet<ApiName>>(api is null ? new HashSet<ApiName>() : new HashSet<ApiName> { new(api) });
    }
}
