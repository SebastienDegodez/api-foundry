using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.ContractAudits.ContractFixtures;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Ports AuditRulesTest.java: the families of rules, what they read of a contract, how a report counts.</summary>
public sealed class AuditRulesTests
{
    [Theory]
    [InlineData(ResponseBody.WithoutExample, ResponseBody.None, true)]
    [InlineData(ResponseBody.None, ResponseBody.None, false)]
    [InlineData(ResponseBody.WithExample, ResponseBody.WithoutExample, false)]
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
    public void AReportCountsItsErrorsAndWarningsAndCitesEachRuleOnce()
    {
        var contract = new ContractOutline(
            null!,
            new OutlineBody(
                new OperationOutlines([new OperationOutline(Location.Of(PostOrders, 2), new DeclaredResponses([]))]),
                new ContractTerms(new ContractReferences([], []), new PropertyNames([]))));

        var findings = new Ruleset(new RuleIdentity("twice", 1), [new TwiceTheFirstObservation(new ErrorResponsesRule()), new NamingRule()])
            .Audit(contract).Findings;

        Assert.Equal([2, 0], [findings.Errors(), findings.Warnings()]);
        Assert.Equal(
            ["audit.error-responses v1 error"],
            findings.Citations().Select(citation => citation.Rule.Identity.Text() + " " + citation.Level.Identifier));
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
    public void FindingsCompareByTheirItemsLikeJavaLists()
    {
        var one = new Findings([]);
        var other = new Findings([]);

        Assert.Equal(one, other);
        Assert.Equal(one.GetHashCode(), other.GetHashCode());
    }

    [Theory]
    [InlineData("#/components/schemas/Adress", "#/components/schemas/Address")]
    [InlineData("#/components/schemas/Order", "#/components/schemas/Order")]
    [InlineData("#/components/schemas/Orderz", null)]
    [InlineData("#/components/schemas/Zzzzzz", null)]
    public void TheClosestDeclaredPointerIsTheOnlyOneAtMostTwoLettersAway(string target, string? closest)
    {
        var references = new ContractReferences([], ["#/components/schemas/Address", "#/components/schemas/Order", "#/components/schemas/Orders"]);

        Assert.Equal(closest, references.ClosestDeclared(target));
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

    [Fact]
    public void ARecordedDistanceIsTheEditDistance()
    {
        Assert.Equal(1, new SpellingDistance("Adress", "Address").Letters());
        Assert.Equal(3, new SpellingDistance("kitten", "sitting").Letters());
    }

    private static string? Closest(string target, params string[] declared) => new ContractReferences([], declared).ClosestDeclared(target);

    private sealed class TwiceTheFirstObservation(IAuditRule rule) : IAuditRule
    {
        public RuleDescriptor Descriptor => rule.Descriptor;

        public RuleLevel Level => rule.Level;

        public IReadOnlyList<Observation> Observe(ContractOutline contract) => [rule.Observe(contract)[0], rule.Observe(contract)[0]];
    }
}
