using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Story #10: the examples of the declared error responses and the negatives of the request body constraints (E1.2,
/// E1.17), and the notice of an operation without error response.
/// </summary>
public sealed class DeclaredErrorDesignerTests
{
    private static readonly OperationKey ReadPastry = new("GET /pastry/{name}");
    private static readonly OperationKey CreateOrder = new("POST /orders");
    private static readonly MediaType Json = new("application/json");
    private static readonly ValueResolution Resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete,
        ValueLanguage.French, new SeededDrawSource());
    private static readonly RequestSpecification NoRequest = new(ParameterSpecifications.None(), null);
    private static readonly RequiredCredential Bearer = new("Authorization");
    private static readonly RequestSpecification PastryName = new(
        new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["name"] = Leaf("string", "\"Millefeuille\"") }), null);
    private static readonly RequestSpecification Secured = new(
        new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification>(), new Dictionary<string, IReadOnlyList<ExampleValue>>(), new RequestRequirements([], Bearer)),
        null);

    [Fact]
    public void ReproducesTheErrorResponseWithItsNominalPayload()
    {
        var notFound = ContentResponse.Of("404",
            new DeclaredContent(Json, new BodySpecification(null, Declared("{\"title\":\"Unknown\"}"))));

        var example = Errors(Operation(ReadPastry, PastryName, notFound))[0];

        Assert.Equal(
            new ExampleResponse("404", new Payload(Json, new ExampleValue("{\"title\":\"Unknown\"}"))),
            example.Response());
    }

    [Theory]
    [InlineData("string", "\"Millefeuille\"", "\"unknown-name-404\"")]
    [InlineData("string", "\"unknown-name-404\"", "\"unknown-name-404-1\"")]
    [InlineData(null, null, "\"unknown-name-404\"")]
    [InlineData("integer", "42", "999404")]
    [InlineData("number", "999404", "9994041")]
    [InlineData("boolean", "true", "\"unknown-name-404\"")]
    public void GivesThePathParameterAValueTheContractDoesNotDeclare(string? type, string? declaredExample, string absentValue)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Leaf(type, declaredExample),
            ["lang"] = Leaf("string", "\"fr\""),
            ["unresolved"] = Leaf("string", null),
        };
        var operation = Operation(ReadPastry,
            new RequestSpecification(new ParameterSpecifications(parameters), Leaf("object", "{\"a\":1}")), Response("404"));

        var request = Errors(operation)[0].Request();

        Assert.Equal(["name=" + absentValue, "lang=\"fr\""], Parameters(request));
        Assert.Equal(new ExampleValue("{\"a\":1}"), request.Body);
    }

    [Fact]
    public void TakesAValueDistinctPerErrorStatusAndAvoidsAnEnumeratedValue()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = new SchemaSpecification(
                new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"unknown-name-401\"")])),
                new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())),
        };
        var operation = Operation(ReadPastry,
            new RequestSpecification(new ParameterSpecifications(parameters, new Dictionary<string, IReadOnlyList<ExampleValue>>(), new RequestRequirements([], Bearer)), null),
            Response("404"), Response("401"));

        var values = Errors(operation).SelectMany(example => Parameters(example.Request())).ToList();

        Assert.Equal(["name=\"unknown-name-404\"", "name=\"unknown-name-401-1\""], values);
    }

    public static TheoryData<string[], string, string[]> ValidationResponses() => new()
    {
        { ["422", "400"], "400", [] },
        { ["404", "422"], "422", [] },
    };

    [Theory]
    [MemberData(nameof(ValidationResponses))]
    public void GivesTheNegativesToTheFirst400ElseTheFirst422(string[] statuses, string validation, string[] declaredErrors)
    {
        var operation = Operation(CreateOrder,
            new RequestSpecification(ParameterSpecifications.None(), Leaf("integer", "3")),
            [.. statuses.Select(Response)]);

        var examples = Errors(operation);

        Assert.Equal(
            declaredErrors.Append("negative-type").OrderBy(name => name, StringComparer.Ordinal).ToList(),
            examples.Select(example => example.Name()).OrderBy(name => name, StringComparer.Ordinal).ToList());
        var negative = examples.First(example => example.Name() == "negative-type");
        Assert.Equal(validation, negative.Response().Status);
        Assert.Equal(Technique.ConstraintNegative, negative.Technique());
        Assert.Equal(new ExampleValue("\"not-an-integer\""), negative.Request().Body);
    }

    public static TheoryData<ContractOperation, string, UnreachableReason> UnreachableErrors() => new()
    {
        { Operation(CreateOrder, NoRequest, Response("404")), "404", UnreachableReason.NoPathParameter },
        { Operation(ReadPastry, NoRequest, Response("404")), "404", UnreachableReason.NoPathParameter },
        { Operation(ReadPastry, NoRequest, Response("401")), "401", UnreachableReason.NoCredentialRequired },
        { Operation(ReadPastry, NoRequest, Response("403")), "403", UnreachableReason.NoCredentialRequired },
        { Operation(ReadPastry, Secured, Response("401"), Response("403")), "403", UnreachableReason.CredentialValueUndefined },
        { Operation(CreateOrder, NoRequest, Response("400")), "400", UnreachableReason.NoViolatedConstraint },
        { Operation(ReadPastry, NoRequest, Response("409")), "409", UnreachableReason.NotTiedToRequest },
        { Operation(ReadPastry, NoRequest, Response("429")), "429", UnreachableReason.NotTiedToRequest },
        { Operation(ReadPastry, NoRequest, Response("500")), "500", UnreachableReason.NotTiedToRequest },
        { Operation(CreateOrder, new RequestSpecification(ParameterSpecifications.None(), Leaf("integer", "3")), Response("400"), Response("422")), "422", UnreachableReason.NotTiedToRequest },
    };

    // #626: an error response no request of the contract tells apart from the nominal one gets no example, which no mock
    // could reach; the design reports it with the reason instead.
    [Theory]
    [MemberData(nameof(UnreachableErrors))]
    public void ReportsTheErrorResponseNoRequestOfTheContractTellsApartInsteadOfDesigningIt(
        ContractOperation operation, string status, UnreachableReason reason)
    {
        var design = Design(new DeclaredErrorDesigner(), operation);

        Assert.DoesNotContain(design.Examples.Stream(), example => example.Response().Status == status);
        Assert.Contains(new UnreachableError(operation.Operation, new UnreachableResponse(status, reason)), design.Unreachable());
    }

    public static TheoryData<ContractOperation, string> ReachableErrors() => new()
    {
        { Operation(ReadPastry, PastryName, Response("404")), "404" },
        { Operation(CreateOrder, Secured, Response("401")), "401" },
        { Operation(CreateOrder, Secured, Response("403")), "403" },
        { Operation(ReadPastry, Secured, Response("401"), Response("403"), Response("404")), "401" },
    };

    // #626: an unknown identifier in the path reaches the 404, a request without the credential the 401, else the 403.
    [Theory]
    [MemberData(nameof(ReachableErrors))]
    public void DesignsTheErrorResponseARequestOfTheContractTellsApart(ContractOperation operation, string status)
    {
        var design = Design(new DeclaredErrorDesigner(), operation);

        Assert.Contains(design.Examples.Stream(), example => example.Name() == "declared-error-" + status);
        Assert.DoesNotContain(design.Unreachable(), error => error.Response.Status == status);
    }

    // #626: the validation response gets the request that leaves out each required query parameter, before the negatives
    // of the body; a path parameter is never left out, as its request would name another path.
    [Fact]
    public void LeavesOutEachRequiredQueryParameterForTheValidationResponse()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Leaf("string", "\"Millefeuille\""),
            ["holderId"] = Leaf("string", "\"H-1\""),
            ["lang"] = Leaf("string", "\"fr\""),
        };
        var operation = Operation(new OperationKey("POST /pastry/{name}"),
            new RequestSpecification(new ParameterSpecifications(parameters, new Dictionary<string, IReadOnlyList<ExampleValue>>(), new RequestRequirements(["name", "holderId"], null)), Leaf("integer", "3")),
            Response("400"));

        var examples = Errors(operation);

        Assert.Equal(["negative-required-holderId", "negative-type"], examples.Select(example => example.Name()).ToList());
        var omission = examples[0];
        Assert.Equal(["name=\"Millefeuille\"", "lang=\"fr\""], Parameters(omission.Request()));
        Assert.Equal(new ExampleValue("3"), omission.Request().Body);
        Assert.Equal("400", omission.Response().Status);
        Assert.Equal(Technique.ConstraintNegative, omission.Technique());
        Assert.DoesNotContain(omission.Values().Values, trace => trace.Path.Text == "request.parameters.holderId");
        Assert.Contains(omission.Values().Values, trace => trace.Path.Text == "request.parameters.lang");
        Assert.Empty(Design(new DeclaredErrorDesigner(), operation).Unreachable());
    }

    // #626: a required parameter the nominal request does not send either (no value resolves for it) is no negative: its
    // request would be the nominal one.
    [Fact]
    public void LeavesOutNoRequiredParameterTheNominalRequestDoesNotSend()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["orderId"] = Leaf("string", null) };
        var operation = Operation(new OperationKey("GET /shipments"),
            new RequestSpecification(new ParameterSpecifications(parameters, new Dictionary<string, IReadOnlyList<ExampleValue>>(), new RequestRequirements(["orderId"], null)), null),
            Response("400"));

        var design = Design(new DeclaredErrorDesigner(), operation);

        Assert.Empty(design.Examples.Stream());
        Assert.Equal([new UnreachableError(operation.Operation, new UnreachableResponse("400", UnreachableReason.NoViolatedConstraint))], design.Unreachable());
    }

    [Fact]
    public void DesignsOneNegativePerConstraintOfTheBodyFieldsInContractOrder()
    {
        var customer = new OrderedDictionary<string, SchemaSpecification>
        {
            ["email"] = Schema(new SchemaType("string", "email"), SchemaMembers.None()),
            ["nickname"] = Leaf(null, null),
        };
        var order = new OrderedDictionary<string, SchemaSpecification>
        {
            ["customer"] = Schema(SchemaType.Of("object"), new SchemaMembers(new Properties(customer, ["email", "absent"]), null)),
            ["reference"] = Patterned(SchemaType.Of("string"), "^ORD-[0-9]{6}$"),
            ["lines"] = Schema(SchemaType.Of("array"),
                new SchemaMembers(Properties.None(), Schema(SchemaType.Of("integer"), SchemaMembers.None()))),
        };
        var body = new SchemaSpecification(
            new DeclaredValues(
                new ExampleValue("{ \"customer\" : { \"email\" : \"lea@example.com\" , \"tags\" : [\"a,}\", {\"b\":\"]\"}] }, \"reference\":\"ORD-104233\" }"),
                EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(order, ["customer"]), null)));
        var operation = Operation(CreateOrder, new RequestSpecification(ParameterSpecifications.None(), body),
            Response("201"), Response("400"));

        var negatives = new OrderedDictionary<string, string>();
        foreach (var example in Errors(operation))
        {
            negatives[example.Name()] = (example.Request().Body?.Json ?? "none") + " " + example.Response().Status;
        }

        // A member the negative does not touch keeps its text as the contract wrote it.
        var customerAsWritten = "{ \"email\" : \"lea@example.com\" , \"tags\" : [\"a,}\", {\"b\":\"]\"}] }";
        var tags = "\"tags\":[\"a,}\", {\"b\":\"]\"}]";
        var expected = new OrderedDictionary<string, string>
        {
            ["negative-type"] = "\"not-an-object\" 400",
            ["negative-type-customer"] = "{\"customer\":\"not-an-object\",\"reference\":\"ORD-104233\"} 400",
            ["negative-required-customer"] = "{\"reference\":\"ORD-104233\"} 400",
            ["negative-type-customer.email"] = "{\"customer\":{\"email\":12345," + tags + "},\"reference\":\"ORD-104233\"} 400",
            ["negative-format-customer.email"] = "{\"customer\":{\"email\":\"claire.martin\"," + tags + "},\"reference\":\"ORD-104233\"} 400",
            ["negative-required-customer.email"] = "{\"customer\":{" + tags + "},\"reference\":\"ORD-104233\"} 400",
            ["negative-type-reference"] = "{\"customer\":" + customerAsWritten + ",\"reference\":12345} 400",
            ["negative-pattern-reference"] = "{\"customer\":" + customerAsWritten + ",\"reference\":\"!\"} 400",
            ["negative-type-lines"] = "{\"customer\":" + customerAsWritten + ",\"reference\":\"ORD-104233\",\"lines\":\"not-an-array\"} 400",
        };
        Assert.Equal(expected.Select(entry => entry.Key + "=" + entry.Value), negatives.Select(entry => entry.Key + "=" + entry.Value));
    }

    [Fact]
    public void ReplacesAValueOnTheWayThatIsNotAnObject()
    {
        var customer = new OrderedDictionary<string, SchemaSpecification>
        {
            ["email"] = Schema(new SchemaType((string?)null, "email"), SchemaMembers.None()),
        };
        var order = new OrderedDictionary<string, SchemaSpecification>
        {
            ["customer"] = Schema(null, new SchemaMembers(new Properties(customer, []), null)),
        };
        var body = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("{\"customer\":\"C-1\",\"note\":true}"), EnumeratedValues.None()),
            new SchemaStructure(new SchemaType((string?)null, null), new SchemaMembers(new Properties(order, []), null)));
        var operation = Operation(CreateOrder, new RequestSpecification(ParameterSpecifications.None(), body), Response("400"));

        Assert.Equal(
            new ExampleValue("{\"customer\":{\"email\":\"claire.martin\"},\"note\":true}"),
            Errors(operation)[0].Request().Body);
    }

    [Fact]
    public void EscapesTheFieldNamesItWrites()
    {
        var order = new OrderedDictionary<string, SchemaSpecification>
        {
            ["we\"ird\\"] = Schema(SchemaType.Of("boolean"), SchemaMembers.None()),
        };
        var body = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("{\"we\\\"ird\\\\\":true}"), EnumeratedValues.None()),
            new SchemaStructure(new SchemaType((string?)null, null), new SchemaMembers(new Properties(order, []), null)));
        var operation = Operation(CreateOrder, new RequestSpecification(ParameterSpecifications.None(), body), Response("400"));

        var negative = Errors(operation)[0];

        Assert.Equal("negative-type-we\"ird\\", negative.Name());
        Assert.Equal(new ExampleValue("{\"we\\\"ird\\\\\":\"not-a-boolean\"}"), negative.Request().Body);
    }

    public static TheoryData<SchemaSpecification, string[]> Constraints() => new()
    {
        { Schema(new SchemaType("string", null), SchemaMembers.None()), ["12345"] },
        { Schema(new SchemaType("integer", "int32"), SchemaMembers.None()), ["\"not-an-integer\""] },
        { Schema(new SchemaType("number", "double"), SchemaMembers.None()), ["\"not-a-number\""] },
        { Schema(new SchemaType("unknown", null), SchemaMembers.None()), [] },
        { Schema(new SchemaType((string?)null, "date"), SchemaMembers.None()), ["\"not-a-date\""] },
        { Schema(new SchemaType((string?)null, "date-time"), SchemaMembers.None()), ["\"not-a-date-time\""] },
        { Schema(new SchemaType((string?)null, "uuid"), SchemaMembers.None()), ["\"not-a-uuid\""] },
        { Schema(new SchemaType((string?)null, "uri"), SchemaMembers.None()), ["\"not a uri\""] },
        { Schema(new SchemaType((string?)null, "ipv4"), SchemaMembers.None()), ["\"256.0.0.1\""] },
        { Schema(new SchemaType((string?)null, "ipv6"), SchemaMembers.None()), ["\"not-an-ipv6\""] },
        { Schema(new SchemaType((string?)null, "password"), SchemaMembers.None()), [] },
        { Patterned(new SchemaType((string?)null, null), "^[A-Z]+$"), ["\"!\""] },
        { Patterned(new SchemaType((string?)null, null), "!"), ["\"0\""] },
        { Patterned(new SchemaType((string?)null, null), "[!0]"), ["\"a\""] },
        { Patterned(new SchemaType((string?)null, null), "[!0a]"), ["\"\""] },
        { Patterned(new SchemaType((string?)null, null), ".*"), [] },
        { Patterned(new SchemaType((string?)null, null), "[unclosed"), [] },
    };

    [Theory]
    [MemberData(nameof(Constraints))]
    public void ViolatesEachConstraintWithAValueOfItsOwn(SchemaSpecification field, string[] violatingValues)
    {
        var operation = Operation(CreateOrder, new RequestSpecification(ParameterSpecifications.None(), field), Response("400"));

        var values = Errors(operation)
            .Where(example => example.Technique() == Technique.ConstraintNegative)
            .Select(example => example.Request().Body!.Json).ToList();

        Assert.Equal(violatingValues, values);
    }

    [Fact]
    public void TracesTheValuesOfAnErrorExampleButTheFieldItViolates()
    {
        var customer = new OrderedDictionary<string, SchemaSpecification>
        {
            ["email"] = Schema(new SchemaType("string", "email"), SchemaMembers.None()),
        };
        var order = new OrderedDictionary<string, SchemaSpecification>
        {
            ["customer"] = Schema(SchemaType.Of("object"), new SchemaMembers(new Properties(customer, []), null)),
            ["customerEmail"] = Schema(new SchemaType("string", "email"), SchemaMembers.None()),
            ["lines"] = Schema(SchemaType.Of("array"),
                new SchemaMembers(Properties.None(), Schema(new SchemaType("string", "uuid"), SchemaMembers.None()))),
        };
        var body = Schema(SchemaType.Of("object"), new SchemaMembers(new Properties(order), null));
        var operation = Operation(CreateOrder, new RequestSpecification(ParameterSpecifications.None(), body),
            Response("201"), Response("400"));

        var traced = new Dictionary<string, List<string>>();
        foreach (var example in Errors(operation))
        {
            traced[example.Name()] = [.. example.Values().Values.Select(trace => trace.Path.Text).Where(path => path.StartsWith("request.", StringComparison.Ordinal))];
        }

        Assert.Equal(["request.body.customerEmail", "request.body.lines[0]"], traced["negative-type-customer"]);
        Assert.Equal(["request.body.customerEmail", "request.body.lines[0]"], traced["negative-format-customer.email"]);
        Assert.Equal(["request.body.customer.email", "request.body.lines[0]"], traced["negative-format-customerEmail"]);
        Assert.Equal(["request.body.customer.email", "request.body.customerEmail"], traced["negative-type-lines"]);
        Assert.Empty(traced["negative-type"]);
    }

    [Fact]
    public void ReportsTheOperationsThatDeclareNoErrorResponse()
    {
        var deletePayment = new OperationKey("DELETE /payments/{paymentId}");
        var contract = Contract(Operation(ReadPastry, PastryName, Response("200"), Response("404")),
            Operation(deletePayment, NoRequest, Response("204"), Response("default")));

        var design = ExampleDesigner.Standard().Design(contract, Resolution);

        Assert.Equal([new DesignNotice(deletePayment, DesignNoticeReason.NoDeclaredErrorResponse)], design.Notices());
        Assert.Equal("NoDeclaredErrorResponse", DesignNoticeReason.NoDeclaredErrorResponse.Text());
        Assert.Equal(
            [
                "GET /pastry/{name} nominal nominal", "GET /pastry/{name} declared-error-404 declared-error",
                "DELETE /payments/{paymentId} nominal nominal",
            ],
            design.Examples.Stream()
                .Select(example => example.Operation().Value + " " + example.Name() + " " + example.Technique().Text).ToList());
    }

    private static List<Example> Errors(ContractOperation operation) =>
        [.. Design(new DeclaredErrorDesigner(), operation).Examples.Stream()];

    private static ExampleDesign Design<T>(T technique, ContractOperation operation)
        where T : IExampleTechnique =>
        technique.Design(operation, Resolution);

    private static List<string> Parameters(ExampleRequest request)
    {
        var values = new List<string>();
        request.Parameters.ForEach((name, value) => values.Add(name + "=" + value.Json));
        return values;
    }

    private static RestContract Contract(params ContractOperation[] operations) =>
        new(ApiIdentity.Of("API Pastry", "2.0"), new ContractPaths(new ContractOperations(operations)));

    private static ContractOperation Operation(OperationKey key, RequestSpecification request, params ResponseSpecification[] responses) =>
        new(key, new OperationSpecification(request, new ResponseSpecifications(responses)));

    private static ResponseSpecification Response(string status) => ContentResponse.Of(status, null);

    private static DeclaredExamples Declared(string example) =>
        new(new Dictionary<string, ExampleValue> { ["example"] = new ExampleValue(example) });

    private static SchemaSpecification Leaf(string? type, string? example) =>
        new(new DeclaredValues(example is null ? null : new ExampleValue(example), EnumeratedValues.None()),
            new SchemaStructure(new SchemaType(type, null), SchemaMembers.None()));

    private static SchemaSpecification Patterned(SchemaType type, string pattern) =>
        new(DeclaredValues.None(), new SchemaStructure(type, SchemaMembers.None()), SchemaConstraints.OfPattern(pattern));

    private static SchemaSpecification Schema(SchemaType? type, SchemaMembers members) =>
        new(DeclaredValues.None(), new SchemaStructure(type ?? new SchemaType((string?)null, null), members));
}
