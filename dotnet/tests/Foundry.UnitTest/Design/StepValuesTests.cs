using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>The logic of the step values that the Java tests reach only through other classes (EP-011-B1).</summary>
public sealed class StepValuesTests
{
    [Fact]
    public void AStepPatternCapturesTheNamedFieldsInPatternOrderAndNotTheTypedOnes()
    {
        var captured = new StepPattern("Claire commande un {name} taille {size} pour {int} {}").Match("Claire commande un éclair taille L pour 3 fois");

        Assert.Equal([("name", "éclair"), ("size", "L")], captured!.Select(pair => (pair.Key, pair.Value)));
    }

    [Theory]
    [InlineData("Claire commande {name} s'il vous plaît", "Claire commande un éclair")]
    [InlineData("Claire commande un {name}", "Claire commande un éclair\n")]
    [InlineData("payer {int} (euros)", "payer 12 euros")]
    public void AStepPatternMatchesTheWholeStepOrNothingAndItsTextIsLiteral(string expression, string step) =>
        Assert.Null(new StepPattern(expression).Match(step));

    [Fact]
    public void AStepPatternCountsItsParametersTypedOrNot() =>
        Assert.Equal(3, new StepPattern("a {name} b {int} c {}").ParameterCount());

    [Fact]
    public void AStepPatternHasAnExpression() =>
        Assert.Equal(StepPattern.ExpressionBlank, Assert.Throws<ArgumentException>(() => new StepPattern(" ")).Message.Split(" (")[0]);

    [Fact]
    public void AStepReadPastItsBudgetIsAbandoned()
    {
        var step = new BoundedText(new string('a', 10));

        Assert.Throws<PatternBudgetSpentException>(() => Enumerable.Range(0, BoundedText.Budget + 1).ToList().ForEach(_ => step.CharAt(0)));
    }

    [Fact]
    public void AStepFlagIsWrittenAsItsName() =>
        Assert.Equal("NoCoherentExample", StepFlag.NoCoherentExample.Code());

    [Fact]
    public void ASearchBudgetRefusesTheStepsPastItsBoundAndSaysSo()
    {
        var budget = new SearchBudget(2);

        Assert.Equal([true, true, false], [budget.Spend(), budget.Spend(), budget.Spend()]);
        Assert.True(budget.Exhausted());
    }

    [Theory]
    [InlineData("  X-Request.Id ", "x-request.id")]
    [InlineData("", CorrelationHeader.Standard)]
    [InlineData(null, CorrelationHeader.Standard)]
    public void ACorrelationHeaderIsLowerCasedAndStandardWhenBlank(string? written, string name) =>
        Assert.Equal(name, CorrelationHeader.Of(written).Name);

    [Theory]
    [InlineData("")]
    [InlineData("a b")]
    [InlineData("a/b")]
    [InlineData("é")]
    public void ACorrelationHeaderOfOtherCharactersIsRefused(string name) =>
        Assert.Equal(CorrelationHeaderInvalidException.Reason, Assert.Throws<CorrelationHeaderInvalidException>(() => new CorrelationHeader(name)).Message);

    [Fact]
    public void ACorrelationHeaderOfMoreThanSixtyFourCharactersIsRefused()
    {
        Assert.Equal(new string('a', 64), new CorrelationHeader(new string('a', 64)).Name);
        Assert.Throws<CorrelationHeaderInvalidException>(() => new CorrelationHeader(new string('a', 65)));
    }

    [Theory]
    [InlineData("\u001Cx-id\u001C", "x-id")]
    [InlineData(" X-Id ", "x-id")]
    public void ACorrelationHeaderIsStrippedAsJavaStripsIt(string written, string name) =>
        Assert.Equal(name, CorrelationHeader.Of(written).Name);

    [Theory]
    [InlineData("\u00A0x-id")]
    [InlineData("\u0130d")]
    public void ACorrelationHeaderKeepsANonBreakingSpaceAndLowersADottedCapitalIAsJavaDoes(string written) =>
        Assert.Throws<CorrelationHeaderInvalidException>(() => CorrelationHeader.Of(written));

    [Theory]
    [InlineData("\u001C", "x", FeatureDocument.PathBlank)]
    [InlineData("p", "\u001C\t", FeatureDocument.ContentBlank)]
    public void AFeatureDocumentIsBlankAsJavaReadsBlank(string path, string content, string reason) =>
        Assert.Equal(reason, Assert.Throws<ArgumentException>(() => new FeatureDocument(path, content)).Message.Split(" (")[0]);

    [Theory]
    [InlineData("\u00A0", "x")]
    [InlineData("p", "\u00A0")]
    public void AFeatureDocumentOfANonBreakingSpaceIsNotBlank(string path, string content) =>
        Assert.Equal(content, new FeatureDocument(path, content).Content);

    [Fact]
    public void AStepPatternIsBlankAsJavaReadsBlank()
    {
        Assert.Throws<ArgumentException>(() => new StepPattern("\u001C"));
        Assert.Equal("\u00A0", new StepPattern("\u00A0").Expression);
    }

    [Fact]
    public void AWorkflowIdLowersADottedCapitalIAsJavaDoesInTheRootLocale()
    {
        var ids = new WorkflowIds([], "workflow");

        Assert.Equal(["i-stanbul", "traffic-i-stanbul"], [ids.Next("\u0130STANBUL").Value, ids.Journey("\u0130STANBUL").Value]);
    }
}
