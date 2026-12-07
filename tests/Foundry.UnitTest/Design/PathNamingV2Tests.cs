using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Xunit;

namespace Foundry.UnitTest.Design;

/// <summary>
/// <c>path.naming v2</c> and the decisions of a person (E2.8, E2.12, PRD §8): the technical cases the acceptance criteria do
/// not decide one by one (which segment is variable, the singular, the ranks, the shape a correction keeps), swept here.
/// </summary>
public sealed class PathNamingV2Tests
{
    private static readonly MediaType Json = new("application/json");
    private static readonly NamingDictionaries NoDictionary = new([]);

    [Theory]
    [InlineData("/api/v1/carts/7f3a", "/api/v1/carts/{cartId}")]
    [InlineData("/v2.1/items/42", "/v2.1/items/{itemId}")]
    [InlineData("/42", "/{id}")]
    [InlineData("/v1/42", "/v1/{id}")]
    [InlineData("/carts/7f3a/9b2c", "/carts/{cartId}/{cartId2}")]
    [InlineData("/s/1", "/s/{sId}")]
    public void WithoutContractOrDictionaryAVariableSegmentIsNamedAfterTheWordBeforeIt(string path, string pattern) =>
        Assert.Equal(pattern, Single(Naming(), path).Decided.Pattern.Text());

    [Fact]
    public void AWordThatTakesThreeDistinctValuesAtOnePlaceIsAValueOfThePattern()
    {
        var groups = Groups(
            Naming(),
            [],
            "/users/alice/profile", "/users/bob/profile", "/users/carol/profile", "/users/alice/profile", "/orders/history", "/orders/summary", "/orders/export");

        Assert.Equal(["/users/{userId}/profile", "/orders/history", "/orders/summary", "/orders/export"], groups.Select(group => group.Decided.Pattern.Text()));
        Assert.Equal(4, groups[0].Calls());
    }

    [Theory]
    [InlineData("/users/1 /orders/2 /carts/3")]
    [InlineData("/v1/users/42 /v1/orders/7 /v1/carts/9")]
    [InlineData("/api/users/search /api/orders/search /api/carts/search")]
    public void AWordIsAValueOnlyRightAfterACollectionNeverACollectionOfItsOwn(string paths)
    {
        var groups = Groups(Naming(), [], paths.Split(' '));

        Assert.True(groups.Count == 3, "apart: " + string.Join(", ", groups.Select(group => group.Decided.Pattern.Text())));
    }

    [Fact]
    public void TwoDistinctWordsAtOnePlaceStayFixedSegments()
    {
        var groups = Groups(Naming(), [], "/api/orders/list", "/api/carts/list");

        Assert.Equal(["/api/orders/list", "/api/carts/list"], groups.Select(group => group.Decided.Pattern.Text()));
    }

    [Fact]
    public void EachNameSaysWhereItComesFrom()
    {
        var named = Single(Naming(), "/carts/7f3a/42").Decided.Pattern.NamedSegments();

        Assert.Equal(new NamingOrigin(NamingSource.PreviousSegment, "carts"), named[0].Origin);
        Assert.Equal(new NamingOrigin(NamingSource.PreviousSegment, "carts"), named[1].Origin);
        Assert.Equal(new NamingOrigin(NamingSource.PreviousSegment, ""), Single(Naming(), "/42").Decided.Pattern.NamedSegments()[0].Origin);
    }

    [Fact]
    public void AContractTemplateThatFitsNamesThePathExactTemplatesFirst()
    {
        var naming = Naming(Contract("Order API", "GET /orders/{orderId}", "GET /orders/v2", "DELETE /orders/{id}/lines/{line}", "GET /orders/{orderId}/lines/{lineId}", "GET /orders/{a"));

        var groups = Groups(naming, [], "/orders/C-1042", "/orders/v2", "/orders/7/lines/8", "/orders/C-1099");

        Assert.Equal(["/orders/{orderId}", "/orders/v2", "/orders/{id}/lines/{line}"], groups.Select(group => group.Decided.Pattern.Text()));
        Assert.Equal([2, 1, 1], groups.Select(group => group.Calls()));
        Assert.Equal(new NamingOrigin(NamingSource.Contract, "Order API 1.3"), groups[0].Decided.Pattern.NamedSegments()[0].Origin);
        Assert.Equal(["/orders/C-1042"], groups[0].Observed(1));
        Assert.Equal(["/orders/C-1042", "/orders/C-1099"], groups[0].Observed(3));
    }

    [Fact]
    public void TheFirstDictionaryHoldingOneValueOfAPlaceNamesIt()
    {
        var dictionaries = new NamingDictionaries(
        [
            Dictionary("generic.csv", "param", "C-2077"),
            Dictionary("bad.csv", "customer id", "C-2077"),
            Dictionary("customers.csv", "customerId", "C 2077"),
            Dictionary("clients.csv", "clientKey", "C 2077"),
        ]);
        var naming = new PathNamingV2(ContractPathTemplates.Of([]), dictionaries);

        var pattern = Single(naming, "/clients/C-1042", "/clients/C%202077").Decided.Pattern;

        Assert.Equal("/clients/{customerId}", pattern.Text());
        Assert.Equal(new NamingOrigin(NamingSource.Dictionary, "customers.csv"), pattern.NamedSegments()[0].Origin);
    }

    [Theory]
    [InlineData("orders/{orderId}")]
    [InlineData("/orders/{orderId")]
    [InlineData("/orders/orderId}")]
    [InlineData("/orders/{}")]
    [InlineData("/orders/{1st}")]
    [InlineData("/orders/{id}/lines/{id}")]
    [InlineData("/orders/{or der}")]
    [InlineData("/orders/{id}x")]
    public void ATextThatIsNotAPathPatternIsRefused(string text)
    {
        var refused = Assert.Throws<PathPatternInvalidException>(() => PathPattern.Parse(text, NamingOrigin.Person()));

        Assert.Equal(text, refused.Text);
    }

    [Theory]
    [InlineData("/orders/{orderId}", "/orders/{P}", false)]
    public void ACorrectionKeepsTheShapeOfTheProposedPatternAndNamesNothingGenerically(string proposed, string corrected, bool accepted)
    {
        var from = PathPattern.Parse(proposed, NamingOrigin.Person());
        var to = PathPattern.Parse(corrected, NamingOrigin.Person());

        var refusal = Refusal(from, to);

        Assert.Equal(accepted, refusal is null);
        if (refusal is not null)
        {
            Assert.Equal([proposed, corrected], [refusal.Proposed, refusal.Corrected]);
        }
    }

    [Fact]
    public void TheDecisionsApplyInTheOrderTakenEachToWhatTheEarlierOnesGave()
    {
        var carts = Pattern("/carts/{cartId}");
        var baskets = Pattern("/carts/{basketId}");
        IPathDecision[] decisions =
        [
            new PathConfirmation(carts),
            new PathCorrection(carts, baskets),
            new PathCorrection(carts, Pattern("/carts/{bagId}")),
            new PathCorrection(baskets, Pattern("/carts/2024")),
            new PathCorrection(baskets, Pattern("/carts/{trolleyId}")),
            new PathConfirmation(baskets),
        ];

        var groups = Groups(Naming(), decisions, "/carts/7f3a", "/carts/2024", "/carts/9b2c");

        Assert.Equal(["/carts/{trolleyId} CORRECTED 2", "/carts/2024 CORRECTED 1"], groups.Select(Described));
    }

    [Fact]
    public void ARevertedRenameStaysRevertedWhateverIsDecidedAfter()
    {
        IPathDecision[] decisions =
        [
            new PathCorrection(Pattern("/carts/{cartId}"), Pattern("/carts/{a}")),
            new PathCorrection(Pattern("/carts/{a}"), Pattern("/carts/{cartId}")),
            new PathCorrection(Pattern("/carts/{cartId}"), Pattern("/carts/{cartId}")),
            new PathConfirmation(Pattern("/orders/{orderId}")),
        ];

        Assert.Equal("/carts/{cartId} CORRECTED 1", Described(Single(Naming(), decisions, "/carts/7f3a")));
    }

    [Theory]
    [InlineData("/orders/history", true)]
    [InlineData("/orders/C-1042", false)]
    [InlineData("/orders/recent", false)]
    public void APathAPersonKeptFixedMatchesOnlyAnExactOperation(string path, bool fixedPath)
    {
        var decisions = new PathDecisions(
        [
            new PathConfirmation(Pattern("/orders/recent")),
            new PathCorrection(Pattern("/orders/{orderId}"), Pattern("/orders/history")),
            new PathCorrection(Pattern("/orders/{orderId}"), Pattern("/orders/{id}")),
        ]);

        var call = new ObservedCall(
            new ObservedRequest(new CallTarget("GET", path), new ObservedInput("", null)),
            new ObservedResponse("200", new ObservedBody("{}", Json)));

        Assert.Equal(fixedPath, decisions.KeepsFixed(new ObservedPath(path)));
        Assert.Equal(
            fixedPath ? [] : ["GET /orders/{orderId}"],
            new ObservedCalls([call]).CasesFor(Contract("Order API", "GET /orders/{orderId}"), decisions)
                .Candidates().Stream().Select(example => example.Operation().Value));
    }

    [Fact]
    public void ADecisionIsStampedWithItsDecider()
    {
        var now = DateTimeOffset.Parse("2026-12-03T15:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
        var decided = new PathPatternDecided(new PathConfirmation(Pattern("/carts/{cartId}")), new PathDecisionStamp(new Decider("karim"), now));

        Assert.Equal("karim", decided.Stamp.Decider.Name);
        Assert.Throws<ArgumentException>(() => new Decider(" "));
        Assert.Equal("path.naming v2", PathNamingV2.Reference.Text());
    }

    private static string Described(PathPatternGroup group) =>
        group.Decided.Pattern.Text() + " " + group.Decided.Status.ToString().ToUpperInvariant() + " " + group.Calls();

    private static PathCorrectionInvalidException? Refusal(PathPattern from, PathPattern to)
    {
        try
        {
            _ = new PathCorrection(from, to);
            return null;
        }
        catch (PathCorrectionInvalidException refused)
        {
            return refused;
        }
    }

    private static PathPattern Pattern(string text) => PathPattern.Parse(text, NamingOrigin.Person());

    private static PathNamingV2 Naming(params RestContract[] contracts) => new(ContractPathTemplates.Of(contracts), NoDictionary);

    private static PathPatternGroup Single(PathNamingV2 naming, params string[] paths) => Single(naming, [], paths);

    private static PathPatternGroup Single(PathNamingV2 naming, IPathDecision[] decisions, params string[] paths)
    {
        var groups = Groups(naming, decisions, paths);
        Assert.True(groups.Count == 1, string.Join(", ", groups.Select(group => group.Decided.Pattern.Text())));
        Assert.True(groups[0].Decided.Pattern.NamedSegments().All(segment => !segment.Name.Generic()));
        return groups[0];
    }

    private static IReadOnlyList<PathPatternGroup> Groups(PathNamingV2 naming, IPathDecision[] decisions, params string[] paths) =>
        new ObservedPaths(paths.Select(path => new ObservedPath(path))).Grouped(naming, new PathDecisions(decisions));

    private static NamingDictionaryFile Dictionary(string name, string field, string value) => new(name, new DictionaryEntries(field, [value]));

    private static RestContract Contract(string api, params string[] operations)
    {
        var body = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None()));
        return new RestContract(
            ApiIdentity.Of(api, "1.3"),
            new ContractPaths(
                new ContractOperations(
                    [.. operations.Select(key => new ContractOperation(
                        new OperationKey(key),
                        new OperationSpecification(
                            new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification>()), null),
                            new ResponseSpecifications([new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(body, DeclaredExamples.None())))]))))]),
                new UnresolvedReferences([])));
    }
}
