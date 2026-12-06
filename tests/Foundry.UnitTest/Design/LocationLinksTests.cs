using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The links deduced from the <c>Location</c> header the traffic shows (E3.4): the target its path names among the
/// <c>GET</c> operations, each parameter fed by the top-level member of the body that holds the identifier, the expression
/// most calls agree on, and the bounds on hostile traffic. Port of LocationLinksTest.java.
/// </summary>
public sealed partial class LocationLinksTests
{
    private const string Created = "{\"id\":\"ORD-104233\",\"status\":\"CREATED\"}";

    [Fact]
    public void TheCreationsOfAnOrderLeadToItsReadingThroughTheMemberThatHoldsItsIdentifier()
    {
        var deduced = LocationLinks.Deduce(Orders("getOrder"), [.. Enumerable.Repeat(0, 18).Select(_ => Creation("/orders/ORD-104233", Created))]);

        Assert.Equal(["POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/id 18 location"], Described(deduced));
    }

    [Fact]
    public void ANumberIsHeldByANumberAndTheMemberMustBeAPlainNameThatReadsAsNoValue()
    {
        Assert.Equal(
            ["POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/orderId 1 location"],
            Described(LocationLinks.Deduce(Orders("getOrder"), [Creation("/orders/42", "{\"o id\":42,\"C-1042\":42,\"total\":420,\"orderId\":42}")])));
        Assert.Equal(
            [],
            Described(LocationLinks.Deduce(Orders("getOrder"), [Creation("/orders/4.2", "{\"id\":4.2}"), Creation("/orders/A", "{\"id\":\"B\"}")])));
    }

    [Fact]
    public void TheExpressionMostCallsAgreeOnWinsTheFirstOnATie()
    {
        List<LocationCall> tie = [Creation("/orders/A", "{\"id\":\"A\"}"), Creation("/orders/B", "{\"ref\":\"B\"}")];
        List<LocationCall> most = [.. tie, Creation("/orders/C", "{\"ref\":\"C\"}")];

        Assert.Equal(["POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/id 2 location"], Described(LocationLinks.Deduce(Orders("getOrder"), tie)));
        Assert.Equal(["POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/ref 3 location"], Described(LocationLinks.Deduce(Orders("getOrder"), most)));
    }

    [Fact]
    public void OnlyTheCallsWhoseBodyHoldsTheIdentifierAreCounted()
    {
        List<LocationCall> calls = [Creation("/orders/A", "{\"id\":\"A\"}"), Creation("/orders/B", "{}"), Creation("/orders/C", "not json"), Creation("/orders/D", "{\"id\":\"D\"}")];

        Assert.Equal(["POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/id 2 location"], Described(LocationLinks.Deduce(Orders("getOrder"), calls)));
    }

    [Fact]
    public void OnlyACallOfTheContractWhoseLocationNamesAnotherReadingLeadsSomewhere()
    {
        List<LocationCall> calls =
        [
            new LocationCall(new CallTarget("POST", "/carts"), Answer("/orders/A", "{\"id\":\"A\"}")),
            new LocationCall(new CallTarget("GET", "/orders/A"), Answer("/orders/A", "{\"id\":\"A\"}")),
            Creation("/orders/A/payments", "{\"id\":\"A\"}"),
            Creation("/unknown/A", "{\"id\":\"A\"}"),
            Creation("orders/A", "{\"id\":\"A\"}"),
        ];

        Assert.Equal([], Described(LocationLinks.Deduce(Orders("getOrder"), calls)));
    }

    [Fact]
    public void ATargetWithoutAPlainOperationIdIsNamedByItsOperationOnly() =>
        Assert.Equal(
            ["POST /orders → GET /orders/{orderId}  orderId=$response.body#/id 1 location"],
            Described(LocationLinks.Deduce(Orders("get order!"), [Creation("/orders/ORD-104233", Created)])));

    [Fact]
    public void ABodyTooLongOrBrokenFeedsNothingAndOnlyTheFirstThousandCallsAreRead()
    {
        var padded = "{\"id\":\"A\",\"pad\":\"" + new string('x', LocationLinks.LongestBody) + "\"}";
        Assert.Equal([], Described(LocationLinks.Deduce(Orders("getOrder"), [Creation("/orders/A", padded), Creation("/orders/A", "{\"id\":\"A")])));
        var fits = "{\"id\":\"A\",\"pad\":\"" + new string('x', LocationLinks.LongestBody - 19) + "\"}";
        Assert.Equal(LocationLinks.LongestBody, fits.Length);
        Assert.Single(LocationLinks.Deduce(Orders("getOrder"), [Creation("/orders/A", fits)]).Links);

        List<LocationCall> calls =
        [
            .. Enumerable.Range(0, LocationLinks.MostCalls).Select(_ => Creation("/orders/A", "{\"id\":\"A\"}")),
            Creation("/orders/B", "{\"ref\":\"B\"}"),
            Creation("/orders/B", "{\"ref\":\"B\"}"),
        ];
        Assert.Equal(["POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/id 1000 location"], Described(LocationLinks.Deduce(Orders("getOrder"), calls)));
    }

    [Theory]
    [InlineData("/orders/A", "/orders/A")]
    [InlineData("/orders/A?page=2#top", "/orders/A")]
    [InlineData("/orders/A#top", "/orders/A")]
    [InlineData("https://api.example.com/orders/A?x=1", "/orders/A")]
    [InlineData("https://api.example.com", "/")]
    [InlineData("https://api.example.com?x=1", "/")]
    [InlineData("HTTP://h:8080/a", "/a")]
    [InlineData("http://[::1]:8080/orders/A", "/orders/A")]
    [InlineData("https://[2001:db8::7]/orders/A", "/orders/A")]
    [InlineData("//api.example.com/orders/A", "/orders/A")]
    [InlineData("//[::1]/orders/A?x=1", "/orders/A")]
    [InlineData("http://[::1", null)]
    [InlineData("orders/A", null)]
    [InlineData("mailto:claire@example.com", null)]
    [InlineData("1http://h/a", null)]
    [InlineData("", null)]
    public void TheLocationNamesThePathOfAPathOrOfAnAbsoluteUrl(string location, string? path) =>
        Assert.Equal(path, LocationLinks.Path(location));

    [Fact]
    public void ALocationLongerThanTwoThousandAndFortyEightCharactersNamesNoPath()
    {
        var longest = "/" + new string('a', LocationLinks.LongestLocation - 1);

        Assert.Equal(longest, LocationLinks.Path(longest));
        Assert.Null(LocationLinks.Path(longest + "a"));
    }

    private static List<string> Described(DeducedLinks deduced) => [.. deduced.Links.Select(Described)];

    private static string Described(DeducedLink deduced)
    {
        var link = deduced.Link.Link.Link;
        return deduced.Link.Operation.Value + " → " + link.Target.Operation!.Value + " "
            + (link.Target.Identifier ?? string.Empty) + " "
            + string.Join(",", link.Parameters.Select(parameter => parameter.Name + "=" + parameter.Expression))
            + " " + deduced.Calls + " " + deduced.Link.Link.Origin.Code();
    }

    private static LocationCall Creation(string location, string body) => new(new CallTarget("POST", "/orders"), Answer(location, body));

    private static LocatedAnswer Answer(string location, string body) => new(location, body);

    private static WorkflowOperations Orders(string readingId) =>
        new([Operation("POST /orders", "createOrder"), Operation("POST /orders/{orderId}/payments", "payOrder"), Operation("GET /orders/{orderId}", readingId)]);

    private static WorkflowOperation Operation(string key, string identifier)
    {
        var parameters = PathParameter().Matches(key).Select(match => new DeclaredParameter(match.Groups[1].Value, ParameterPlace.Path));
        return new WorkflowOperation(
            new OperationKey(key),
            new OperationFacts(
                new OperationAddress(identifier, new DeclaredParameters([.. parameters])),
                new OperationBehaviour(
                    new OperationAnswer(new SuccessStatus(200), new AnswerTerms(new EnumeratedFields([]), new ContractLinks([]))),
                    new NamedExamples([]))));
    }

    [GeneratedRegex(@"\{([^}]+)}")]
    private static partial Regex PathParameter();
}
