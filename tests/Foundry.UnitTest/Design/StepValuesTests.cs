using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>The logic of the step values that the other tests reach only through other classes (EP-011-B1).</summary>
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
    [InlineData("\u00A0x-id\t", "x-id")]
    [InlineData(" X-Id ", "x-id")]
    public void ACorrelationHeaderIsStrippedOfWhiteSpace(string written, string name) =>
        Assert.Equal(name, CorrelationHeader.Of(written).Name);

    [Theory]
    [InlineData("\u00A0", "x", FeatureDocument.PathBlank)]
    [InlineData("p", "\u2003\t", FeatureDocument.ContentBlank)]
    public void AFeatureDocumentOfWhiteSpaceIsBlank(string path, string content, string reason) =>
        Assert.Equal(reason, Assert.Throws<ArgumentException>(() => new FeatureDocument(path, content)).Message.Split(" (")[0]);

    [Fact]
    public void AStepPatternOfWhiteSpaceIsBlank()
    {
        Assert.Throws<ArgumentException>(() => new StepPattern("\t"));
        Assert.Throws<ArgumentException>(() => new StepPattern("\u00A0"));
    }
}
