using Foundry.Api.Catalogue;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// NFR-05, the .NET half of the test of coherence between the fiche of an API and its context for an agent (EP-002-S02,
/// AC-02, AC-03): one document of the fiche of acme-payments, its card in the catalogue and its page, as the entry point
/// answers them in JSON (<c>acme-payments.catalogue.json</c>, <c>acme-payments.page.json</c>) and as Foundry writes them in
/// Markdown in French (<c>acme-payments.fr.md</c>), all in <c>tests/Resources/reference/api-context/</c>. The web UI renders
/// the card and the page from the same JSON and compares them with the same Markdown
/// (<c>webui/src/app/ApiContextParity.test.tsx</c>): a change of either writing that the other does not follow fails one of
/// the two. A page « ancienne » is written « ancienne » in the Markdown too.
/// </summary>
public sealed class ApiContextParityTest
{
    private static readonly string Reference = Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "api-context");

    private static readonly DateTimeOffset LastPass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly TimeSpan Age = TimeSpan.FromMinutes(40);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly ApiOwner PaymentsTeam = ApiOwner.Of([new TeamSpaceId("payments-team")]);

    /// <summary>
    /// The catalogue of the last pass of 2026-12-09 at 10:20, read 40 minutes later: acme-payments, its divergences checked and
    /// its contract audited by that pass, 61 examples reviewed, the last delivered on 2026-12-08; read by a member of
    /// payments-team, who counts it among « Mes API » (EP-001-S19); its contract confronted with the traffic, none of its
    /// examples replayed yet, its owner known (EP-001-S20).
    /// </summary>
    private static readonly CatalogueViewModel Catalogue = new([
        new CatalogueApiViewModel(Payments, PaymentsTeam, "REST", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero), new CatalogueAuditViewModel(0, 2, LastPass, null))
        {
            Divergences = new CatalogueDivergencesViewModel(0, 0, 0, LastPass, Age),
            Examples = new CatalogueExamplesViewModel(61, new DateTimeOffset(2026, 12, 8, 16, 30, 0, TimeSpan.Zero)),
        },
    ])
    {
        VerifiedAt = LastPass,
        Age = Age,
        Stale = false,
        Protocols = ApiProtocols.Known,
        MyTeams = [new TeamSpaceId("payments-team")],
        Counts = new(1, 1, new(1, 1, 0)),
        Reliability = new(new(1, 1), 0, new(1, 1)),
    };

    /// <summary>The page of acme-payments as the same pass kept it: its two operations, one of them observed in the traffic.</summary>
    private static readonly ApiOperationViewModel Page = new(
        Payments,
        PaymentsTeam,
        "https://microcks.acme.internal/rest/acme-payments/2.3.0",
        LastPass,
        false,
        [new("payments.capture", "POST /payments/{paymentId}/capture", "paiements", []), new("refunds.create", "POST /refunds", "remboursements", [new("amount", "body", true)])],
        null)
    {
        Protocol = "REST",
        Downloadable = true,
        Traffic = new ApiTrafficViewModel(1, 2, LastPass, Age, false),
    };

    [Fact]
    public void The_card_of_acme_payments_is_answered_as_the_JSON_of_reference()
    {
        var answered = JsonNode.Parse(JsonSerializer.Serialize(CatalogueView.Of(Catalogue), FoundryJsonContext.Default.CatalogueView));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(Reference, "acme-payments.catalogue.json"))), answered), answered?.ToJsonString());
    }

    [Fact]
    public void The_page_of_acme_payments_is_answered_as_the_JSON_of_reference()
    {
        var answered = JsonNode.Parse(JsonSerializer.Serialize(ApiOperationView.Of(Page), FoundryJsonContext.Default.ApiOperationView));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(Reference, "acme-payments.page.json"))), answered), answered?.ToJsonString());
    }

    [Fact]
    public void The_same_card_and_page_are_written_as_the_Markdown_of_reference()
    {
        var context = Written(Catalogue, Page);

        Assert.Equal(File.ReadAllText(Path.Combine(Reference, "acme-payments.fr.md")).ReplaceLineEndings("\n"), context);
    }

    // AC-03: the page « ancienne » beyond the threshold, the Markdown « ancienne » on the same date
    [Fact]
    public void A_stale_page_is_written_stale_on_the_same_date()
    {
        var context = Written(Catalogue with { Stale = true }, Page with { Stale = true });

        Assert.Contains("\nvérifié le 2026-12-09 10:20 UTC · ancienne\n", context, StringComparison.Ordinal);
    }

    private static string Written(CatalogueViewModel catalogue, ApiOperationViewModel page) =>
        new WriteApiContextUseCase(new MessagesOperationContextWording()).Handle(new WriteApiContextQuery(catalogue, page, Language.French));
}
