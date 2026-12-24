using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Recette;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>
/// What the import of a partner company proposes and how each owner team answers it, rule by rule, beyond the scenarios (FR-601,
/// FR-603, NFR-A02).
/// </summary>
public sealed class PartnerProposalsTest
{
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly ApiName Orders = new("acme-orders");
    private static readonly PartnerCompanyId Lumen = new("lumen-bank");
    private static readonly PartnerDecisionTrace Trace = new(new PartnerDecider("Nadia"), new DateTimeOffset(2027, 3, 1, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void An_opening_is_proposed_for_each_API_named_that_a_team_owns()
    {
        var entries = Entries(Entry(Payments, "payments-team"), Entry(Orders), Entry(new ApiName("acme-refunds"), "payments-team"));

        var proposed = ProposedOpenings.Among(entries, new HashSet<ApiName> { Payments, Orders, new("acme-gone") });

        Assert.Equal([new ProposedOpening(Payments, Owner("payments-team"))], proposed);
        Assert.Equal([Payments], proposed.Names());
    }

    [Fact]
    public void An_opening_is_proposed_as_long_as_one_of_its_teams_owns_the_API()
    {
        var proposed = ProposedOpenings.Of([new ProposedOpening(Payments, Owner("payments-team", "billing-team"))]);

        Assert.True(proposed.Hold(Entry(Payments, "billing-team", "orders-team")));
        Assert.False(proposed.Hold(Entry(Payments, "orders-team")));
        Assert.False(proposed.Hold(Entry(Payments)));
        Assert.False(proposed.Hold(Entry(Orders, "payments-team")));
    }

    [Fact]
    public void An_opening_awaits_the_company_imported_until_a_decision_whatever_it_is()
    {
        var known = Imported();
        var entry = Entry(Payments, "payments-team");

        Assert.True(known.Awaits(Lumen, entry, Decided(Orders, PartnerDecisionKind.Opening)));
        foreach (var kind in Enum.GetValues<PartnerDecisionKind>())
        {
            Assert.False(known.Awaits(Lumen, entry, Decided(Payments, kind)));
        }

        Assert.False(known.Awaits(new PartnerCompanyId("orion-credit"), entry, PartnerDecisions.None));
        Assert.False(known.Beside([new PartnerDeclaration(Company("lumen-bank"), null)]).Awaits(Lumen, entry, PartnerDecisions.None));
    }

    [Fact]
    public void The_openings_proposed_are_those_of_the_present_partnership_and_of_the_import_asked()
    {
        var known = Imported();
        var import = Assert.Single(known.Journal);
        Assert.Equal([Payments], known.Journal.ProposedTo(Lumen).Names());
        Assert.Equal([Payments], known.Journal.ProposedBy(import.By.Id).Names());
        Assert.Empty(known.Journal.ProposedBy(new PartnerDeclarationId(Guid.NewGuid())));

        var withdrawn = known.Once(new OrdinaryPartnerCompanyDecision(PartnerCompanyChange.Withdrawing(import.Change.Known), Signed()));
        var again = Company("lumen-bank").Beginning(withdrawn.Journal);
        var typed = withdrawn.Once(new OrdinaryPartnerCompanyDecision(PartnerCompanyChange.Declaring(again), Signed()));

        Assert.Empty(typed.Journal.ProposedTo(again.Id));
        Assert.False(typed.Awaits(again.Id, Entry(Payments, "payments-team"), PartnerDecisions.None));
    }

    [Theory]
    [InlineData(PartnerDecisionKind.Opening, PartnerDecisionKind.Dismissal)]
    [InlineData(PartnerDecisionKind.Dismissal, PartnerDecisionKind.Opening)]
    public void An_answer_is_new_once_and_the_other_one_is_refused_after_it(PartnerDecisionKind first, PartnerDecisionKind other)
    {
        var known = Imported();
        var entry = Entry(Payments, "payments-team");

        Assert.True(known.AdmitsAnswer(Move(Payments, first), entry, PartnerDecisions.None));
        Assert.False(known.AdmitsAnswer(Move(Payments, first), entry, Decided(Payments, first)));
        var refused = Assert.Throws<PartnerOpeningNotAwaitedException>(() => known.AdmitsAnswer(Move(Payments, other), entry, Decided(Payments, first)));
        Assert.Equal((Payments, "Lumen Bank"), (refused.Api, refused.Company));
        // Closed since it was opened: its last decision is neither answer, and it is no longer to be confirmed.
        Assert.Throws<PartnerOpeningNotAwaitedException>(() => known.AdmitsAnswer(Move(Payments, first), entry, Decided(Payments, PartnerDecisionKind.Closing)));
    }

    [Fact]
    public void A_dismissal_leaves_the_API_closed_even_after_an_opening_made_at_once()
    {
        var decided = PartnerDecisions.Of([Decision(Payments, PartnerDecisionKind.Opening), Decision(Payments, PartnerDecisionKind.Dismissal)]);

        Assert.False(decided.IsOpen(new PartnerOpening(Payments, Lumen)));
        Assert.Empty(decided.OpenTo(Lumen));
    }

    // The slug of a file and the address of its portal are both taken by the declaration; a change takes the new address alone.
    [Fact]
    public void A_declaration_takes_its_slug_and_its_address_and_a_change_its_new_address()
    {
        var moved = Company("lumen-group");
        var known = PartnerCompanies.None.Once(new OrdinaryPartnerCompanyDecision(PartnerCompanyChange.Declaring(moved), Signed()));

        foreach (var address in new[] { "lumen-bank", "lumen-group" })
        {
            var other = new FederatedCompany(PartnerCompany.At(new PartnerCompanyId("orion-credit"), "Orion Credit", PortalAddress.Of(address)), Federation("https://sso.orion.example"));
            Assert.Equal("Lumen Bank", Assert.Throws<PartnerPortalAddressTakenException>(() => known.Admit(PartnerCompanyChange.Declaring(other))).Company);
        }

        var slug = new FederatedCompany(PartnerCompany.At(new PartnerCompanyId("lumen-group"), "Orion Credit", PortalAddress.Of("orion-credit")), Federation("https://sso.orion.example"));
        Assert.Throws<PartnerPortalAddressTakenException>(() => known.Admit(PartnerCompanyChange.Declaring(slug)));
        var again = moved.Become(moved.Portal.MovedTo(PortalAddress.Of("lumen")), moved.Federation);
        Assert.Equal(["lumen"], PartnerCompanyChange.Changing(moved, again).TakenAddresses.Select(address => address.Value));
        Assert.Empty(PartnerCompanyChange.Changing(moved, moved).TakenAddresses);
    }

    [Fact]
    public void An_export_names_what_is_seen_sorted_counts_what_is_hidden_and_leaves_out_what_is_gone()
    {
        var (hidden, gone, closed) = (new ApiName("acme-ledger"), new ApiName("acme-gone"), new ApiName("acme-closed"));
        var entries = Entries(Entry(new ApiName("Zeta"), "a"), Entry(Payments, "a"), Entry(Orders, "a"), Entry(hidden, "a"), Entry(closed, "a"), Entry(new ApiName("acme-other"), "a"));

        var exported = ExportedOpenings.Of(new HashSet<ApiName> { Payments, Orders, new("Zeta"), hidden, gone }, new HashSet<ApiName> { hidden, new("acme-other") }, entries);

        Assert.Equal(["Zeta", "acme-orders", "acme-payments"], exported.Named.Select(api => api.Value));
        Assert.Equal(1, exported.Unnamed);
    }

    [Fact]
    public async Task Nothing_is_exported_nor_told_of_an_import_before_the_catalogue_is_read_nor_to_anyone_but_an_administrator()
    {
        var (companies, catalogue, files) = (new Known(Imported()), new KeptApis(), new PartnerCompanyFiles());
        var file = System.Text.Encoding.UTF8.GetBytes(files.Write(new PartnerCompanyExport(Company("lumen-bank"), new ExportedOpenings([Payments], 0))));
        var id = Assert.Single(companies.Companies.Journal).By.Id;

        Task<PartnerCompanyImportViewModel> ReadAsync(SignedInUser person) =>
            new ReadPartnerCompanyImportUseCase(person, files, catalogue, companies).HandleAsync(new ReadPartnerCompanyImportQuery(id, file), Token);

        await Assert.ThrowsAsync<CatalogueNotReadYetException>(() =>
            new ExportPartnerCompanyUseCase(SignedInUser.Administrator(), companies, catalogue, new NoPartnerDecisions(), files).HandleAsync(new ExportPartnerCompanyQuery("lumen-bank"), Token));
        await Assert.ThrowsAsync<CatalogueNotReadYetException>(() => ReadAsync(SignedInUser.Administrator()));
        await Assert.ThrowsAsync<NotAnAdministratorException>(() => ReadAsync(SignedInUser.ManagerOf("payments-team")));

        catalogue.Hold(Payments, "payments-team");
        Assert.Equal([Payments], (await ReadAsync(SignedInUser.Administrator())).Awaiting);
    }

    // The rights before the file: a stranger learns nothing of what Foundry thinks of it.
    [Fact]
    public async Task A_file_is_not_even_read_for_anyone_but_an_administrator()
    {
        var import = new ImportPartnerCompanyUseCase(SignedInUser.ManagerOf("payments-team"), null!, new KeptApis(), null!, TimeProvider.System);

        await Assert.ThrowsAsync<NotAnAdministratorException>(() => import.HandleAsync(new ImportPartnerCompanyCommand(new PartnerDeclarationId(Guid.NewGuid()), default, Trace.By), Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>Lumen Bank imported, acme-payments proposed to payments-team.</summary>
    private static PartnerCompanies Imported() => PartnerCompanies.None.Once(new PartnerCompanyImport(
        PartnerCompanyChange.Declaring(Company("lumen-bank")), Signed(), ProposedOpenings.Of([new ProposedOpening(Payments, Owner("payments-team"))])));

    private static FederatedCompany Company(string address) =>
        new(PartnerCompany.At(Lumen, "Lumen Bank", PortalAddress.Of(address)), Federation("https://login.lumenbank.example"));

    private static PartnerFederation Federation(string issuer) => new(PartnerIssuer.Of(issuer), PartnerAdministrator.Of("marc.roy@lumenbank.example"));

    private static PartnerSignature Signed() => new(new PartnerDeclarationId(Guid.NewGuid()), Trace);

    private static PartnerMove Move(ApiName api, PartnerDecisionKind kind) => new(new PartnerOpening(api, Lumen), kind);

    private static PartnerDecision Decision(ApiName api, PartnerDecisionKind kind) => new(Move(api, kind), Trace);

    private static PartnerDecisions Decided(ApiName api, PartnerDecisionKind kind) => PartnerDecisions.Of([Decision(api, kind)]);

    private static ApiOwner Owner(params string[] teams) => ApiOwner.Of(teams.Select(team => new TeamSpaceId(team)));

    private static CatalogueEntry Entry(ApiName api, params string[] teams) =>
        new(new ServedApi(ApiIdentity.Of(api.Value, "1.0.0"), ApiProtocol.Rest), new ApiImport(Owner(teams), new ImportDate(null)));

    private static CatalogueEntries Entries(params CatalogueEntry[] entries) => CatalogueEntries.MostRecentOf(entries);

    private sealed class Known(PartnerCompanies companies) : IPartnerCompaniesGateway
    {
        public PartnerCompanies Companies => companies;

        public Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(companies);
    }
}
