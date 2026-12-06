using System.Globalization;
using System.Text;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// How an observed call finds its operation among the operations of a contract and which values its candidate keeps
/// (E2.3): technical cases the acceptance criteria do not decide one by one (matching of path templates, query decoding),
/// swept here. Port of ObservedCallsTest.java.
/// </summary>
public sealed class ObservedCallsTests
{
    private static readonly MediaType Json = new("application/json");
    private static readonly RestContract Pastry = Contract(
        "GET /pastry", "GET /pastry/{name}", "GET /pastry/history", "PATCH /pastry/{name}", "GET /bakers/{baker}/pastry/{name}");

    [Theory]
    [InlineData("GET", "/pastry/Millefeuille", "GET /pastry/{name}")]
    [InlineData("get", "/pastry/Eclair", "GET /pastry/{name}")]
    [InlineData("GET", "/pastry/history", "GET /pastry/history")]
    [InlineData("GET", "/pastry", "GET /pastry")]
    [InlineData("PATCH", "/pastry/Tarte", "PATCH /pastry/{name}")]
    [InlineData("GET", "/bakers/karim/pastry/Flan", "GET /bakers/{baker}/pastry/{name}")]
    [InlineData("GET", "/pastry/", "none")]
    [InlineData("GET", "/pastry/Tarte/slices", "none")]
    [InlineData("DELETE", "/pastry/Tarte", "none")]
    [InlineData("GET", "/orders/42", "none")]
    public void ACallBelongsToTheOperationWhoseTemplateItMatchesAnExactPathFirst(string method, string path, string operation)
    {
        var operations = Calls(Call(method, path, "", "{}")).CasesFor(Pastry).Candidates().Stream()
            .Select(example => example.Operation().Value).ToList();

        Assert.Equal(operation == "none" ? [] : [operation], operations);
    }

    [Fact]
    public void TheCandidateKeepsThePathValuesTheQueryAndTheBodiesDecoded()
    {
        var candidate = Calls(Call(
                "GET", "/bakers/Jean%20Paul/pastry/Mille-feuille", "size=S&flavour=caf%C3%A9&size=M&empty=&flag&name=other",
                "{\"name\":\"Mille-feuille\"}"))
            .CasesFor(Pastry).Candidates().Stream().First();

        Assert.Equal("baker=\"Jean Paul\" name=\"Mille-feuille\" size=\"S\" flavour=\"café\" empty=\"\" flag=\"\"", Parameters(candidate));
        Assert.Equal(new ExampleValue("{\"name\":\"Mille-feuille\"}"), candidate.Request().Body);
        Assert.Equal(new ExampleResponse("200", new Payload(Json, new ExampleValue("{\"name\":\"Mille-feuille\"}"))), candidate.Response());
        Assert.Empty(candidate.Values().Notes);
    }

    [Fact]
    public void ABodyThatIsNotJsonIsWrittenAsAJsonString()
    {
        var call = new ObservedCall(
            new ObservedRequest(new CallTarget("PATCH", "/pastry/Tarte"), new ObservedInput("", new ObservedBody("size=S", new MediaType("text/plain")))),
            new ObservedResponse("204", null));

        var candidate = Calls(call).CasesFor(Pastry).Candidates().Stream().First();

        Assert.Equal(new ExampleValue("\"size=S\""), candidate.Request().Body);
        Assert.Equal(new ExampleResponse("204", null), candidate.Response());
        Assert.Equal([new ValueNote(ValuePath.ResponseBody(), "IncompleteExchange")], candidate.Values().Notes);
    }

    [Fact]
    public void CandidatesAreNumberedPerOperationInTheOrderTheirClassAppears()
    {
        var calls = Calls(
            Call("GET", "/pastry/Eclair", "", "{}"),
            Call("GET", "/pastry", "", "[]"),
            Answered(Call("GET", "/pastry/Tarte", "", null), "404"),
            Call("GET", "/pastry/Chou", "", "{}"));

        Assert.Equal(
            ["GET /pastry/{name} traffic-1", "GET /pastry traffic-1", "GET /pastry/{name} traffic-2"],
            calls.CasesFor(Pastry).Candidates().Stream().Select(example => example.Operation().Value + " " + example.Name()));
        Assert.Equal(Technique.Traffic, calls.CasesFor(Pastry).Candidates().Stream().First().Technique());
    }

    [Theory]
    [InlineData("/pastry/50%", "q=50%", "name=\"50%\" q=\"50%\"")]
    [InlineData("/pastry/%zz", "q=%zz&r=%", "name=\"%zz\" q=\"%zz\" r=\"%\"")]
    [InlineData("/pastry/a+b", "q=a+b&r=a%2Bb", "name=\"a+b\" q=\"a b\" r=\"a+b\"")]
    [InlineData("/pastry/caf%C3%A9%", "q=%C3%28", "name=\"café%\" q=\"%C3%28\"")]
    public void ABadEscapeIsKeptAsObservedAndAPlusIsASpaceOnlyInTheQuery(string path, string query, string expected)
    {
        var candidate = Calls(Call("GET", path, query, "{}")).CasesFor(Pastry).Candidates().Stream().First();

        Assert.Equal(expected, Parameters(candidate));
    }

    [Fact]
    public void AContractKeepsAtMostAHundredClassesTheFirstToAppearStillCountsTheirCallsAndCountsTheCallsLeftOut()
    {
        IReadOnlyList<ObservedCall> classes = [.. Enumerable.Range(1, 101).Select(index =>
            Answered(Call("GET", "/pastry/p" + index, "", null), (199 + index).ToString(CultureInfo.InvariantCulture)))];
        var calls = new ObservedCalls(classes.Concat([classes[0], classes[99]]));

        var observed = calls.CasesFor(Pastry);
        var cases = observed.Stream().ToList();

        Assert.Equal(
            [100, "name=\"p1\"", 2, "name=\"p100\"", 2, 1L],
            new object[]
            {
                cases.Count, Parameters(cases[0].Candidate()), cases[0].Calls().Value, Parameters(cases[99].Candidate()),
                cases[99].Calls().Value, observed.LeftOutCalls(),
            });
    }

    private static string Parameters(Example example)
    {
        var text = new StringBuilder();
        example.Request().Parameters.ForEach((name, value) => text.Append(name).Append('=').Append(value.Json).Append(' '));
        return text.ToString().Trim();
    }

    private static ObservedCall Answered(ObservedCall call, string status) =>
        new(call.Request, new ObservedResponse(status, call.Response.Body));

    private static ObservedCalls Calls(params ObservedCall[] calls) => new(calls);

    private static ObservedCall Call(string method, string path, string query, string? body) =>
        new(
            new ObservedRequest(new CallTarget(method, path), new ObservedInput(query, body is null ? null : new ObservedBody(body, Json))),
            new ObservedResponse("200", body is null ? null : new ObservedBody(body, Json)));

    private static RestContract Contract(params string[] operations)
    {
        var anObject = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None()));
        return new RestContract(ApiIdentity.Of("API Pastry", "2.0"), new ContractPaths(
            new ContractOperations([.. operations.Select(key => new ContractOperation(
                new OperationKey(key),
                new OperationSpecification(
                    new RequestSpecification(ParameterSpecifications.None(), null),
                    new ResponseSpecifications([new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(anObject, DeclaredExamples.None())))]))))]),
            new UnresolvedReferences([])));
    }
}
