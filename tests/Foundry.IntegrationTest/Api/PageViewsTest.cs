using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Foundry.Api.Access;
using Foundry.Api.Catalogue;
using Foundry.Api.ContractAudits;
using Foundry.Api.Proposals;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Api;

/// <summary>Each list given by pages holds the rows of its page alone (#1022).</summary>
public sealed class PageViewsTest
{
    private static readonly Paging Second = new(2, 1);
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;
    private static readonly FoundryJsonContext Json = FoundryJsonContext.Default;

    [Fact]
    public void The_personal_tokens_of_a_person() =>
        AssertSecond("tokens", PersonalTokensPageView.Of(new([Token("first"), Token("second")], At, new(true, 90, [])), Second), Json.PersonalTokensPageView);

    [Fact]
    public void The_personal_tokens_an_administrator_looks_after() =>
        AssertSecond("tokens", IssuedTokensPageView.Of(new([new("karim", Token("first")), new("lina", Token("second"))]), Second), Json.IssuedTokensPageView);

    [Fact]
    public void The_migration_guides_published() =>
        AssertSecond("guides", PublishedMigrationGuidesPageView.Of(new([Guide("first"), Guide("second")]), Second), Json.PublishedMigrationGuidesPageView);

    [Fact]
    public void The_migration_guides_to_review() =>
        AssertSecond("guides", MigrationGuidesReviewPageView.Of(new("payments-team", [Guide("first"), Guide("second")]), Second), Json.MigrationGuidesReviewPageView);

    [Fact]
    public void The_changes_a_partner_reads() =>
        AssertSecond("versions", PartnerChangesPageView.Of(new("acme", [new("first", "3.0.0", false, null, []), new("second", "3.0.0", false, null, [])]), Second), Json.PartnerChangesPageView);

    [Fact]
    public void The_notices_to_the_consumers() =>
        AssertSecond("notices", ConsumerNoticesView.Of(new([new("first", "1", "2", At, []), new("second", "1", "2", At, [])]), Second), Json.ConsumerNoticesView);

    [Fact]
    public void The_delivered_examples() =>
        AssertSecond("entries", DeliveredExamplesView.Of(new(new[] { Delivery("first"), Delivery("second") }.ToValueList(), null, false), Second), Json.DeliveredExamplesView);

    [Fact]
    public void The_audited_contracts() =>
        AssertSecond("contracts", AuditOverviewPageView.Of(new("v1", [], [Audit("first"), Audit("second")], [], [], []), Second), Json.AuditOverviewPageView);

    private static void AssertSecond<TView>(string list, TView view, JsonTypeInfo<TView> type)
    {
        var answer = JsonSerializer.SerializeToElement(view, type);

        var row = Assert.Single(answer.GetProperty(list).EnumerateArray()).GetRawText();
        Assert.Contains("\"second\"", row, StringComparison.Ordinal);
        Assert.Equal("""{"number":2,"size":1,"total":2}""", answer.GetProperty("page").GetRawText());
    }

    private static PersonalTokenViewModel Token(string name) => new(name, name, "payments-team", "reading", new DateOnly(2026, 12, 31), false, false, null, false, null);

    private static MigrationGuideViewModel Guide(string id) =>
        new(id, "2.4.1", "3.0.0", "refunds.create", "POST /refunds", new("request", [], "required", string.Empty, "added", "breaking"), null, MigrationGuideViewModel.Accepted, null, null, null);

    private static DeliveredExampleEntry Delivery(string example) =>
        new("acme", "1", "GET /", example, "nominal", Array.Empty<string>().ToValueList(), null, At, new("https://forge.example.test/1", "1"), "opened", false, null);

    private static AuditOverviewView.AuditSummaryView Audit(string key) => new(key, "acme", "1", "microcks", "acme.yaml", "v1", 0, 0, [], "1970-01-01T00:00:00Z", "primary");
}
