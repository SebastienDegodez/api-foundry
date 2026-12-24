using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>
/// The partner companies as the decisions leave them (FR-603): since when an issuer federates a company, what the settings seed
/// after a withdrawal, the addresses of a portal, and the company a decision is about.
/// </summary>
public sealed class PartnerCompaniesTest
{
    private static readonly FederatedCompany Lumen = Company("Lumen Bank", "https://login.lumenbank.example");

    // What was issued before the first declaration may be its own: its people could be signed in before it was told.
    [Fact]
    public void A_company_declared_once_and_whose_issuer_never_changed_has_no_beginning()
    {
        var renamed = Lumen.Become(Lumen.Portal.Renamed("Lumen Group"), Lumen.Federation);

        var known = Known(Decided(PartnerCompanyChange.Declaring(Lumen), 1), Decided(PartnerCompanyChange.Changing(Lumen, renamed), 2));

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

    private static FederatedCompany Company(string name, string issuer) =>
        new(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of("marc.roy@lumenbank.example")));

    private static PartnerCompanies Known(params PartnerCompanyDecision[] decisions) =>
        decisions.Aggregate(PartnerCompanies.None, (known, decision) => known.Once(decision));

    private static PartnerCompanyDecision Decided(PartnerCompanyChange change, int day) =>
        new(change, new PartnerSignature(new PartnerDeclarationId(Guid.NewGuid()), new PartnerDecisionTrace(new PartnerDecider("Nadia"), Day(day))));

    private static DateTimeOffset Day(int day) => new(2027, 2, day, 10, 0, 0, TimeSpan.Zero);
}
