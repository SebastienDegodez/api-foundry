using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerOpenings;

/// <summary>
/// The rules of the openings to partner companies (FR-601, P6.1, principle 7), decided in the issue rather than in a
/// criterion (Q1): an API is internal by default; the last decision about an API and a company decides; a move that changes
/// nothing traces nothing; the view of a company lists the APIs with a contract open to it alone, by name, dated by the pass.
/// </summary>
public sealed class PartnerDecisionsTest
{
    private static readonly PartnerCompanyId Lumen = new("lumen-bank");
    private static readonly PartnerCompanyId Orion = new("orion-credit");
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly ApiName Ledger = new("acme-ledger");
    private static readonly DateTimeOffset Pass = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Every_API_is_internal_before_the_first_decision()
    {
        Assert.False(PartnerDecisions.None.IsOpen(new PartnerOpening(Payments, Lumen)));
        Assert.Empty(PartnerDecisions.None.OpenTo(Lumen));
        Assert.Empty(PartnerDecisions.None.About(Payments));
    }

    [Fact]
    public void The_last_decision_about_an_API_and_a_company_decides_and_another_company_is_untouched()
    {
        var decisions = PartnerDecisions.Of([
            Decision(Payments, Lumen, PartnerDecisionKind.Opening, 1),
            Decision(Ledger, Lumen, PartnerDecisionKind.Opening, 2),
            Decision(Payments, Orion, PartnerDecisionKind.Opening, 3),
            Decision(Ledger, Lumen, PartnerDecisionKind.Closing, 4),
        ]);

        Assert.True(decisions.IsOpen(new PartnerOpening(Payments, Lumen)));
        Assert.False(decisions.IsOpen(new PartnerOpening(Ledger, Lumen)));
        Assert.Equal([Payments], decisions.OpenTo(Lumen));
        Assert.Equal([Payments], decisions.OpenTo(Orion));
        Assert.Equal([4, 2], decisions.About(Ledger).Select(decision => decision.Trace.At.Day));
    }

    [Fact]
    public void A_move_that_changes_nothing_traces_nothing()
    {
        var trace = new PartnerDecisionTrace(new PartnerDecider("Inès"), Pass);
        var open = PartnerDecisions.Of([Decision(Payments, Lumen, PartnerDecisionKind.Opening, 1)]);

        Assert.Null(open.Decide(new PartnerMove(new PartnerOpening(Payments, Lumen), PartnerDecisionKind.Opening), trace));
        Assert.Null(PartnerDecisions.None.Decide(new PartnerMove(new PartnerOpening(Payments, Lumen), PartnerDecisionKind.Closing), trace));
        var closing = open.Decide(new PartnerMove(new PartnerOpening(Payments, Lumen), PartnerDecisionKind.Closing), trace);
        Assert.Equal(new PartnerDecision(new PartnerMove(new PartnerOpening(Payments, Lumen), PartnerDecisionKind.Closing), trace), closing);
        Assert.False(closing!.Opens);
        Assert.Equal((Payments, Lumen), (closing.Api, closing.Company));
    }

    [Fact]
    public void The_view_of_a_company_lists_the_APIs_with_a_contract_open_to_it_by_name_dated_by_the_pass()
    {
        var catalogue = InternalCatalogue.Of([
            Entry("acme-payments", "2.3.0"), Entry("Acme-Billing", "1.0.0"), Entry("acme-ledger", "1.4.0"),
            CatalogueEntry.WithoutContract(new ServedApi(ApiIdentity.Of("label-printer", "1.0.0"), ApiProtocol.Rest), ApiOwner.Of([new TeamSpaceId("labelling-team")]),
                new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.Accepted, new ReviewDates(Pass, Pass)), new ProposedShape([]))),
        ], Pass);
        var decisions = PartnerDecisions.Of([
            Decision(Payments, Lumen, PartnerDecisionKind.Opening, 1), Decision(new ApiName("Acme-Billing"), Lumen, PartnerDecisionKind.Opening, 1),
            Decision(new ApiName("label-printer"), Lumen, PartnerDecisionKind.Opening, 1), Decision(Ledger, Orion, PartnerDecisionKind.Opening, 1),
            Decision(new ApiName("acme-gone"), Lumen, PartnerDecisionKind.Opening, 1),
        ]);

        var view = PartnerCatalogue.Project(Lumen, catalogue, decisions);

        Assert.Equal(Lumen, view.Company);
        Assert.Equal([new PartnerApi(ApiIdentity.Of("Acme-Billing", "1.0.0"), Pass), new PartnerApi(ApiIdentity.Of("acme-payments", "2.3.0"), Pass)], view.Apis);
        Assert.Equal(new PartnerApi(ApiIdentity.Of("acme-payments", "2.3.0"), Pass), view.Find(Payments));
        Assert.Null(view.Find(Ledger));
        Assert.Empty(PartnerCatalogue.Project(Lumen, null, decisions).Apis);
    }

    [Fact]
    public void A_view_lists_its_APIs_by_name_regardless_of_case_two_names_that_differ_by_case_the_upper_case_first()
    {
        var view = PartnerCatalogue.Of(Lumen, [new PartnerApi(ApiIdentity.Of("orders", "1.0.0"), Pass), new PartnerApi(ApiIdentity.Of("Orders", "1.0.0"), Pass),
            new PartnerApi(ApiIdentity.Of("Billing", "1.0.0"), Pass)]);

        Assert.Equal(["Billing", "Orders", "orders"], view.Apis.Select(api => api.Name.Value));
    }

    [Theory]
    [InlineData("pay", new[] { "acme-payments" })]
    [InlineData("acme", new[] { "Acme-Billing", "acme-payments" })]
    [InlineData("acme bill", new[] { "Acme-Billing" })]
    [InlineData("ments", new string[0])]
    [InlineData("ledger", new string[0])]
    [InlineData("  ", new string[0])]
    public void The_search_finds_the_APIs_of_the_view_whose_name_each_word_typed_starts(string typed, string[] found)
    {
        var view = PartnerCatalogue.Of(Lumen, [new PartnerApi(ApiIdentity.Of("acme-payments", "2.3.0"), Pass), new PartnerApi(ApiIdentity.Of("Acme-Billing", "1.0.0"), Pass)]);

        Assert.Equal(found, view.Found(SearchWords.Of(typed)).Select(api => api.Name.Value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_decision_names_who_made_it_and_a_company_its_name(string blank)
    {
        Assert.Throws<ArgumentException>(() => new PartnerDecider(blank));
        Assert.Throws<ArgumentException>(() => new PartnerCompany(Lumen, blank));
        Assert.Equal("Inès", new PartnerDecider(" Inès ").Name);
        Assert.Equal("Lumen Bank", new PartnerCompany(Lumen, " Lumen Bank ").Name);
    }

    [Theory]
    [InlineData("Lumen Bank")]
    [InlineData("lumen/bank")]
    [InlineData("")]
    public void A_partner_company_is_named_by_a_slug(string text)
    {
        Assert.False(PartnerCompanyId.IsPartnerCompany(text));
        Assert.Throws<ArgumentException>(() => new PartnerCompanyId(text));
        Assert.Equal("partner:lumen-bank", Lumen.Group);
    }

    [Fact]
    public void A_decision_identifier_reads_as_its_digits()
    {
        var id = Guid.NewGuid();
        Assert.Equal(id.ToString("N"), new PartnerDecisionId(id).Text);
    }

    private static PartnerDecision Decision(ApiName api, PartnerCompanyId company, PartnerDecisionKind kind, int day) =>
        new(new PartnerMove(new PartnerOpening(api, company), kind), new PartnerDecisionTrace(new PartnerDecider("Inès"), new DateTimeOffset(2026, 12, day, 10, 0, 0, TimeSpan.Zero)));

    private static CatalogueEntry Entry(string name, string version) =>
        new(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)));
}
