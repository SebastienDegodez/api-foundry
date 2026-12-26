using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.ApiAssignments;

/// <summary>
/// The APIs of the catalogue an administrator may assign (A4.1): those with a contract, but the private ones they must not be told of;
/// and the companies each is open to, those the platform knows still.
/// </summary>
public sealed class CatalogueAssignableApisTest : IKeptCatalogueGateway, IKeptPartnerDecisionsGateway
{
    private static readonly PartnerCompany Lumen = PartnerCompany.Named("Lumen Bank");
    private static readonly PartnerCompany Gone = PartnerCompany.Named("Withdrawn Bank");
    private static readonly ApiOwner Checkout = ApiOwner.Of([new TeamSpaceId("checkout")]);

    private readonly List<CatalogueEntry> entries = [];
    private readonly HashSet<string> privates = [];

    [Fact]
    public async Task Before_the_first_pass_there_is_none_and_a_private_API_is_named_apart()
    {
        privates.Add("api-facture");

        var known = await Apis().ReadAsync([], Token);

        Assert.Empty(known.Apis);
        Assert.Empty(known.Hidden);
        Assert.Equal(["api-facture"], known.Gone.Select(api => api.Value));
    }

    [Fact]
    public async Task Every_API_with_a_contract_is_told_with_its_owner_and_its_partners()
    {
        entries.AddRange([Entry("api-facture", Checkout), Entry("api-paiement", ApiOwner.Common()), CatalogueEntry.WithoutContract(Served("api-trafic"), Checkout,
            new ContractProposal(new Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(DateTimeOffset.UnixEpoch, null)), new ProposedShape([])))]);

        var known = await Apis().ReadAsync([], Token);

        Assert.Equal([("api-facture", Checkout, ""), ("api-paiement", ApiOwner.Common(), "Lumen Bank")],
            known.Apis.Select(one => (one.Api.Name.Value, one.Owner, string.Join(", ", one.Partners.Select(partner => partner.Name)))));
    }

    [Fact]
    public async Task A_private_API_is_told_to_its_team_and_when_no_team_owns_it()
    {
        privates.UnionWith(["api-facture", "api-orpheline", "api-perdue"]);
        entries.AddRange([Entry("api-facture", Checkout), Entry("api-orpheline", ApiOwner.Common()), Entry("api-perdue", ApiOwner.Unknown())]);

        var (told, hidden, gone, _) = await Apis().ReadAsync([], Token);
        var toCheckout = await Apis().ReadAsync([new TeamSpaceId("checkout")], Token);

        Assert.Equal(["api-orpheline"], told.Select(one => one.Api.Name.Value));
        Assert.Equal(["api-facture", "api-perdue"], hidden.Select(api => api.Value).Order(StringComparer.Ordinal));
        Assert.Empty(gone);
        Assert.Equal(["api-facture", "api-orpheline"], toCheckout.Apis.Select(one => one.Api.Name.Value));
    }

    [Fact]
    public async Task The_partners_lose_an_API_that_its_assignment_alone_gives_a_team_but_a_private_one_which_they_do_not_read()
    {
        privates.Add("api-privee");
        entries.AddRange([Entry("api-facture", "acme/facture-api"), Entry("api-devis", "acme/checkout-api"), Entry("api-privee", "acme/facture-api")]);

        var lost = (await Apis().ReadAsync([], Token)).Lost(repository => repository == Of("acme/checkout-api") ? Checkout : ApiOwner.Common());

        Assert.Equal([new ApiName("api-facture")], lost);
    }

    [Fact]
    public async Task The_partners_of_an_API_are_told_even_when_the_catalogue_holds_it_no_more() =>
        Assert.Equal([new NamedPartner(Lumen.Id, "Lumen Bank")], await Apis().PartnersOfAsync(new ApiName("api-paiement"), Token));

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(entries.Count == 0 ? null : InternalCatalogue.Of(entries, DateTimeOffset.UnixEpoch));

    public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(privates.Select(api =>
        KeyValuePair.Create(new ApiName(api), VisibilityDecisions.Of([new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private),
            new VisibilityTrace(new VisibilityDecider("Claire", new TeamSpaceId("checkout")), DateTimeOffset.UnixEpoch))])))));

    Task<PartnerDecisions> IKeptPartnerDecisionsGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerDecisions.Of(
        new[] { Lumen, Gone }.Select(company => new PartnerDecision(new PartnerMove(new PartnerOpening(new ApiName("api-paiement"), company.Id), PartnerDecisionKind.Opening),
            new PartnerDecisionTrace(new PartnerDecider("Claire"), DateTimeOffset.UnixEpoch)))));

    public Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerMaskDecisions.None);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private CatalogueAssignableApis Apis() => new(this, this, new PartnersOf(Lumen));

    private static ServedApi Served(string api) => new(ApiIdentity.Of(api, "1.0"), ApiProtocol.Rest);

    private static CatalogueEntry Entry(string api, ApiOwner owner) => new(Served(api), new ApiImport(owner, new ImportDate(null)));

    /// <summary>An API assigned to checkout, whatever this repository, which its importer reads, tells.</summary>
    private static CatalogueEntry Entry(string api, string repository) => new(Served(api),
        new ApiImport(Checkout, new ImportOrigin(new ImportDate(null), new ImportRepositories(null, new ImportingRepositories([Of(repository)], [])))));

    private static RepositoryName Of(string repository) => new(Forge.GitHub, repository);
}
