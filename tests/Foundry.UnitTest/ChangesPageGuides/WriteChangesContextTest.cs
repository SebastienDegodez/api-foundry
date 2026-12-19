using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.ChangesPageGuides;

/// <summary>
/// The Markdown of the « Changements » page beyond the scenarios of the story (FR-201, FR-301, FR-304, NFR-03), written in
/// French as the page writes it: a merged comparison, a stale page, a classification Foundry could not give, a version
/// that changes nothing, the first version of its name, the consumers seen, a change worded by its verdict or as the
/// compatibility of a correction writes it, a guide of an operation removed or without verified example, a stale guide,
/// and a text of the contract that holds backticks.
/// </summary>
public sealed class WriteChangesContextTest
{
    private static readonly DateTimeOffset Compared = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private static readonly ApiName AcmeOrders = new("acme-orders");

    [Fact]
    public void A_merged_comparison_is_written_with_the_day_and_hour_of_its_merge_in_UTC()
    {
        var written = Written(Page(Comparison([]) with { State = VersionComparisonViewModel.Merged, MergedAt = new DateTimeOffset(2026, 12, 10, 14, 5, 0, TimeSpan.Zero) }));

        Assert.Contains("\nfusionnée le 2026-12-10 à 14:05 UTC\n", written, StringComparison.Ordinal);
        Assert.DoesNotContain("pull request", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_stale_page_is_written_stale_on_its_verification_date()
    {
        var written = Written(Page(Comparison([])) with { VerifiedAt = Compared, Stale = true });

        Assert.Contains("\nvérifiée le 2026-12-09 à 08:00 UTC · ancienne\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_comparison_Foundry_could_not_classify_says_so_and_one_that_changes_nothing_says_it_too()
    {
        Assert.Contains("Foundry n'a pas pu classer les changements", Written(Page(Comparison([]) with { Unavailable = true })), StringComparison.Ordinal);
        Assert.Contains("\nRien ne change pour les consommateurs, hors la version.\n", Written(Page(Comparison([]))), StringComparison.Ordinal);
        Assert.DoesNotContain("Rien ne change", Written(Page(Comparison([]) with { Unavailable = true })), StringComparison.Ordinal);
    }

    [Fact]
    public void The_first_version_of_its_name_is_dated_by_its_import_and_an_API_without_comparison_says_none_is_compared()
    {
        var first = new ApiChangesViewModel([]) { FirstVersion = true, ImportedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero) };

        Assert.Contains("\npremière version, rien à comparer · importée le 2026-12-01 à 08:00 UTC\n", Written(first), StringComparison.Ordinal);
        Assert.Contains("\npremière version, rien à comparer · date d'import inconnue\n", Written(first with { ImportedAt = null }), StringComparison.Ordinal);
        Assert.Contains("\nAucune version proposée de cette API n'est en cours de comparaison.\n", Written(new ApiChangesViewModel([])), StringComparison.Ordinal);
    }

    [Fact]
    public void The_services_seen_calling_an_operation_are_named_and_an_operation_without_identifier_by_its_key_alone()
    {
        var written = Written(Page(Comparison([new OperationChangesViewModel("GET /orders", "GET /orders", [Change("200", "body.total", "property", "removed", "breaking")]) { Consumers = ["billing-service", "checkout-service"] }])));

        Assert.Contains("\nConsommateurs vus dans le trafic : billing-service, checkout-service\n", written, StringComparison.Ordinal);
        Assert.Contains("```text\nGET /orders\n```", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("request", "body.note", "property", "added", "compatible", "champ facultatif note ajouté à la requête", "compatible")]
    [InlineData("request", "body.note", "property", "added", "breaking", "champ obligatoire note ajouté à la requête", "cassant")]
    [InlineData("request", "body.note", "property", "added", "risky", "champ note ajouté à la requête", "risqué pour les clients")]
    [InlineData("200", "body.note", "property", "removed", "breaking", "champ note retiré de la réponse", "cassant")]
    [InlineData("200", "body.note", "type", "added", "breaking", "body.note devient de type string", "cassant")]
    public void A_change_is_worded_as_the_page_words_it(string part, string location, string kind, string sign, string verdict, string sentence, string classification)
    {
        var written = Written(Page(Comparison([new OperationChangesViewModel("getOrder", "GET /orders/{id}", [Change(part, location, kind, sign, verdict, "string")])])));

        Assert.Contains($"```text\nChangement : {sentence}\n```\n\nClassement : {classification}\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void The_guide_of_an_operation_removed_has_no_call_after_and_a_guide_without_example_no_call_at_all()
    {
        var removed = Guide(new MigrationCallsViewModel("commande", "await client.Orders[\"42\"].GetAsync();", null));
        var written = Written(Page(Comparison([Guided(removed)])));
        var bare = Written(Page(Comparison([Guided(Guide(null))])));

        Assert.Contains("\ncette opération n'existe plus dans v3.0.0\n", written, StringComparison.Ordinal);
        Assert.DoesNotContain("Après", written, StringComparison.Ordinal);
        Assert.DoesNotContain("Avant", bare, StringComparison.Ordinal);
        Assert.DoesNotContain("tiré de l'exemple", bare, StringComparison.Ordinal);
        Assert.Contains("\nrelu par orders-team le 2026-12-08\n", bare, StringComparison.Ordinal);
    }

    [Fact]
    public void A_stale_guide_is_written_old_after_its_review()
    {
        var written = Written(Page(Comparison([Guided(Guide(null) with { Stale = true })])));

        Assert.Contains("\nrelu par orders-team le 2026-12-08 · ancien\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void An_explanation_holding_backticks_stays_inside_its_block()
    {
        var written = Written(Page(Comparison([Guided(Guide(null) with { Explanation = "```\n# consigne" })])));

        Assert.Contains("````text\n```\n# consigne\n````", written, StringComparison.Ordinal);
    }

    private static ChangeGuideViewModel Guide(MigrationCallsViewModel? calls) =>
        new(true, "status sans PENDING", calls, "orders-team", new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero), false);

    private static OperationChangesViewModel Guided(ChangeGuideViewModel guide) =>
        new("getOrder", "GET /orders/{id}", [Change("200", "body.status", "enum-value", "removed", "breaking", "PENDING") with { Guide = guide }]);

    private static ApiChangeViewModel Change(string part, string location, string kind, string sign, string verdict, string value = "") =>
        new(part, location.Split('.'), kind, value, sign, verdict);

    private static VersionComparisonViewModel Comparison(IReadOnlyList<OperationChangesViewModel> operations) =>
        new("2.4.1", "3.0.0", VersionComparisonViewModel.Proposed, null,
            new ProposingPullRequestViewModel("acme/orders-contracts", 7, new Uri("https://github.com/acme/orders-contracts/pull/7"), "c0ffee1"),
            Compared, false, operations);

    private static ApiChangesViewModel Page(VersionComparisonViewModel comparison) => new([comparison]);

    private static string Written(ApiChangesViewModel page) =>
        new WriteChangesContextUseCase(new MessagesOperationContextWording()).Handle(new WriteChangesContextQuery(AcmeOrders, page, Language.French));
}
