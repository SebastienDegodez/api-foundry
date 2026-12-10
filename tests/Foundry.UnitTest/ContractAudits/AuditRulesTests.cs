using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.ContractAudits.ContractFixtures;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>The families of rules, what they read of a contract, how a report counts.</summary>
public sealed class AuditRulesTests
{
    [Theory]
    [InlineData(ResponseBody.None, ResponseBody.None, false)]
    [InlineData(ResponseBody.WithoutExample, ResponseBody.WithoutExample, true)]
    public void AnOperationLacksExamplesWhenItsBodiesHaveNone(ResponseBody first, ResponseBody second, bool lacking)
    {
        var responses = new DeclaredResponses([new DeclaredResponse("200", first), new DeclaredResponse("404", second)]);

        Assert.Equal(lacking, responses.LackExamples());
    }

    [Theory]
    [InlineData("orderId", "order id")]
    [InlineData("order_id", "order id")]
    [InlineData("_order_id", "order id")]
    [InlineData("Order-Id", "order id")]
    [InlineData("orderID", "order id")]
    [InlineData("HTTPStatus", "http status")]
    [InlineData("status", "status")]
    public void ANameReadsItsWordsWhateverItsCase(string spelling, string words)
    {
        Assert.Equal(words, new PropertyName(spelling, Location.Of(PostOrders, 1)).Words());
    }

    [Fact]
    public void FamiliesLevelsAndSitesAreWrittenAsReportsWriteThem()
    {
        Assert.Equal(
            ["error-responses", "warning", "component", "operation"],
            [RuleFamily.ErrorResponses.Identifier, RuleLevel.Warning.Identifier, Site.Component("#/components/schemas/Payment").Kind.Identifier, PostOrders.Kind.Identifier]);
    }

    [Fact]
    public void ALineStartsAtOneAndAFindingPointsToAPlace()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Line(0));
        Assert.Throws<ArgumentException>(() => new Locations([]));
    }

    [Fact]
    public void OnlyThePointersOfTheSameKindShortEnoughAndCloseInLengthAreWeighed()
    {
        const string Kind = "#/components/schemas/";
        var longest = Kind + new string('a', 256 - Kind.Length);

        Assert.Equal(longest, Closest(longest[..^1] + "b", longest));
        Assert.Null(Closest(longest + "b", longest));
        Assert.Null(Closest(longest, longest + "a"));
        Assert.Equal(Kind + "Addre", Closest(Kind + "Address", Kind + "Addre"));
        Assert.Null(Closest(Kind + "Address", Kind + "Add"));
        Assert.Equal(Kind + "Abcdef", Closest(Kind + "Abcdxy", Kind + "Abcdef"));
        Assert.Null(Closest(Kind + "Abcxyz", Kind + "Abcdef"));
        Assert.Null(Closest(Kind + "Order", "#/components/parameters/Id"));
        Assert.Null(Closest(Kind + "Ab", Kind));
        Assert.Null(Closest(Kind + "Ab", Kind + "A/b"));
    }

    private static string? Closest(string target, params string[] declared) => new ContractReferences([], declared).ClosestDeclared(target);
}
