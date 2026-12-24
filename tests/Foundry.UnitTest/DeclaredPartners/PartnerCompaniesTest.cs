using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>
/// The partner companies as the decisions leave them (FR-603): since when an issuer federates a company, what the settings seed
/// after a withdrawal, the addresses of a portal, the company a decision is about, and what the Administration tells of them.
/// </summary>
public sealed class PartnerCompaniesTest
{
    private static readonly FederatedCompany Lumen = Company("Lumen Bank", "https://login.lumenbank.example");
    private static readonly FederatedCompany Renamed = Lumen.Become(Lumen.Portal.Renamed("Lumen Group"), Lumen.Federation);

    // What was issued before the first declaration may be its own: its people could be signed in before it was told.
    [Fact]
    public void A_company_declared_once_and_whose_issuer_never_changed_has_no_beginning()
    {
        var known = Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1), Decided(PartnerCompanyChange.Changing(Lumen, Renamed), 2));

        Assert.Null(known.BeginningOf(Lumen.Id));
        Assert.Null(known.BeginningOf(new PartnerCompanyId("orion")));
    }

    // Put back, the first issuer begins again: what it had issued before does not come back with it.
    [Fact]
    public void An_issuer_changed_then_put_back_begins_when_it_is_put_back_whatever_else_changes_after()
    {
        var elsewhere = Lumen.Become(Lumen.Portal, Lumen.Federation with { Issuer = PartnerIssuer.Of("https://sso.lumenbank.example") });
        var moved = Lumen.Become(Lumen.Portal.MovedTo(PortalAddress.Of("lumen")), Lumen.Federation);
        var changed = Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1), Decided(PartnerCompanyChange.Changing(Lumen, elsewhere), 2));

        var back = changed.Once(Decided(PartnerCompanyChange.Changing(elsewhere, Lumen), 3)).Once(Decided(PartnerCompanyChange.Changing(Lumen, moved), 4));

        Assert.Equal((Day(2), Day(3)), (changed.BeginningOf(Lumen.Id), back.BeginningOf(Lumen.Id)));
    }

    [Fact]
    public void A_company_declared_again_begins_with_its_new_declaration()
    {
        var withdrawal = Decided(PartnerCompanyChange.Withdrawing(Lumen), 2);
        var gone = Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1), withdrawal);
        var again = Lumen.Beginning(gone.Journal);

        var known = gone.Once(Decided(PartnerCompanyChange.Declaring(again), 3));

        Assert.Equal(new PartnerCompanyId("lumen-bank", withdrawal.By.Id.Value), again.Id);
        Assert.Equal(Day(3), known.BeginningOf(again.Id));
        Assert.Null(known.BeginningOf(Lumen.Id));
    }

    // The settings say no date: a company they seed after its withdrawal begins with it, and starts from nothing.
    [Fact]
    public void A_company_seeded_after_its_withdrawal_is_another_one_that_begins_with_it()
    {
        var withdrawal = Decided(PartnerCompanyChange.Withdrawing(Lumen), 2);
        var norda = Company("Norda Bank", "https://id.nordabank.example");

        var known = Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1), withdrawal).Beside([new(Lumen, null), new(norda, null)]);

        var again = new PartnerCompanyId("lumen-bank", withdrawal.By.Id.Value);
        Assert.Equal([again, norda.Id], known.Select(company => company.Declared.Id));
        Assert.Equal((Day(2), null), (known.BeginningOf(again), known.BeginningOf(norda.Id)));
    }

    [Fact]
    public void A_company_seeded_over_a_declared_one_has_the_name_the_settings_give_it()
    {
        var known = Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1)).Beside([new(Renamed, null)]);

        Assert.Equal("Lumen Group", known.NameOf(Lumen.Id));
    }

    [Fact]
    public void A_former_address_taken_back_is_the_one_the_portal_answers_at_once_among_the_others()
    {
        var addresses = PortalAddresses.Of(Lumen.Id).MovedTo(PortalAddress.Of("lumen")).MovedTo(PortalAddress.Of("lumen-group")).MovedTo(PortalAddress.Of("lumen"));

        Assert.Equal(["lumen", "lumen-group", "lumen-bank"], addresses.Select(address => address.Value));
    }

    // Two companies at one address, which no decision admits: each still has one to show, so that the list is read.
    [Fact]
    public void A_company_whose_every_address_is_another_ones_still_has_an_address()
    {
        var other = Company("Norda Bank", "https://id.nordabank.example");
        var intruder = other with { Company = other.Company with { Portal = new PartnerPortal("Norda Bank", PortalAddresses.Of(Lumen.Id)) } };

        var known = PartnerCompanies.Of([new(Lumen, null), new(intruder, null)]);

        Assert.Equal(["lumen-bank", "lumen-bank"], known.Select(company => known.AddressOf(company.Declared).Value));
    }

    // Its decisions stay in the journal, and name it as it was last.
    [Fact]
    public void A_company_closed_after_it_was_renamed_is_named_by_its_last_name()
    {
        var known = Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1), Decided(PartnerCompanyChange.Changing(Lumen, Renamed), 2)).Closed(Lumen.Id, Guid.NewGuid());

        Assert.Equal("Lumen Group", known.NameOf(Lumen.Id));
    }

    [Theory]
    [InlineData("orion")]
    [InlineData("Lumen Bank")]
    public void No_decision_is_made_about_a_company_the_platform_does_not_know(string company)
    {
        var refused = Assert.Throws<PartnerCompanyUnknownException>(() => Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1)).Decidable(new PartnerCompanyRead(company, null)));

        Assert.Equal(company, refused.Company);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" … ")]
    public void A_company_without_a_name_to_read_is_refused(string? name)
    {
        Assert.Throws<PartnerCompanyNameUnreadableException>(() => PartnerCompany.Named(name));
        Assert.Throws<PartnerCompanyNameUnreadableException>(() => Lumen.Portal.Renamed(name));
    }

    [Fact]
    public async Task A_change_is_told_by_the_name_the_company_had_then_with_each_thing_it_changed()
    {
        var group = Renamed.Become(Renamed.Portal, Lumen.Federation with { Issuer = PartnerIssuer.Of("https://sso.lumenbank.example") });

        var listed = await ListedAsync(Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1), Decided(PartnerCompanyChange.Changing(Lumen, group), 2)));

        Assert.Equal(("Lumen Bank", "change"), (listed.Decisions[0].Company, listed.Decisions[0].Kind));
        Assert.Equal([new("name", "Lumen Bank", "Lumen Group"), new("issuer", "https://login.lumenbank.example", "https://sso.lumenbank.example")], listed.Decisions[0].Changes);
    }

    // The settings seed Lumen Bank after Nadia declared it and changed it: her decisions are not about the one the settings seed.
    [Fact]
    public async Task A_company_seeded_over_a_declared_one_tells_neither_its_change_nor_a_decision_to_give_back()
    {
        var kept = Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1), Decided(PartnerCompanyChange.Changing(Lumen, Renamed), 2));

        var before = Assert.Single((await ListedAsync(kept)).Companies);
        var seeded = Assert.Single((await ListedAsync(kept.Beside([new(Lumen, null)]))).Companies);

        Assert.Equal(("Lumen Group", "Nadia", Day(2), true), (before.Name, before.ChangedBy, before.ChangedAt, before.Revision is not null));
        Assert.Equal(("Lumen Bank", null, null, null), (seeded.Name, seeded.ChangedBy, seeded.ChangedAt, seeded.Revision));
    }

    // Who leaves before the count is not told that it cannot be read.
    [Fact]
    public async Task The_count_of_the_apis_given_up_by_who_asked_is_no_unreadable_count()
    {
        using var leaving = new CancellationTokenSource();
        await leaving.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => ListedAsync(Known(), leaving.Token));
    }

    private static FederatedCompany Company(string name, string issuer) =>
        new(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of("marc.roy@lumenbank.example")));

    private static Task<PartnerCompaniesViewModel> ListedAsync(PartnerCompanies known, CancellationToken? cancellation = null) =>
        new ListPartnerCompaniesUseCase(SignedInUser.Administrator(), new Kept(known), new Kept(known), new Kept(known))
            .HandleAsync(new ListPartnerCompaniesQuery(), cancellation ?? TestContext.Current.CancellationToken);

    private static PartnerCompanies Known(params PartnerCompanyDecision[] decisions) =>
        decisions.Aggregate(PartnerCompanies.None, (known, decision) => known.Once(decision));

    private static OrdinaryPartnerCompanyDecision Decided(PartnerCompanyChange change, int day) =>
        new(change, new PartnerSignature(new PartnerDeclarationId(Guid.NewGuid()), new PartnerDecisionTrace(new PartnerDecider("Nadia"), Day(day))));

    private static DateTimeOffset Day(int day) => new(2027, 2, day, 10, 0, 0, TimeSpan.Zero);

    /// <summary>These companies, without a catalogue nor an opening; the catalogue is given up with its caller.</summary>
    private sealed class Kept(PartnerCompanies known) : IPartnerCompaniesGateway, IKeptCatalogueGateway, IKeptPartnerDecisionsGateway
    {
        Task<PartnerCompanies> IPartnerCompaniesGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult(known);

        Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<InternalCatalogue?>(null);
        }

        Task<PartnerDecisions> IKeptPartnerDecisionsGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerDecisions.None);

        Task<PartnerMaskDecisions> IKeptPartnerDecisionsGateway.ReadMasksAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerMaskDecisions.None);
    }
}
