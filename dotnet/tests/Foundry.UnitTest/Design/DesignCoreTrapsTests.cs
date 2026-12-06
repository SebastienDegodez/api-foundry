using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>Java-versus-.NET traps of the design core: accents, number-free text rules, Java whitespace, order.</summary>
public sealed class DesignCoreTrapsTests
{
    [Theory]
    [InlineData("Commander une pâtisserie", "commander-une-patisserie")]
    [InlineData("  Léa & Hugo !  ", "lea-hugo")]
    [InlineData("Ünïcode ÉÀ", "unicode-ea")]
    [InlineData("---", "")]
    [InlineData("日本語 scénario", "日本語-scenario")]
    public void ANormalizedScenarioNameKeepsLowerCaseLettersAndDigitsOfEveryScript(string name, string expected) =>
        Assert.Equal(expected, ScenarioReference.Normalized(name));

    [Fact]
    public void AHeaderNameIsLoweredLikeJavaLocaleRootWhereTheDottedCapitalIBecomesIAndACombiningDot() =>
        Assert.True(new DeclaredHeaders(new Dictionary<string, IReadOnlyList<string>> { ["200"] = ["X-F\u0130eld"] })
            .Declares("200", "x-fi\u0307eld"));

    [Fact]
    public void ANameWithoutLetterOrDigitIsNamedScenario() =>
        Assert.Equal("features/pastry.feature#scenario", ScenarioReference.Of("features/pastry.feature", "!!!").Text());

    [Fact]
    public void AReferenceIsReadFromTheLastHash()
    {
        var reference = ScenarioReference.Parsed("features/a#b.feature#Commander une pâtisserie")!;

        Assert.Equal("features/a#b.feature", reference.Feature);
        Assert.Equal("commander-une-patisserie", reference.Name);
        Assert.Null(ScenarioReference.Parsed("no-hash"));
        Assert.Null(ScenarioReference.Parsed("   #name"));
        Assert.Null(ScenarioReference.Parsed("feature#!!!"));
    }

    [Fact]
    public void ADeclaredHeaderIsFoundWhateverItsCase()
    {
        var headers = new DeclaredHeaders(new Dictionary<string, IReadOnlyList<string>> { ["201"] = ["Location", "ETag"] });

        Assert.True(headers.Declares("201", "location"));
        Assert.True(headers.Declares("201", "ETAG"));
        Assert.False(headers.Declares("200", "location"));
        Assert.False(DeclaredHeaders.None().Declares("201", "location"));
    }

    [Fact]
    public void AnObjectKeepsItsMembersInTheOrderTheyAreSetAndRemoved()
    {
        var members = JsonMembers.Of("{ \"b\" : 1, \"a\" : [1,2] }");

        Assert.Equal(["\"b\"", "\"a\""], members.Names());
        Assert.Equal("{\"b\":1,\"a\":[1,2],\"c\":\"x\"}", members.With("c", "\"x\""));
        Assert.Equal("{\"b\":2,\"a\":[1,2]}", members.With("b", "2"));
        Assert.Equal("{\"a\":[1,2]}", members.Without("b"));
        Assert.Equal("{}", JsonMembers.Of("[1]").Without("a"));
    }

    [Fact]
    public void AStrictObjectRefusesWhatIsNotAnObjectAndATruncatedTextFailsToIndex()
    {
        Assert.Equal(["\"a\""], JsonMembers.Object("{\"a\":1}").Names());
        Assert.Throws<ArgumentException>(() => JsonMembers.Object("{\"a\":1} x"));
        Assert.ThrowsAny<Exception>(() => JsonMembers.Object("{\"a\":"));
    }

    [Fact]
    public void ATruncatedObservedBodyCarriesNoFieldAndNeverFails()
    {
        Assert.False(ObservedDocument.Of("{\"a\"").Carried());
        Assert.True(ObservedDocument.Of("{\"a\":{\"b\"").Carried());
        Assert.Null(ObservedDocument.Of("{\"a\":{\"b\"").At(new FieldPath(["a", "b"])));
        Assert.Equal(new ExampleValue("4"), ObservedDocument.Of("{\"a\":{\"b\":4}}").At(new FieldPath(["a", "b"])));
    }

    [Fact]
    public void ASettingReplacesAMemberAndCreatesTheObjectsOnTheWay()
    {
        var empty = ExampleValue.EmptyObject;

        Assert.Equal("{\"a\":{\"b\":1}}", empty.Replaced(new FieldPath(["a", "b"]), new ExampleValue("1")).Json);
        Assert.Equal("{\"a\":{}}", new ExampleValue("{\"a\":{\"b\":1}}").Replaced(new FieldPath(["a", "b"]), null).Json);
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("-1.5e+10", true)]
    [InlineData("1.", false)]
    [InlineData(".5", false)]
    [InlineData("١٢", false)]
    [InlineData("\"1\"", false)]
    public void ANumberIsWrittenWithAsciiDigitsOnly(string json, bool expected) => Assert.Equal(expected, new ExampleValue(json).IsNumber());

    [Fact]
    public void ATextIsWhatIsBetweenTheOuterQuotes()
    {
        Assert.Equal("a\"b", new ExampleValue("\"a\"b\"").Text());
        Assert.Equal("null", new ExampleValue("null").Text());
        Assert.False(new ExampleValue("\"").IsText());
    }

    [Fact]
    public void TheTechniquesKeepTheirCodesAndOnlyThoseAPersonSelectsAreFound()
    {
        Assert.Equal(Technique.BoundaryValues, Technique.WithText("boundary-values"));
        Assert.Equal("boundary.values v1", Technique.BoundaryValues.Algorithm()!.Text());
        Assert.Equal(["boundary.values v1", "equivalence.partitions v1", "state.transitions v1"], Technique.SwitchableAlgorithms().Select(algorithm => algorithm.Text()));
        Assert.Equal([Technique.Nominal, Technique.DeclaredError], Technique.Standard());
    }

    [Fact]
    public void ADivergenceRuleIsWrittenWithDashes()
    {
        Assert.Equal("non-breaking", DivergenceRule.StatusNotDeclared.Impact.Identifier());
        Assert.Equal("warning", DivergenceRule.StatusNotDeclared.Level.Identifier());
        Assert.Equal("required-field-absent", DivergenceRule.RequiredFieldAbsent.Identifier());
        Assert.Equal(DivergenceImpact.Breaking, DivergenceImpact.NonBreaking.Worst(DivergenceImpact.Breaking));
    }

    [Fact]
    public void ALowerCaseNameIsJavasRootOne()
    {
        Assert.Equal(new ApiSlug("i-stanbul-api-1.0"), ApiSlug.Of(ApiIdentity.Of("\u0130stanbul API", "1.0")));
        Assert.Equal("i\u0307stanbul", PlainText.LowerCaseRoot("\u0130stanbul"));
    }

    [Theory]
    [InlineData("\u039F\u0394\u039F\u03A3", "\u03BF\u03B4\u03BF\u03C2")]
    [InlineData("\u03A3\u0391\u03A3", "\u03C3\u03B1\u03C2")]
    [InlineData("\u03A3", "\u03C3")]
    [InlineData("\u0391\u03A3 \u0392", "\u03B1\u03C2 \u03B2")]
    [InlineData("\u0391\u03A3\u0391", "\u03B1\u03C3\u03B1")]
    [InlineData("\u0391\u03A3.", "\u03B1\u03C2.")]
    [InlineData("\u0130\u03A3", "i\u0307\u03C2")]
    [InlineData("\u0130\u03A3\u0130", "i\u0307\u03C3i\u0307")]
    public void AWordFinalSigmaIsLoweredToTheFinalLetterLikeJava(string text, string expected) =>
        Assert.Equal(expected, PlainText.LowerCaseRoot(text));

    [Fact]
    public void AScenarioNameKeepsTheFinalSigma() =>
        Assert.Equal("\u03BF\u03B4\u03BF\u03C2-\u03B1\u03C2", ScenarioReference.Normalized("\u039F\u0394\u039F\u03A3 \u0391\u03A3"));

    [Theory]
    [InlineData("\\u004a", "J")]
    [InlineData("\\u00E9", "\u00E9")]
    public void AUnicodeEscapeIsReadAsFourHexadecimalDigits(string escape, string expected) =>
        Assert.Equal(expected, JsonStrings.Unquoted("\"" + escape + "\""));

    [Fact]
    public void AUnicodeEscapeWithABadDigitIsRefused() =>
        Assert.Throws<FormatException>(() => JsonStrings.Unquoted("\"\\u12G4\""));

    [Theory]
    [InlineData("{3}", 3, 3)]
    [InlineData("{+3}", 3, 3)]
    [InlineData("{2,5}", 2, 5)]
    [InlineData("{ 2 , 5 }", 2, 5)]
    [InlineData("{2,}", 2, 5)]
    public void ARepetitionCountIsAWholeNumberBetweenBlanks(string braces, int minimum, int maximum)
    {
        var repetition = Repetition.Read(new PatternCursor(braces))!;

        Assert.Equal(minimum, repetition.Minimum);
        Assert.Equal(maximum, repetition.Maximum);
    }

    [Fact]
    public void ALoneSurrogateIsHashedAsAQuestionMarkLikeJavaGetBytes()
    {
        var question = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData("a?b"u8));

        Assert.Equal(question, OperationPrint.Sha256("a\uD800b"));
        Assert.Equal(question, OperationPrint.Sha256("a\uDC00b"));
        Assert.Equal(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData("a\U0001F600b"u8)), OperationPrint.Sha256("a\uD83D\uDE00b"));
    }

    /// <summary>A number a decimal cannot hold exactly is no number to compare, so it never passes a rule it breaks.</summary>
    [Theory]
    [InlineData("1e-50")]
    [InlineData("0.50000000000000000000000000001")]
    [InlineData("1e40")]
    public void ANumberADecimalWouldRoundIsNotCompared(string json) => Assert.Null(new ExampleValue(json).Number());

    [Theory]
    [InlineData("0.5", "0.5")]
    [InlineData("1e3", "1000")]
    [InlineData("0.50000000000000000000000000000", "0.5")]
    public void ANumberADecimalHoldsIsRead(string json, string expected) =>
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), new ExampleValue(json).Number());
}
