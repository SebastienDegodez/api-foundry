using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Dispatchers;

/// <summary>
/// The dispatch rule of #626 on the request changes the acceptance scenarios of pipeline-dispatchers.feature do not reach
/// through Contract Quotes (test-plan rows, branch unreachable through the acceptance criteria): a query parameter, an
/// Accept header that routes nothing, a body member removed, nested or of another type, a whole body, an array, a 403
/// without 401, and what each visitor (declarative emitter, JS emitter, evaluator, describer) makes of them.
/// </summary>
public sealed class DispatchRulesTests
{
    private static readonly OperationKey Search = new("POST /holders/{holderId}/search");

    [Fact]
    public void Each_change_of_the_request_routes_its_example_and_the_nominal_is_the_fallback()
    {
        var deduced = Deduced(
            null,
            Example("nominal", Technique.Nominal, "200", Parameters(("holderId", "\"H-1\""), ("page", "1")), "{\"name\":\"Ada\",\"address\":{\"city\":\"Lyon\"},\"tags\":[\"a\"]}"),
            Example("page 2", Technique.BoundaryValues, "200", Parameters(("holderId", "\"H-1\""), ("page", "2")), "{\"name\":\"Ada\",\"address\":{\"city\":\"Lyon\"},\"tags\":[\"a\"]}"),
            Example("no page", Technique.ConstraintNegative, "400", Parameters(("holderId", "\"H-1\"")), "{\"name\":\"Ada\",\"address\":{\"city\":\"Lyon\"},\"tags\":[\"a\"]}"),
            Example("not an object", Technique.ConstraintNegative, "400", Parameters(("holderId", "\"H-1\""), ("page", "1")), "\"text\""),
            Example("no body", Technique.ConstraintNegative, "400", Parameters(("holderId", "\"H-1\""), ("page", "1")), null),
            Example("no name", Technique.ConstraintNegative, "400", Parameters(("holderId", "\"H-1\""), ("page", "1")), "{\"address\":{\"city\":\"Lyon\"},\"tags\":[\"a\"]}"),
            Example("city", Technique.BoundaryValues, "200", Parameters(("holderId", "\"H-1\""), ("page", "1")), "{\"name\":\"Ada\",\"address\":{\"city\":\"Nice\"},\"tags\":[\"a\"]}"),
            Example("name and city", Technique.BoundaryValues, "200", Parameters(("holderId", "\"H-1\""), ("page", "1")), "{\"name\":\"Bob\",\"address\":{\"city\":\"Nice\"},\"tags\":[\"a\"]}"),
            Example("tags", Technique.BoundaryValues, "200", Parameters(("holderId", "\"H-1\""), ("page", "1")), "{\"name\":\"Ada\",\"address\":{\"city\":\"Lyon\"},\"tags\":[\"b\"]}"),
            Example("xml", Technique.Nominal, "200", Parameters(("holderId", "\"H-1\""), ("page", "1")).Accepting(new MediaType("application/xml")), "{\"name\":\"Ada\",\"address\":{\"city\":\"Lyon\"},\"tags\":[\"a\"]}"));

        Assert.Equal(
            [
                "when query page is one of \"2\" → \"page 2\"",
                "when query page is missing → \"no page\"",
                "when body is one of \"text\" → \"not an object\"",
                "when body is missing → \"no body\"",
                "when body /name is missing → \"no name\"",
                "when body /address/city is one of \"Nice\" → \"city\"",
                "when body /name is one of \"Bob\" and body /address/city is one of \"Nice\" → \"name and city\"",
                "otherwise → \"nominal\"",
            ],
            deduced.Description());
        Assert.True(deduced.Needed());
        // Accept negotiates the media type, it never picks the example (#625): "xml", which only asks for another, is unrouted.
        Assert.Equal(
            [
                new UnreachableExample(new ExampleName("name and city"), new ExampleName("city")),
                new UnreachableExample(new ExampleName("tags"), new ExampleName("nominal")),
                new UnreachableExample(new ExampleName("xml"), new ExampleName("nominal")),
            ],
            deduced.Unreachable());
        Assert.Equal("JS", deduced.Dispatcher().Kind);
        Assert.EndsWith("return \"nominal\";", deduced.Dispatcher().Rules, StringComparison.Ordinal);
    }

    [Fact]
    public void A_rule_reads_each_value_of_a_request_once_however_many_choices_ask_it()
    {
        var deduced = Deduced(
            null,
            [.. Enumerable.Range(0, 5).Select(rank => Example("state " + rank, rank == 0 ? Technique.Nominal : Technique.BoundaryValues, "200", Parameters(), $"{{\"state\":\"S{rank}\"}}"))]);
        var request = new CountedRequest("S4");

        Assert.Equal("state 4", deduced.Reached(request).Value);
        Assert.Equal(["/state"], request.Read);
    }

    [Fact]
    public void The_JS_dispatcher_reads_the_body_query_and_headers_it_tests_and_ends_with_the_fallback()
    {
        var rule = new DispatchRule(
            [
                new DispatchChoice(new MissingCondition(new HeaderValue("X-Api-Key")), new ExampleName("declared-error-401")),
                new DispatchChoice(new AllCondition([new OneOfCondition(new QueryValue("page"), new KnownValues(["2"])), new MissingCondition(new BodyValue("/a~1b"))]), new ExampleName("page \"2\"")),
                new DispatchChoice(new OneOfCondition(new PathValue("holderId"), new KnownValues(["H-1", "H\\2"])), new ExampleName("nominal")),
            ],
            new ExampleName("declared-error-404"));

        var script = JsEmitter.Emit(rule);

        Assert.Equal("JS", script.Kind);
        Assert.EndsWith(
            """
            if (header("X-Api-Key") === undefined) return "declared-error-401";
            if ((["2"].includes(String(query("page")))) && (at(body, "/a~1b") === undefined)) return "page \"2\"";
            if (["H-1", "H\\2"].includes(String(mockRequest.getURIParameter("holderId")))) return "nominal";
            return "declared-error-404";
            """,
            script.Rules);
        Assert.StartsWith("const at = (doc, pointer) =>", script.Rules, StringComparison.Ordinal);
        Assert.Contains("const header = (name) =>", script.Rules, StringComparison.Ordinal);
        Assert.Contains("const query = (name) =>", script.Rules, StringComparison.Ordinal);
    }

    [Fact]
    public void A_JS_dispatcher_on_a_path_parameter_alone_needs_no_helper()
    {
        var rule = new DispatchRule([new DispatchChoice(new OneOfCondition(new PathValue("id"), new KnownValues(["a", "b"])), new ExampleName("x"))], new ExampleName("y"));

        Assert.Equal("if ([\"a\", \"b\"].includes(String(mockRequest.getURIParameter(\"id\")))) return \"x\";\nreturn \"y\";", JsEmitter.Emit(rule).Rules);
    }

    [Theory]
    [InlineData("query", "FALLBACK", "{\"dispatcher\": \"URI_PARAMS\", \"dispatcherRules\": \"page\", \"fallback\": \"nominal\"}")]
    [InlineData("path", "FALLBACK", "{\"dispatcher\": \"URI_PARTS\", \"dispatcherRules\": \"page\", \"fallback\": \"nominal\"}")]
    [InlineData("body", "JSON_BODY", "{\"exp\": \"/page\", \"operator\": \"equals\", \"cases\": {\"1\": \"one\", \"2\": \"two\", \"default\": \"nominal\"}}")]
    public void A_single_criterion_is_written_as_a_declarative_dispatcher(string place, string kind, string rules)
    {
        IDispatchValue value = place switch
        {
            "query" => new QueryValue("page"),
            "path" => new PathValue("page"),
            _ => new BodyValue("/page"),
        };
        var rule = new DispatchRule([Choice(value, "1", "one"), Choice(value, "2", "two")], new ExampleName("nominal"));

        Assert.Equal(new MicrocksDispatcher(kind, rules), DeclarativeEmitter.Emit(rule));
    }

    [Theory]
    [InlineData("0.00")]
    [InlineData("1000.00")]
    [InlineData("1e2")]
    [InlineData("-0")]
    public void A_body_number_Jackson_reads_as_another_text_needs_the_JS_dispatcher(string known)
    {
        // JSON_BODY compares Jackson's asText(): 0.00 is "0.0", 1000.00 "1000.0", 1e2 "100.0", -0 "0".
        var rule = new DispatchRule([Choice(new BodyValue("/amount"), known, "bound"), Choice(new BodyValue("/amount"), "5", "five")], new ExampleName("nominal"));

        Assert.Null(DeclarativeEmitter.Emit(rule));
        Assert.Equal("JS", (DeclarativeEmitter.Emit(rule) ?? JsEmitter.Emit(rule)).Kind);
    }

    [Fact]
    public void The_JS_dispatcher_compares_a_body_number_as_a_number_too()
    {
        // String(JSON.parse("0.00")) is "0": the text alone misses the example's own request.
        var rule = new DispatchRule(
            [
                new DispatchChoice(new OneOfCondition(new BodyValue("/amount"), new KnownValues(["0.00", "007", "text"])), new ExampleName("bound")),
                new DispatchChoice(new OneOfCondition(new QueryValue("page"), new KnownValues(["2.50"])), new ExampleName("page")),
            ],
            new ExampleName("nominal"));

        Assert.EndsWith(
            """
            if (["0.00", "007", "text"].includes(String(at(body, "/amount"))) || [0.00].includes(at(body, "/amount"))) return "bound";
            if (["2.50"].includes(String(query("page")))) return "page";
            return "nominal";
            """,
            JsEmitter.Emit(rule).Rules);
    }

    public static TheoryData<DispatchRule> RulesNoDeclarativeDispatcherWrites() =>
    [
        new DispatchRule([], new ExampleName("nominal")),
        new DispatchRule([Choice(new HeaderValue("Accept"), "application/xml", "xml")], new ExampleName("nominal")),
        new DispatchRule([Choice(new BodyValue(""), "text", "text")], new ExampleName("nominal")),
        new DispatchRule([Choice(new QueryValue("page"), "default", "one")], new ExampleName("nominal")),
        new DispatchRule([Choice(new QueryValue("page"), "1", "one"), Choice(new QueryValue("page"), "1", "two")], new ExampleName("nominal")),
        new DispatchRule([Choice(new QueryValue("page"), "1", "one"), Choice(new QueryValue("size"), "2", "two")], new ExampleName("nominal")),
        new DispatchRule([new DispatchChoice(new OneOfCondition(new QueryValue("page"), new KnownValues(["1", "2"])), new ExampleName("one"))], new ExampleName("nominal")),
        new DispatchRule([new DispatchChoice(new MissingCondition(new QueryValue("page")), new ExampleName("one"))], new ExampleName("nominal")),
    ];

    [Theory]
    [MemberData(nameof(RulesNoDeclarativeDispatcherWrites))]
    public void A_header_a_whole_body_a_default_case_a_repeated_value_or_several_criteria_need_the_JS_dispatcher(DispatchRule rule) =>
        Assert.Null(DeclarativeEmitter.Emit(rule));

    [Fact]
    public void Without_a_401_the_403_answers_a_request_without_the_credential()
    {
        var deduced = Deduced(
            new RequiredCredential("Authorization"),
            Example("nominal", Technique.Nominal, "200", Parameters(("holderId", "\"H-1\"")), null),
            Example("declared-error-403", Technique.DeclaredError, "403", Parameters(("holderId", "\"unknown-holderId-403\"")), null));

        Assert.Equal(["when header Authorization is missing → \"declared-error-403\"", "otherwise → \"nominal\""], deduced.Description());
        Assert.Empty(deduced.Unreachable());
    }

    [Fact]
    public void Variations_on_path_and_query_parameters_alone_are_left_to_the_dispatcher_Microcks_infers()
    {
        var deduced = Deduced(
            null,
            Example("nominal", Technique.Nominal, "200", Parameters(("holderId", "\"H-1\""), ("page", "1")), null),
            Example("both", Technique.BoundaryValues, "200", Parameters(("holderId", "\"H-2\""), ("page", "2")), null));

        Assert.Equal(["when path holderId is one of \"H-2\" and query page is one of \"2\" → \"both\"", "otherwise → \"nominal\""], deduced.Description());
        Assert.False(deduced.Needed());
    }

    [Fact]
    public void An_operation_with_a_single_example_or_no_nominal_one_has_no_rule()
    {
        var nominal = Example("nominal", Technique.Nominal, "200", Parameters(("holderId", "\"H-1\"")), null);
        var error = Example("declared-error-404", Technique.DeclaredError, "404", Parameters(("holderId", "\"H-404\"")), null);

        Assert.Null(DispatchDeduction.Of(Examples(null, nominal)));
        Assert.Null(DispatchDeduction.Of(Examples(null, error, error with { })));
    }

    private static DispatchChoice Choice(IDispatchValue value, string known, string example) =>
        new(new OneOfCondition(value, new KnownValues([known])), new ExampleName(example));

    private static DeducedDispatch Deduced(RequiredCredential? credential, params Example[] examples) =>
        DispatchDeduction.Of(Examples(credential, examples)) ?? throw new InvalidOperationException("no rule");

    private static OperationExamples Examples(RequiredCredential? credential, params Example[] examples) =>
        new(new ContractOperation(Search, new OperationSpecification(
            new RequestSpecification(
                new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification>(), new Dictionary<string, IReadOnlyList<ExampleValue>>(), new RequestRequirements([], credential)),
                null),
            new ResponseSpecifications([]))), [.. examples]);

    private static ExampleParameters Parameters(params (string Name, string Json)[] parameters) =>
        new(parameters.ToDictionary(parameter => parameter.Name, parameter => new ExampleValue(parameter.Json)));

    private static Example Example(string name, Technique technique, string status, ExampleParameters parameters, string? body) =>
        new(new ExampleKey(Search, new ExampleName(name)), ExampleLabel.Of(technique),
            new ExampleExchange(new ExampleRequest(parameters, body is null ? null : new ExampleValue(body)), new ExampleResponse(status, null)));

    private sealed class CountedRequest(string state) : IDispatchValueVisitor<string?>
    {
        internal List<string> Read { get; } = [];

        public string? Body(BodyValue value)
        {
            Read.Add(value.Location);
            return state;
        }

        public string? Path(PathValue value) => throw new InvalidOperationException("The rule reads no path.");

        public string? Query(QueryValue value) => throw new InvalidOperationException("The rule reads no query.");

        public string? Header(HeaderValue value) => throw new InvalidOperationException("The rule reads no header.");
    }
}
