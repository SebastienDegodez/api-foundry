using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Api.Catalogue;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// NFR-05, the .NET half of the test of coherence between the « Changements » page of an API and its Markdown for an agent
/// (EP-003-S09, AC-05): one document of the page of acme-orders v2.4.1 → v3.0.0, as the entry point answers it in JSON
/// (<c>acme-orders.changes.json</c>) and as Foundry writes it in Markdown in French (<c>acme-orders.fr.md</c>), both in
/// <c>tests/Resources/reference/changes-context/</c>: status loses PENDING, its guide published by orders-team on
/// 2026-12-08; customerId becomes required, its guide in review; a new operation of tracking, compatible. The web UI renders
/// the page from the same JSON and compares it with the same Markdown (<c>webui/src/app/CatalogueWithChanges/ChangesContextParity.test.tsx</c>):
/// a change, a classification or a guide that one writing says and the other does not fails one of the two. The Markdown since a
/// version (<c>acme-payments.since-2.3.0.fr.md</c>), which the tool get_changes answers, is held to its page the same way.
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
                                "if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner();") { ReadableByAgents = true },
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
        var answered = JsonNode.Parse(JsonSerializer.Serialize(ApiChangesView.Of(Page, new Paging(1, Paging.Most)), FoundryJsonContext.Default.ApiChangesView));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(Reference, "acme-orders.changes.json"))), answered), answered?.ToJsonString());
    }

    [Fact]
    public void The_same_page_is_written_as_the_Markdown_of_reference()
    {
        Assert.Equal(File.ReadAllText(Path.Combine(Reference, "acme-orders.fr.md")).ReplaceLineEndings("\n"), Written(Page));
    }

    /// <summary>
    /// The page of acme-payments once 3.0.0 is in force: customerId becomes required, its guide published by payments-team;
    /// coupon is removed, its guide in review; note is added, compatible.
    /// </summary>
    private static readonly ApiChangesViewModel Payments = new([
        new VersionComparisonViewModel("2.3.0", "3.0.0", VersionComparisonViewModel.Merged, new DateTimeOffset(2026, 12, 10, 14, 5, 0, TimeSpan.Zero),
            new ProposingPullRequestViewModel("acme/payments-contracts", 12, new Uri("https://github.com/acme/payments-contracts/pull/12"), "c0ffee2"),
            Compared, false,
            [
                new OperationChangesViewModel("refunds.create", "POST /refunds", [
                    new ApiChangeViewModel("request", ["body", "customerId"], "required", string.Empty, "added", "breaking")
                    {
                        Guide = new ChangeGuideViewModel(true, "Envoyez customerId, l'identifiant du client.",
                            new MigrationCallsViewModel("remboursement", "new() { Amount = 1250 }", "new() { Amount = 1250, CustomerId = \"c-1\" }") { ReadableByAgents = true },
                            "payments-team", new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero), false),
                    },
                    new ApiChangeViewModel("request", ["body", "coupon"], "property", string.Empty, "removed", "breaking") { Guide = ChangeGuideViewModel.Unpublished },
                    new ApiChangeViewModel("request", ["body", "note"], "property", string.Empty, "added", "compatible"),
                ]),
            ]),
    ])
    {
        ImportedAt = new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero),
        VerifiedAt = new DateTimeOffset(2026, 12, 12, 8, 0, 0, TimeSpan.Zero),
    };

    [Fact]
    public void A_gRPC_service_is_answered_with_its_elements_their_effects_and_the_names_of_the_other_service()
    {
        var comparison = Page.Comparisons[0] with
        {
            ProposedApi = "acme.payments.v2.RefundService",
            LeftAside = "acme.payments.v1.RefundService",
            Operations =
            [
                new OperationChangesViewModel("RefundRequest", "MESSAGE RefundRequest", [
                    new ApiChangeViewModel("sent", ["amount"], "renumbered", "2 → 6", "added", "breaking") { Effects = new("broken", "kept") },
                ]) { Grpc = new("message", "RefundRequest", ["CreateRefund"], 0) },
            ],
        };

        var answered = JsonNode.Parse(JsonSerializer.Serialize(ApiChangesView.Of(new ApiChangesViewModel([comparison]) { Grpc = true }, new Paging(1, Paging.Most)), FoundryJsonContext.Default.ApiChangesView))!;

        var told = answered["comparisons"]![0]!;
        var operation = told["operations"]![0]!;
        Assert.Multiple(
            () => Assert.Equal("acme.payments.v2.RefundService", (string?)told["proposedApi"]),
            () => Assert.Equal("acme.payments.v1.RefundService", (string?)told["leftAside"]),
            () => Assert.Equal("message", (string?)operation["grpc"]?["kind"]),
            () => Assert.Equal("broken", (string?)operation["changes"]![0]!["effects"]?["exchanges"]));
    }

    // The tool get_changes answers the Markdown since a version: the page is the JSON the web UI renders and compares with it.
    [Fact]
    public void The_page_of_acme_payments_and_its_Markdown_since_a_version_are_those_of_reference()
    {
        var answered = JsonNode.Parse(JsonSerializer.Serialize(ApiChangesView.Of(Payments, new Paging(1, Paging.Most)), FoundryJsonContext.Default.ApiChangesView));
        var since = Written(Payments with { Since = new ChangesSinceViewModel("2.3.0", "3.0.0", true, []) }, "acme-payments");

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(Reference, "acme-payments.changes.json"))), answered), answered?.ToJsonString());
        Assert.Equal(File.ReadAllText(Path.Combine(Reference, "acme-payments.since-2.3.0.fr.md")).ReplaceLineEndings("\n"), since);
    }

    // The same words for the same version, whether the agent reads the whole page or the changes since a version.
    [Fact]
    public void A_version_is_written_alike_on_the_whole_page_and_since_a_version()
    {
        var since = Written(Payments with { Since = new ChangesSinceViewModel("2.3.0", "3.0.0", true, []) }, "acme-payments");

        Assert.Equal(FromTheVersion(Written(Payments, "acme-payments")), FromTheVersion(since));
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

    private static string FromTheVersion(string markdown) => markdown[markdown.IndexOf("\n## v2.3.0", StringComparison.Ordinal)..];

    private static string Written(ApiChangesViewModel page, string api = "acme-orders") =>
        new WriteChangesContextUseCase(new MessagesOperationContextWording()).Handle(new WriteChangesContextQuery(new ApiName(api), page, Language.French));
}
