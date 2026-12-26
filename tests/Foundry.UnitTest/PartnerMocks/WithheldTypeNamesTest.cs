using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>The names no type of the client of a partner may cite (<see cref="WithheldTypeNames"/>, FR-604, FR-602, FR-607), in any form a type takes, but a word the partner reads.</summary>
public sealed class WithheldTypeNamesTest
{
    private static readonly OperationKey Payments = new("GET /payments");

    [Theory]
    [InlineData("ledger", "LedgerEntry")]
    [InlineData("ledger", "LEDGERENTRY")]
    [InlineData("ledger", "ledgerentry")]
    [InlineData("ledger", "Ledgers")]
    [InlineData("ledgers", "LedgerEntry")]
    [InlineData("category", "CategoriesPage")]
    [InlineData("categories", "CategoryPage")]
    [InlineData("movies", "MoviePage")]
    [InlineData("tax", "TaxesPage")]
    [InlineData("batches", "BatchRefund")]
    [InlineData("addresses", "AddressPage")]
    [InlineData("statuses", "StatusPage")]
    [InlineData("taxes", "TaxPage")]
    [InlineData("dishes", "DishPage")]
    [InlineData("quizzes", "QuizzPage")]
    [InlineData("databases", "DatabasePage")]
    [InlineData("payments-team", "PaymentsTeamRefund")]
    [InlineData("riskScore", "RiskScoreEntry")]
    public void A_type_that_cites_one_tells_it(string held, string type) => Assert.True(Names([held], [], []).ToldBy(type));

    [Theory]
    [InlineData("port", "report")]
    [InlineData("order", "Reorder")]
    [InlineData("gas", "GaPage")]
    [InlineData("apis", "ApiPage")]
    [InlineData("address", "AddresPage")]
    public void A_type_that_only_holds_its_letters_tells_nothing(string held, string type) => Assert.False(Names([held], [], []).ToldBy(type));

    // A masked name keeps its accents, a schema cannot.
    [Theory]
    [InlineData("numéroAgent", "NumeroAgentInfo")]
    [InlineData("internalNote", "INTERNALNOTES")]
    public void A_type_that_cites_a_masked_field_or_operation_tells_it(string field, string type)
    {
        Assert.True(Names([], [field], []).ToldBy(type));
        Assert.True(WithheldTypeNames.Of(Masked([field], new OperationId("audits.list")), InternalNames.Of([], []), []).ToldBy("AuditsListPage"));
    }

    // Read as a path, an operationId, the name of the API, a field or a group, in the singular or in the plural.
    [Theory]
    [InlineData("order", "orders")]
    [InlineData("order", "orders.create")]
    [InlineData("orders", "acme-order")]
    [InlineData("order", "orderId")]
    [InlineData("category", "Les catégories")]
    [InlineData("payment-method", "paymentMethods.list")]
    public void A_word_the_partner_reads_tells_nothing(string held, string read)
    {
        var type = held == "category" ? "CategoryPage" : held == "payment-method" ? "PaymentMethodPage" : "OrderCreated";

        Assert.True(Names([held], [], ["capture"]).ToldBy(type));
        Assert.False(Names([held], [], [read]).ToldBy(type));
        Assert.False(Names([], [held], []).And([held], [read]).ToldBy(type));
    }

    // Its words read apart do not tell the whole.
    [Fact]
    public void A_name_of_two_words_read_apart_is_still_told() => Assert.True(Names(["orders-billing"], [], ["orders", "billing"]).ToldBy("OrdersBillingPage"));

    [Fact]
    public void A_schema_only_a_masked_part_uses_is_told_and_so_is_everything_when_the_names_cannot_be_read()
    {
        Assert.True(Names([], [], []).And(["AuditTrail"], []).ToldBy("AuditTrailPage"));
        Assert.False(WithheldTypeNames.None.ToldBy("AuditTrailPage"));
        Assert.True(WithheldTypeNames.Of(Masked([]), InternalNames.Unreadable, ["orders"]).And([], []).ToldBy("Order"));
    }

    private static WithheldTypeNames Names(string[] internals, string[] masked, string[] read) => WithheldTypeNames.Of(Masked(masked), InternalNames.Of(internals, []), read);

    private static MaskedNames Masked(IEnumerable<string> fields, OperationId? operation = null) => MaskedNames.In(
        operation is null ? MaskableContract.Of([]) : MaskableContract.Of([new MaskableOperation(new NamedOperation(new OperationKey("GET /audits"), operation), new MaskableParts([], []))]),
        Domain.Catalogue.PartnerMasks.Of([
            .. fields.Select(field => new PartnerMask(new MaskedField(Payments, new FieldSpot("response 200", field)), null)),
            .. operation is null ? (PartnerMask[])[] : [new PartnerMask(new MaskedOperation(new OperationKey("GET /audits")), null)],
        ]));
}
