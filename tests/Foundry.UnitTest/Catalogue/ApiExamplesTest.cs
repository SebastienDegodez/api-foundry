using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The examples delivered for an API (FR-102, FR-104), beyond catalogue-reviewed-examples.feature: an example is an error
/// when its status is 4xx or 5xx, else, without a status, when its technique designs an error response; the count and its
/// date take only the examples a person reviewed, the latest merge whatever the order; the page of an operation takes only
/// its own examples; no example, no count and no date.
/// </summary>
public sealed class ApiExamplesTest
{
    private static readonly OperationKey Refunds = new("refunds.create");
    private static readonly OperationKey Captures = new("payments.capture");
    private static readonly DateTimeOffset Merged = new(2026, 12, 8, 16, 30, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("nominal", "422", ExampleKind.Error)]
    [InlineData("nominal", "400", ExampleKind.Error)]
    [InlineData("nominal", "500", ExampleKind.Error)]
    [InlineData("declared-error", "399", ExampleKind.Nominal)]
    [InlineData("declared-error", "201", ExampleKind.Nominal)]
    [InlineData("declared-error", null, ExampleKind.Error)]
    [InlineData("constraint-negative", null, ExampleKind.Error)]
    [InlineData("constraint-negative", "default", ExampleKind.Error)]
    [InlineData("boundary-values", null, ExampleKind.Nominal)]
    [InlineData("nominal", "-500", ExampleKind.Nominal)]
    [InlineData("nominal", " 422", ExampleKind.Nominal)]
    public void AnExampleIsAnErrorByItsStatusElseByItsTechnique(string technique, string? status, ExampleKind kind)
    {
        Assert.Equal(kind, new ExampleAnswer(technique, status).Kind());
    }

    [Fact]
    public void TheCountAndItsDateTakeOnlyTheExamplesAPersonReviewedTheLatestMergeWhateverTheOrder()
    {
        var examples = ApiExamples.Of(
        [
            Example(Refunds, "remboursement-total", "Inès Garnier", Merged),
            Example(Refunds, "remboursement-partiel", null, Merged.AddDays(2)),
            Example(Captures, "capture-totale", "Lucas Martin", Merged.AddDays(-7)),
        ]);

        Assert.Equal((2, (DateTimeOffset?)Merged), (examples.ReviewedCount(), examples.LastReviewedDeliveryAt()));
    }

    [Fact]
    public void ThePageOfAnOperationTakesOnlyItsOwnExamplesTheReviewedApartFromTheTeamRules()
    {
        var examples = ApiExamples.Of(
        [
            Example(Refunds, "remboursement-total", "Inès Garnier", Merged),
            Example(Refunds, "remboursement-partiel", null, Merged),
            Example(Captures, "capture-totale", "Lucas Martin", Merged),
            Example(Captures, "capture-automatique", null, Merged),
        ]);

        Assert.Equal(["remboursement-total"], examples.ReviewedOf(Refunds).Select(example => example.Example.Name));
        Assert.Equal(["remboursement-partiel"], examples.AutomaticOf(Refunds).Select(example => example.Example.Name));
    }

    [Fact]
    public void NoExampleNoCountAndNoDate()
    {
        Assert.Equal((0, (DateTimeOffset?)null), (ApiExamples.None.ReviewedCount(), ApiExamples.None.LastReviewedDeliveryAt()));
        Assert.Equal(ApiExamples.None, ApiExamples.Of([]));
        Assert.Empty(ApiExamples.None.All);
    }

    private static DeliveredApiExample Example(OperationKey operation, string name, string? reviewer, DateTimeOffset deliveredAt) => new(
        new ExampleOfOperation(operation, name),
        new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", "201"), ["dictionary"]),
            new ExampleEndorsement(reviewer is null ? null : new ExampleReviewer(reviewer, deliveredAt.AddHours(-7)), deliveredAt)));
}
