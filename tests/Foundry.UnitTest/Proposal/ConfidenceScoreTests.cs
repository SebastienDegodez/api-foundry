namespace Foundry.UnitTest.Proposal;

using System.Globalization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

public sealed class ConfidenceScoreTests
{
    [Fact]
    public void TheContributionsAreRoundedByLargestRemainderSoTheyAlwaysAddUpToTheScore()
    {
        ConfidenceScore four = ScoreOf("contract,gherkin s,dictionary a.csv,memory m.yaml");
        Assert.Equal("0.85", Plain(four.Score()));
        Assert.Equal(["0.25", "0.23", "0.20", "0.17"], four.Contributions().Select(Plain).ToList());
    }

    [Fact]
    public void AnItemThatTracesNoValueHasNoScoreAndIsNeverBelow()
    {
        ConfidenceScore none = ConfidenceScore.Of(ItemValues.None());
        Assert.Null(none.Score());
        Assert.Empty(none.Shares);
        Assert.False(none.IsBelow(1m));
    }

    [Fact]
    public void ACorrectedValueIsScoredAsWrittenByAPerson()
    {
        Provenance provenance = new("boundary-values", null, new ItemValues(
            [new ValueProvenance("request.body.price", "999.99", "ai copilot-cli gpt-4.1")], []));
        Provenance corrected = provenance.Corrected(new Correction("request.body.price", "999.98"));
        Assert.Equal("0.40", Plain(provenance.Confidence().Score()));
        Assert.Equal("1.00", Plain(corrected.Confidence().Score()));
        Assert.Equal("confidence.origins v1", ConfidenceScore.Weights.Text());
    }

    private static string Plain(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static string? Plain(decimal? value) => value?.ToString(CultureInfo.InvariantCulture);

    private static ConfidenceScore ScoreOf(string origins) =>
        ConfidenceScore.Of(new ItemValues(
            origins.Split(',').Select(origin => new ValueProvenance("response.body.field", "\"value\"", origin)).ToValueList(),
            []));
}
