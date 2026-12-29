using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Api.Catalogue;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// NFR-05, the .NET half of the test of coherence between the page of an operation and its context for an agent
/// (EP-002-S01, AC-05): one document of the page of refunds.create, as the entry point answers it in JSON
/// (<c>refunds-create.json</c>) and as Foundry writes it in Markdown in French (<c>refunds-create.fr.md</c>), both in
/// <c>tests/Resources/reference/operation-context/</c>. The web UI renders its page from the same JSON and compares it with the
/// same Markdown (<c>webui/src/operations/ui/OperationPageView/OperationContextParity.test.tsx</c>): a change of either writing
/// that the other does not follow fails one of the two. API Foundry MCP answers that Markdown byte for byte
/// (<c>Mcp/ApiFoundryMcpOperationTest.cs</c>): the page, the Markdown and the tool say the same thing. The example made of
/// values of a dictionary is on the page, and in the Markdown by its name alone (NFR-02).
/// </summary>
public sealed class OperationContextParityTest
{
    private static readonly string Reference = Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "operation-context");

    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    /// <summary>The pass of 2026-12-09 at 08:30 counted the traffic, 2 h 10 min before the page is read (EP-001-S11).</summary>
    private static readonly DateTimeOffset CountedAt = new(2026, 12, 9, 8, 30, 0, TimeSpan.Zero);

    /// <summary>
    /// The page of refunds.create, as the last pass of 2026-12-09 at 10:40 kept it, with its examples and the traffic counted
    /// of it: one of the two operations observed, refunds.create called 1,284 times, currency in none of them.
    /// </summary>
    private static readonly ApiOperationViewModel Page = new(
        ApiIdentity.Of("acme-payments", "2.3.0"),
        ApiOwner.Of([new TeamSpaceId("payments-team")]),
        "https://microcks.acme.internal/rest/acme-payments/2.3.0",
        new DateTimeOffset(2026, 12, 9, 10, 40, 0, TimeSpan.Zero),
        false,
        [new("payments.capture", "POST /payments/{paymentId}/capture", "paiements", []), new("refunds.create", "POST /refunds", "remboursements", [new("amount", "body", true)])],
        new OperationPageViewModel("refunds.create", "POST /refunds", "remboursements",
        [
            new("paymentId", "body", new("string", null, null, null), true, NoRule),
            new("amount", "body", new("integer", null, null, "centimes"), true,
                NoRule with { Minimum = new CatalogueBound("1", false), Maximum = new CatalogueBound("99999999", false) }) { Meaning = new() { Description = "Montant à rembourser.\nJamais plus que le paiement." } },
            new("currency", "body", new("string", null, null, null), true, NoRule with { Values = ["EUR", "USD", "GBP"] }) { Meaning = new() { Default = "EUR", Example = "USD" } },
            new("reason", "body", new("string", null, null, null), false, NoRule with { MaxLength = 140 }) { Meaning = new() { Deprecated = true } },
        ])
        {
            Description = "Rembourse tout ou partie d'un paiement.",
            Responses = ["201", "422"],
            Answers =
            [
                new("201", true, new("object", null, null, null),
                [
                    new("refundId", "response 201", new("string", null, null, null), true, NoRule),
                    new("status", "response 201", new("string", null, null, null), true, NoRule with { Values = ["pending", "succeeded", "failed"] })
                    {
                        Meaning = new() { Description = "Le remboursement est en attente tant que la banque ne l'a pas confirmé.", Example = "pending" },
                    },
                    new("createdAt", "response 201", new("string", null, "date-time", null), false, NoRule),
                ]) { Description = "Le remboursement créé" },
                new("422", true, new("array", "object", null, null), [new("code", "response 422", new("string", null, null, null), true, NoRule)]),
            ],
            Security = ["http bearer"],
            Examples = new OperationExamplesViewModel(
                [
                    new("remboursement-total", "nominal", "201", "nominal", ["dictionary"], "Inès Garnier",
                        new DateTimeOffset(2026, 12, 8, 9, 12, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 8, 16, 30, 0, TimeSpan.Zero))
                    {
                        Exchange = new("""{"paymentId":"PAY-TEMOIN-001","amount":4500}""", "201", """{"refundId":"REF-TEMOIN-001"}"""),
                    },
                    new("montant-superieur-au-paiement", "error", "422", "declared-error", ["technique"], "Inès Garnier",
                        new DateTimeOffset(2026, 12, 8, 9, 14, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 8, 16, 30, 0, TimeSpan.Zero))
                    {
                        Exchange = new("""{"amount":99999999}""", "422", """{"error":"amount_too_high"}"""),
                        ReadableByAgents = true,
                    },
                ],
                [
                    new("remboursement-partiel", "nominal", "201", "nominal", ["dictionary"], null, null,
                        new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)),
                ]),
            Traffic = new OperationTrafficViewModel(true, 1284, CountedAt, TimeSpan.FromMinutes(130), false,
                [new("paymentId", 1284), new("amount", 1284), new("currency", 0), new("reason", 1102)])
            {
                Consumers = [new("checkout-service", 1244)],
                Unidentified = 40,
            },
        })
    {
        Protocol = "REST",
        Downloadable = true,
        Traffic = new ApiTrafficViewModel(1, 2, CountedAt, TimeSpan.FromMinutes(130), false),
    };

    [Fact]
    public void The_page_of_refunds_create_is_answered_as_the_JSON_of_reference()
    {
        var answered = JsonNode.Parse(JsonSerializer.Serialize(ApiOperationView.Of(Page), FoundryJsonContext.Default.ApiOperationView));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(Reference, "refunds-create.json"))), answered), answered?.ToJsonString());
    }

    [Fact]
    public void The_same_page_is_written_as_the_Markdown_of_reference()
    {
        var context = new WriteOperationContextUseCase(new MessagesOperationContextWording()).Handle(new WriteOperationContextQuery(Page, Language.French));

        Assert.Equal(File.ReadAllText(Path.Combine(Reference, "refunds-create.fr.md")).ReplaceLineEndings("\n"), context);
    }
}
