namespace Foundry.UnitTest.Proposal;

using System.Globalization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

/// <summary>Port of ConfidenceScoreTest.java.</summary>
public sealed class ConfidenceScoreTests
{
    [Theory]
    [InlineData("reviewer", "reviewer", "1.00")]
    [InlineData("technique boundary.values v1", "technique", "1.00")]
    [InlineData("arazzo $steps.create.outputs.orderId", "arazzo", "1.00")]
    [InlineData("arazzo $response.body#/status == 'PAID'", "arazzo", "1.00")]
    [InlineData("arazzo ORD-7", "arazzo", "1.00")]
    [InlineData("arazzo $request.path.orderId", "arazzo", "1.00")]
    [InlineData("arazzo", "unknown", "0.00")]
    [InlineData("microcks expression", "expression", "1.00")]
    [InlineData("contract", "contract", "1.00")]
    [InlineData("gherkin features/pastry.feature#order", "gherkin", "0.90")]
    [InlineData("dictionary pastry-names.csv", "dictionary", "0.80")]
    [InlineData("memory customers.yaml", "memory", "0.70")]
    [InlineData("traffic", "traffic", "0.70")]
    [InlineData("dispatch key", "dispatch", "0.60")]
    [InlineData("generators.format v1", "generator", "0.60")]
    [InlineData("ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2", "ai-skill", "0.50")]
    [InlineData("ai copilot-cli gpt-4.1", "ai", "0.40")]
    [InlineData("ai copilot-cli gpt-4.1 skill payments-iban-rules", "ai", "0.40")]
    [InlineData("traffic masked", "masked", "0.00")]
    [InlineData("an origin no kind writes", "unknown", "0.00")]
    [InlineData("contracts", "unknown", "0.00")]
    [InlineData("reviewers", "unknown", "0.00")]
    [InlineData("ai copilot-cli gpt-4.1 skill", "unknown", "0.00")]
    [InlineData("generators.format v0", "unknown", "0.00")]
    [InlineData("traffic observed", "unknown", "0.00")]
    [InlineData("", "unknown", "0.00")]
    public void EachOriginTextWeighsAsItsKind(string origin, string kind, string weight)
    {
        OriginKind read = OriginKinds.Of(origin);
        Assert.Equal(kind, read.Text());
        Assert.Equal(weight, Plain(read.Weight()));
    }

    [Theory]
    [InlineData("contract,contract,contract", "1.00")]
    [InlineData("contract,generators.format v1,generators.format v1,generators.format v1,ai copilot-cli gpt-4.1", "0.64")]
    [InlineData("dictionary a.csv", "0.80")]
    [InlineData("contract,ai copilot-cli gpt-4.1,ai copilot-cli gpt-4.1", "0.60")]
    [InlineData("gherkin s,memory m.yaml,dispatch key", "0.73")]
    public void TheScoreIsTheMeanWeightOfTheValuesWithTwoDecimalsRoundedHalfUp(string origins, string score) =>
        Assert.Equal(score, Plain(ScoreOf(origins).Score()));

    [Theory]
    [InlineData("0.63", false)]
    [InlineData("0.64", false)]
    [InlineData("0.65", true)]
    public void AnItemIsBelowAThresholdOnlyWhenItsScoreIsStrictlyLower(string threshold, bool below)
    {
        ConfidenceScore mixed = ScoreOf(
            "contract,generators.format v1,generators.format v1,generators.format v1,ai copilot-cli gpt-4.1");
        Assert.Equal(below, mixed.IsBelow(decimal.Parse(threshold, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void TheSharesFollowTheOrderOfTheKindsAndAddUpToTheScore()
    {
        ConfidenceScore mixed = ScoreOf(
            "ai copilot-cli gpt-4.1,generators.format v1,contract,generators.format v1,generators.format v1");
        Assert.Equal([new OriginShare(OriginKind.Contract, 1), new OriginShare(OriginKind.Generator, 3),
            new OriginShare(OriginKind.Ai, 1)], mixed.Shares);
        Assert.Equal(["0.20", "0.36", "0.08"], mixed.Shares.Select(share => Plain(mixed.Contribution(share))).ToList());
    }

    [Fact]
    public void TheContributionsAreRoundedByLargestRemainderSoTheyAlwaysAddUpToTheScore()
    {
        ConfidenceScore four = ScoreOf("contract,gherkin s,dictionary a.csv,memory m.yaml");
        Assert.Equal("0.85", Plain(four.Score()));
        Assert.Equal(["0.25", "0.23", "0.20", "0.17"], four.Contributions().Select(Plain).ToList());
    }

    [Fact]
    public void TheLargestRemainderGoesFirstToTheShareThatLostTheMost()
    {
        ConfidenceScore three = ScoreOf("contract,contract,ai copilot-cli gpt-4.1");
        Assert.Equal("0.80", Plain(three.Score()));
        Assert.Equal(["0.67", "0.13"], three.Contributions().Select(Plain).ToList());
    }

    [Fact]
    public void TheThresholdIsComparedToTheExactMeanNotToTheRoundedScore()
    {
        ConfidenceScore almost = ScoreOf(string.Concat(Enumerable.Repeat("dictionary a.csv,", 19)) + "memory m.yaml");
        Assert.Equal("0.79", Plain(almost.Score()));
        Assert.True(almost.IsBelow(0.80m));
        Assert.False(almost.IsBelow(0.79m));
    }

    [Fact]
    public void AValueOfUnknownOriginAndAMaskedValueWeighNothing()
    {
        ConfidenceScore traffic = ScoreOf("microcks expression,traffic,traffic masked,an origin no kind writes");
        Assert.Equal("0.42", Plain(traffic.Score()));
        Assert.Equal([new OriginShare(OriginKind.Expression, 1), new OriginShare(OriginKind.Traffic, 1),
            new OriginShare(OriginKind.Masked, 1), new OriginShare(OriginKind.Unknown, 1)], traffic.Shares);
        Assert.Equal(["0.25", "0.17", "0.00", "0.00"], traffic.Contributions().Select(Plain).ToList());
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
