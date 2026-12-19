using Foundry.Api.Catalogue;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// NFR-05, the .NET half of the test of coherence between the « Changements » page of an API and its Markdown for an agent
/// (EP-003-S09, AC-05): one document of the page of acme-orders v2.4.1 → v3.0.0, as the entry point answers it in JSON
/// (<c>acme-orders.changes.json</c>) and as Foundry writes it in Markdown in French (<c>acme-orders.fr.md</c>), both in
/// <c>tests/Resources/reference/changes-context/</c>: status loses PENDING, its guide published by orders-team on
/// 2026-12-08; customerId becomes required, its guide in review; a new operation of tracking, compatible. The web UI renders
/// the page from the same JSON and compares it with the same Markdown (<c>webui/src/app/CatalogueWithChanges/ChangesContextParity.test.tsx</c>):
/// a change, a classification or a guide that one writing says and the other does not fails one of the two.
/// </summary>
public sealed class ChangesContextParityTest
{
    private static readonly string Reference = Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "changes-context");
    private static readonly DateTimeOffset Compared = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    /// <summary>The page of acme-orders as the last pass of 2026-12-09 at 08:00 kept it, read on 2026-12-09 at 09:00.</summary>
    private static readonly ApiChangesViewModel Page = new([
        new VersionComparisonViewModel("2.4.1", "3.0.0", VersionComparisonViewModel.Proposed, null,
            new ProposingPullRequestViewModel("acme/orders-contracts", 7, new Uri("https://github.com/acme/orders-contracts/pull/7"), "c0ffee1"),
            Compared, false,
            [
                new OperationChangesViewModel("getOrder", "GET /orders/{id}", [
                    new ApiChangeViewModel("200", ["body", "status"], "enum-value", "PENDING", "removed", "breaking")
                    {
                        Guide = new ChangeGuideViewModel(true, "status sans PENDING",
                            new MigrationCallsViewModel("commande en attente", "if (order.Status == OrderStatus.PENDING) ShowSpinner();",
                                "if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner();"),
                            "orders-team", new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero), false),
                    },
                ]) { Consumers = ["checkout-service"] },
                new OperationChangesViewModel("createOrder", "POST /orders", [
                    new ApiChangeViewModel("request", ["body", "customerId"], "required", string.Empty, "added", "breaking") { Guide = ChangeGuideViewModel.Unpublished },
                ]),
                new OperationChangesViewModel("getOrderTracking", "GET /orders/{id}/tracking", [
                    new ApiChangeViewModel(string.Empty, [], "operation", string.Empty, "added", "compatible"),
                ]),
            ]),
    ])
    {
        ImportedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
        VerifiedAt = Compared,
        Stale = false,
    };

    [Fact]
    public void The_Changes_page_of_acme_orders_is_answered_as_the_JSON_of_reference()
    {
        var answered = JsonNode.Parse(JsonSerializer.Serialize(ApiChangesView.Of(Page), FoundryJsonContext.Default.ApiChangesView));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(Reference, "acme-orders.changes.json"))), answered), answered?.ToJsonString());
    }

    [Fact]
    public void The_same_page_is_written_as_the_Markdown_of_reference()
    {
        Assert.Equal(File.ReadAllText(Path.Combine(Reference, "acme-orders.fr.md")).ReplaceLineEndings("\n"), Written(Page));
    }

    // AC-04: a guide « ancien » on the page is « ancien » in the Markdown, on the same date.
    [Fact]
    public void A_stale_guide_is_written_stale_on_the_same_date()
    {
        var comparison = Page.Comparisons[0];
        var status = comparison.Operations[0].Changes[0];
        var stale = new ApiChangesViewModel([comparison with
        {
            Operations = [comparison.Operations[0] with { Changes = [status with { Guide = status.Guide! with { Stale = true } }] }],
        }]);

        Assert.Contains("\nrelu par orders-team le 2026-12-08 · ancien\n", Written(stale), StringComparison.Ordinal);
    }

    private static string Written(ApiChangesViewModel page) =>
        new WriteChangesContextUseCase(new MessagesOperationContextWording()).Handle(new WriteChangesContextQuery(new ApiName("acme-orders"), page, Language.French));
}
