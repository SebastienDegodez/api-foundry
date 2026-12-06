using System.Globalization;
using System.Diagnostics;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Rank 6 of PRD §9 (E4.5): which fields are gaps the AI is asked about, which of its answers a field accepts, and where
/// its values and the generators' guesses stand in the chain. Outcomes through a whole generation are proven by
/// ai-gap-filling.feature. Port of AiGapsTest.java.
/// </summary>
public sealed class AiGapsTests
{
    private static readonly ValueResolution RanksOneToFive = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource());
    private static readonly ValueOrigin Copilot = ValueOrigin.SuggestedBy(new AiProvider("copilot-cli"), "gpt-4.1");
    private static readonly ValueOrigin Generated = new(ValueRank.Generators, "generators.format v1");

    [Fact]
    public void ANumberWithoutMaximumIsStillGuessedByTheGeneratorsWithoutAi()
    {
        var guessed = RanksOneToFive.Resolve(Number("price", "0.50", null, "0.50"));

        Assert.Equal(Generated, guessed?.Origin);
    }

    [Fact]
    public void TheGapsAreTheScalarFieldsRanksOneToFiveLeaveOrOnlyGuessOnceEach()
    {
        var gaps = new ValueGaps();
        var resolution = RanksOneToFive.With(gaps);
        var price = Number("price", "0.50", null, "0.50");

        foreach (var field in new[] { price, Number("quantity", "1", "10", null), Text("label"), Text("email"), Object("pastry"), price, Declared("name", "\"Millefeuille\"") })
        {
            resolution.Resolve(field);
        }

        Assert.Equal([price.Address, Text("label").Address], gaps.Fields().Select(field => field.Address));
    }

    [Fact]
    public void TheAiFillsAGapBeforeTheGeneratorsGuessAndNeverAFieldAnEarlierRankGives()
    {
        var gaps = new ValueGaps();
        var price = Number("price", "0.50", null, "0.50");
        var bounded = Number("quantity", "1", "10", null);
        var guessing = RanksOneToFive.With(gaps);
        guessing.Resolve(price);
        guessing.Resolve(bounded);

        var withAi = RanksOneToFive.With(gaps.Filled(Copilot, ["12.50"]));

        Assert.Equal(new ResolvedValue(new ExampleValue("12.50"), Copilot), withAi.Resolve(price));
        Assert.Equal(Generated, withAi.Resolve(bounded)?.Origin);
    }

    [Theory]
    [InlineData("12.50", true)]
    [InlineData("0.50", true)]
    [InlineData("0.25", false)]
    [InlineData("0", false)]
    [InlineData("\"12.50\"", false)]
    [InlineData("true", false)]
    [InlineData("{\"price\":12.50}", false)]
    [InlineData("[12.50]", false)]
    [InlineData("12.5 0", false)]
    public void ANumberAcceptsOnlyAnAnswerItsSchemaAccepts(string answer, bool accepted) =>
        Assert.Equal(accepted, Accepts(Number("price", "0.50", null, "0.50"), answer));

    [Theory]
    [InlineData("\"ORD-104233\"", true)]
    [InlineData("\"ord-1\"", false)]
    [InlineData("\"ORD-104233\" , \"x\"", false)]
    [InlineData("\"ORD-\\\"104233\"", false)]
    [InlineData("42", false)]
    [InlineData("null", false)]
    public void ATextAcceptsOnlyAJsonStringItsPatternAccepts(string answer, bool accepted)
    {
        var schema = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), new TextConstraints(LengthRange.None(), "^ORD-[0-9]{6}$")));

        Assert.Equal(accepted, Accepts(Field("reference", schema), answer));
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public void ABooleanAcceptsTrueOrFalse(string answer)
    {
        var flag = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("boolean"), SchemaMembers.None()));

        Assert.True(Accepts(Field("available", flag), answer));
        Assert.False(Accepts(Field("available", flag), "\"" + answer + "\""));
    }

    [Fact]
    public void AnAnswerOfMoreThan512CharactersIsRefused()
    {
        var label = Text("label");

        Assert.True(Accepts(label, "\"" + new string('a', 510) + "\""));
        Assert.False(Accepts(label, "\"" + new string('a', 511) + "\""));
    }

    [Theory]
    [InlineData("1E+999999999")]
    [InlineData("1e-999999999")]
    [InlineData("5E+99999")]
    [InlineData("0.5e1000")]
    [InlineData("1E+99999999999")]
    public void ANumberWithAnExponentOfMoreThanThreeDigitsIsRefusedAtOnce(string answer)
    {
        var price = Number("price", "0.50", null, "0.50");
        var started = Stopwatch.GetTimestamp();

        var accepted = Accepts(price, answer);

        Assert.False(accepted);
        Assert.True(Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(1), "the number was divided before being refused");
    }

    [Fact]
    public void ANumberWithAnExponentOfThreeDigitsIsCheckedAsAnyOther()
    {
        var price = Number("price", "0.50", null, "0.50");

        Assert.True(Accepts(price, "1.5E+2"));
        Assert.False(Accepts(price, "1E+999"));
        Assert.False(Accepts(price, "1E-999"));
    }

    [Fact]
    public void TheLeadingZerosOfAnExponentDoNotMakeItLonger()
    {
        var price = Number("price", "0.50", null, "0.50");

        Assert.True(Accepts(price, "1.5E+0002"));
        Assert.True(Accepts(price, "1E+000000001"));
    }

    [Fact]
    public void AGapWithoutAnswerStaysAGap()
    {
        var gaps = new ValueGaps();
        var price = Number("price", "0.50", null, "0.50");
        var label = Text("label");
        var guessing = RanksOneToFive.With(gaps);
        guessing.Resolve(price);
        guessing.Resolve(label);

        var values = gaps.Filled(Copilot, [null]);

        Assert.Null(values.ValueOf(price));
        Assert.Null(values.ValueOf(label));
        Assert.Equal(ValueRank.Ai, values.Rank);
        Assert.Equal(ValueRank.Ai, gaps.Rank);
    }

    [Fact]
    public void TheAiOriginNamesItsProviderAndModel() =>
        Assert.Equal(new ValueOrigin(ValueRank.Ai, "ai copilot-cli gpt-4.1"), Copilot);

    [Fact]
    public void TheAiOriginOfAValueASkillShapedNamesTheSkillAndItsCommit() =>
        Assert.Equal(
            new ValueOrigin(ValueRank.Ai, "ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2"),
            ValueOrigin.SuggestedBy(new AiProvider("copilot-cli"), "gpt-4.1", "payments-iban-rules@a41f9c2"));

    [Fact]
    public void EachAcceptedAnswerKeepsItsOwnOriginAndARefusedOneLeavesItsGap()
    {
        var gaps = new ValueGaps();
        var reference = Text("reference");
        var price = Number("price", "0.50", null, "0.50");
        var label = Text("label");
        var guessing = RanksOneToFive.With(gaps);
        guessing.Resolve(reference);
        guessing.Resolve(price);
        guessing.Resolve(label);
        var skill = ValueOrigin.SuggestedBy(new AiProvider("copilot-cli"), "gpt-4.1", "acme-contract-numbers");

        GapAnswer?[] answers = [new GapAnswer("\"CT-2026-000123\"", skill), new GapAnswer("12.25", Copilot), new GapAnswer("\"Eclair\"", Copilot)];
        var values = gaps.Filled(answers);

        Assert.Equal(new ResolvedValue(new ExampleValue("\"CT-2026-000123\""), skill), values.ValueOf(reference));
        Assert.Null(values.ValueOf(price));
        Assert.Equal(new ResolvedValue(new ExampleValue("\"Eclair\""), Copilot), values.ValueOf(label));
        Assert.Equal(new AiScore(2, 3), ValueGaps.ScoreOf(AnsweredGap.Paired(gaps.Fields(), answers)));
    }

    /// <summary>
    /// .NET only: the score counts the gaps asked, never the gaps of the design (a call that asks again only part of them),
    /// and an answer missing for a gap asked scores nothing.
    /// </summary>
    [Fact]
    public void TheScoreCountsTheGapsAskedOnly()
    {
        ValueField[] asked = [Text("label"), Text("reference")];

        Assert.Equal(new AiScore(1, 2), ValueGaps.ScoreOf(AnsweredGap.Paired(asked, [new GapAnswer("\"Eclair\"", Copilot)])));
        Assert.Equal(new AiScore(0, 2), ValueGaps.ScoreOf(AnsweredGap.Paired(asked, [])));
    }

    [Fact]
    public void TracesHoldAnAiValueOnlyWithAValueTheAiProposed()
    {
        var generated = new ValueTrace(new ValuePath("request.body.name"), new ResolvedValue(new ExampleValue("\"Millefeuille\""), Generated));
        var suggested = new ValueTrace(new ValuePath("request.body.price"), new ResolvedValue(new ExampleValue("12.50"), Copilot));

        Assert.True(new ValueTraces([generated, suggested], []).HoldsAiValue());
        Assert.False(new ValueTraces([generated], []).HoldsAiValue());
    }

    [Fact]
    public void TheAiIsToldAGapsSchemaNeverItsValues()
    {
        var reference = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("\"ORD-1\""), new EnumeratedValues([new ExampleValue("\"secret\"")])),
            new SchemaStructure(new SchemaType("string", "uuid"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), new TextConstraints(new LengthRange(36, 36), "^[a-f-]+$")));

        Assert.Equal(
            "{\"type\":\"string\",\"format\":\"uuid\",\"pattern\":\"^[a-f-]+$\",\"minLength\":36,\"maxLength\":36}",
            reference.Description());
        Assert.Equal("{\"type\":\"number\",\"minimum\":0.50,\"multipleOf\":0.50}", Number("price", "0.50", null, "0.50").Schema.Description());
        Assert.Equal(
            "{\"type\":\"integer\",\"minimum\":0,\"exclusiveMinimum\":true,\"maximum\":10,\"exclusiveMaximum\":true}",
            Exclusive().Description());
    }

    [Fact]
    public void TheAiExamplesFileIsFlaggedForReview()
    {
        var file = new AiExamplesFile(new ApiSlug("api-pastry-2.0"));

        Assert.Equal("examples/api-pastry-2.0.ai-examples.yaml", file.Path());
        Assert.Equal("# Generated by AI, review needed\nkind: APIExamples\n", AiExamplesFile.Flagged("kind: APIExamples\n"));
    }

    private static bool Accepts(ValueField field, string answer)
    {
        var gaps = new ValueGaps();
        gaps.ValueOf(field);
        return gaps.Filled(Copilot, [answer]).ValueOf(field) is not null;
    }

    private static SchemaSpecification Exclusive() =>
        new(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("integer"), SchemaMembers.None()),
            new SchemaConstraints(
                new NumericRange(new NumericBound(0m, true), new NumericBound(10m, true)),
                new TextConstraints(LengthRange.None(), null)));

    private static ValueField Number(string name, string? minimum, string? maximum, string? step)
    {
        var schema = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("number"), SchemaMembers.None()),
            new SchemaConstraints(
                new NumericRange(
                    minimum is null ? null : NumericBound.Inclusive(decimal.Parse(minimum, NumberStyles.Float, CultureInfo.InvariantCulture)),
                    maximum is null ? null : NumericBound.Inclusive(decimal.Parse(maximum, NumberStyles.Float, CultureInfo.InvariantCulture)),
                    step is null ? null : decimal.Parse(step, NumberStyles.Float, CultureInfo.InvariantCulture)),
                new TextConstraints(LengthRange.None(), null)));
        return Field(name, schema);
    }

    private static ValueField Text(string name) =>
        Field(name, new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())));

    private static ValueField Declared(string name, string example) =>
        Field(
            name,
            new SchemaSpecification(
                new DeclaredValues(new ExampleValue(example), EnumeratedValues.None()),
                new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())));

    private static ValueField Object(string name) =>
        Field(name, new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None())));

    private static ValueField Field(string name, SchemaSpecification schema) =>
        new(new OperationKey("POST /pastry"), ValuePath.RequestBody().Property(name), name, schema, null);
}
