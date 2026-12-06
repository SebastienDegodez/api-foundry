using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Which fields of a class of observed calls become Microcks expressions (E2.14) and which masked values are replaced or
/// noted to complete (E2.15). The acceptance scenarios decide the rule on a <c>createdAt</c>, a <c>requestId</c>, an
/// email, an IBAN and a name; this sweep covers the forms, the bounds on untrusted values, the fields that keep what was
/// observed, an echo of the request at any name and depth, an observed template and a team space without seed. Port of
/// UnstableAndMaskedFieldsTest.java.
/// </summary>
public sealed class UnstableAndMaskedFieldsTests
{
    private const string Uuid1 = "3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23";
    private const string Uuid2 = "8ab99dbf-c8d8-4ff0-aa9e-18b0259449b7";

    private static readonly MediaType Json = new("application/json");
    private static readonly RestContract Payments = PaymentsContract();
    private static readonly ValueResolution Resolution =
        ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.Of("fr"), new SeededDrawSource());

    public static TheoryData<string, string, string, string> Stamps() => new()
    {
        { "the same date and time on every call: kept", "2026-12-04T09:30:00Z", "2026-12-04T09:30:00Z", "\"2026-12-04T09:30:00Z\"" },
        { "two dates and times: now", "2026-12-04T09:30:00Z", "2026-12-04T09:30:01.250+01:00", "\"{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}\"" },
        { "two dates: now as a date", "2026-12-04", "2026-12-05", "\"{{ now(yyyy-MM-dd) }}\"" },
        { "two UUIDs: uuid", Uuid1, Uuid2, "\"{{ uuid() }}\"" },
        { "two nonces: a random string of the first one's length", "kDJV4s1VsqNfR7YKvn5e1rko", "dE29vaAx5sQWXHLbsgipKn44", "\"{{ randomString(24) }}\"" },
        { "two free texts: the first kept", "Millefeuille", "Eclair", "\"Millefeuille\"" },
        { "a date and time, then a UUID: the first kept", "2026-12-04T09:30:00Z", Uuid1, "\"2026-12-04T09:30:00Z\"" },
        { "texts of 15 characters are no nonce", "kDJV4s1VsqNfR7Y", "dE29vaAx5sQWXHL", "\"kDJV4s1VsqNfR7Y\"" },
        { "texts without digit are no nonce", "abcdefghijklmnopq", "bcdefghijklmnopqr", "\"abcdefghijklmnopq\"" },
        { "texts without letter are no nonce", "12345678901234567", "23456789012345678", "\"12345678901234567\"" },
        { "texts with a space are no nonce", "kDJV4s1Vsq NfR7Y", "dE29vaAx5s QWXHL", "\"kDJV4s1Vsq NfR7Y\"" },
        { "texts past 128 characters have no form", Repeat("a1", 65), Repeat("b2", 65), "\"" + Repeat("a1", 65) + "\"" },
        { "dates that do not exist are no date", "2026-13-45", "2026-14-46", "\"2026-13-45\"" },
        { "a T elsewhere is no date and time", "2026-12-0T409:30:00Z", "2026-12-0T509:30:00Z", "\"2026-12-0T409:30:00Z\"" },
        { "a UUID, then one with a letter beyond f: two forms, the first kept", Uuid1, Uuid2.Replace('a', 'g'), "\"" + Uuid1 + "\"" },
        {
            "a UUID, then one without its dashes in place: two forms, the first kept", Uuid1,
            Uuid2.Replace("-", "", StringComparison.Ordinal) + "abcd", "\"" + Uuid1 + "\""
        },
    };

    [Theory]
    [MemberData(nameof(Stamps))]
    public void AResponseFieldThatChangesWithinOneFormBecomesItsMicrocksExpression(string rule, string first, string second, string expected)
    {
        var candidate = Candidate(Read("P-1", "{\"stamp\":\"" + first + "\"}"), Read("P-1", "{\"stamp\":\"" + second + "\"}"));

        Assert.True(new ExampleValue(expected) == Member(ResponseBody(candidate), "stamp"), rule);
    }

    [Fact]
    public void AnExpressionIsTracedToMicrocksAndNumbersNeverBecomeOne()
    {
        var candidate = Candidate(
            Read("P-1", "{\"stamp\":\"" + Uuid1 + "\",\"amount\":1}"), Read("P-1", "{\"stamp\":\"" + Uuid2 + "\",\"amount\":2}"));

        Assert.Equal(
            [
                new ValueTrace(new ValuePath("response.body.stamp"), new ExampleValue("\"{{ uuid() }}\""), ValueOrigin.MicrocksExpression()),
                new ValueTrace(new ValuePath("request.parameters.id"), new ExampleValue("\"P-1\""), ValueOrigin.Observed()),
                new ValueTrace(new ValuePath("response.body.amount"), new ExampleValue("1"), ValueOrigin.Observed()),
            ],
            candidate.Values().Values);
        Assert.Equal(new ExampleValue("1"), Member(ResponseBody(candidate), "amount"));
    }

    [Fact]
    public void AFieldThatChangedOnceStaysUnstableAndOneThatTookTwoFormsStaysAsObserved()
    {
        var candidate = Candidate(
            Read("P-1", "{\"stamp\":\"" + Uuid1 + "\",\"note\":\"" + Uuid1 + "\"}"),
            Read("P-1", "{\"stamp\":\"" + Uuid2 + "\",\"note\":\"" + Uuid2 + "\"}"),
            Read("P-1", "{\"stamp\":\"" + Uuid1 + "\",\"note\":\"free text\"}"),
            Read("P-1", "{\"stamp\":\"" + Uuid2 + "\",\"note\":\"" + Uuid1 + "\"}"));

        Assert.Equal(new ExampleValue("\"{{ uuid() }}\""), Member(ResponseBody(candidate), "stamp"));
        Assert.Equal(new ExampleValue("\"" + Uuid1 + "\""), Member(ResponseBody(candidate), "note"));
    }

    [Fact]
    public void AResponseFieldRepeatingThePathParameterItWasAskedForKeepsItsValue()
    {
        var candidate = Candidate(Read(Uuid1, "{\"id\":\"" + Uuid1 + "\"}"), Read(Uuid2, "{\"id\":\"" + Uuid2 + "\"}"));

        Assert.Equal(new ExampleValue("\"" + Uuid1 + "\""), Member(ResponseBody(candidate), "id"));
    }

    [Fact]
    public void AResponseFieldRepeatingAPathParameterOfAnotherNameKeepsItsValue()
    {
        var candidate = Candidate(Order(Uuid1, "{\"id\":\"" + Uuid1 + "\"}"), Order(Uuid2, "{\"id\":\"" + Uuid2 + "\"}"));

        Assert.Equal(new ExampleValue("\"" + Uuid1 + "\""), Member(ResponseBody(candidate), "id"));
        Assert.Equal(["request.parameters.orderId traffic", "response.body.id traffic"], Origins(candidate));
    }

    [Fact]
    public void ANestedResponseFieldRepeatingThePathParameterKeepsItsValue()
    {
        var candidate = Candidate(
            Read(Uuid1, "{\"payment\":{\"id\":\"" + Uuid1 + "\"}}"), Read(Uuid2, "{\"payment\":{\"id\":\"" + Uuid2 + "\"}}"));

        Assert.Equal("{\"payment\":{\"id\":\"" + Uuid1 + "\"}}", ResponseBody(candidate).Json.Replace(" ", "", StringComparison.Ordinal));
        Assert.Equal(["request.parameters.id traffic", "response.body.payment.id traffic"], Origins(candidate));
    }

    [Fact]
    public void AnObservedTextHoldingATemplateIsKeptAndNotedSoThatNoOneTakesItForAnExpression()
    {
        var candidate = Candidate(Read("P-1", "{\"note\":\"Hello {{ request.body }}\"}"));

        Assert.Equal(new ExampleValue("\"Hello {{ request.body }}\""), Member(ResponseBody(candidate), "note"));
        Assert.Equal([new ValueNote(new ValuePath("response.body.note"), "ObservedTemplate")], candidate.Values().Notes);
        Assert.Empty(Candidate(Read("P-1", "{\"note\":\"Hello { request.body }\"}")).Values().Notes);
    }

    [Theory]
    [InlineData("code")]
    [InlineData("digest")]
    [InlineData("ref")]
    [InlineData("slot")]
    public void ANonceStaysAsObservedWhenItsSchemaDeclaresAPatternAFormatAnEnumerationOrALengthItMayMiss(string field)
    {
        var candidate = Candidate(
            Read("P-1", "{\"" + field + "\":\"kDJV4s1VsqNfR7YKvn5e1rko\"}"), Read("P-1", "{\"" + field + "\":\"dE29vaAx5sQWXHLbsgipKn44\"}"));

        Assert.Equal(new ExampleValue("\"kDJV4s1VsqNfR7YKvn5e1rko\""), Member(ResponseBody(candidate), field));
    }

    [Fact]
    public void ANonceWithinItsDeclaredLengthsBecomesARandomString()
    {
        var candidate = Candidate(
            Read("P-1", "{\"label\":\"kDJV4s1VsqNfR7YKvn5e1rko\"}"), Read("P-1", "{\"label\":\"dE29vaAx5sQWXHLbsgipKn44\"}"));

        Assert.Equal(new ExampleValue("\"{{ randomString(24) }}\""), Member(ResponseBody(candidate), "label"));
    }

    [Fact]
    public void ARequestFieldThatChangesAtEveryCallKeepsItsValueAndAResponseFieldRepeatingItToo()
    {
        var candidate = Candidate(
            Pay("{\"nonce\":\"" + Uuid1 + "\",\"email\":\"lea@example.com\"}", "{\"nonce\":\"" + Uuid1 + "\"}"),
            Pay("{\"nonce\":\"" + Uuid2 + "\",\"email\":\"lea@example.com\"}", "{\"nonce\":\"" + Uuid2 + "\"}"));

        Assert.Equal(new ExampleValue("\"" + Uuid1 + "\""), Member(RequestBody(candidate), "nonce"));
        Assert.Equal(new ExampleValue("\"" + Uuid1 + "\""), Member(ResponseBody(candidate), "nonce"));
        Assert.Equal(["request.body.email traffic", "request.body.nonce traffic", "response.body.nonce traffic"], Origins(candidate));
    }

    [Theory]
    [InlineData("***")]
    [InlineData("****************")]
    [InlineData("XXXX")]
    [InlineData("xxxx")]
    [InlineData("###")]
    [InlineData("•••")]
    [InlineData("*x#")]
    [InlineData("REDACTED")]
    [InlineData("redacted")]
    [InlineData("[REDACTED]")]
    [InlineData("<masked>")]
    [InlineData("(hidden)")]
    [InlineData("{removed}")]
    [InlineData("Filtered")]
    public void AValueMadeOfMaskCharactersOrARedactionWordIsMasked(string text)
    {
        Assert.True(MaskedText.Masks(ExampleValue.OfText(text)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("**")]
    [InlineData("Léa")]
    [InlineData("x")]
    [InlineData("XXX")]
    [InlineData("xxx")]
    [InlineData("redacted-value")]
    [InlineData("**a")]
    public void AnyOtherValueIsNotMasked(string text)
    {
        Assert.False(MaskedText.Masks(ExampleValue.OfText(text)));
    }

    [Fact]
    public void OnlyAJsonStringOfAtMost64CharactersIsLookedAt()
    {
        Assert.True(MaskedText.Masks(ExampleValue.OfText(new string('*', 64))));
        Assert.False(MaskedText.Masks(ExampleValue.OfText(new string('*', 65))));
        Assert.False(MaskedText.Masks(new ExampleValue("1")));
    }

    [Fact]
    public void AMaskedBodyFieldTakesTheValueTheResolutionGivesItOrIsNotedToComplete()
    {
        var candidate = Unmasked(Pay("{\"email\":\"***\",\"name\":\"***\",\"quantity\":\"***\"}", "{\"nonce\":\"REDACTED\"}"));

        var email = (Member(RequestBody(candidate), "email") ?? throw new InvalidOperationException("no email")).Text();
        Assert.True(email.EndsWith("@example.com", StringComparison.Ordinal), email);
        Assert.Equal(new ExampleValue("\"***\""), Member(RequestBody(candidate), "name"));
        Assert.True((Member(RequestBody(candidate), "quantity") ?? throw new InvalidOperationException("no quantity")).IsNumber());
        Assert.Equal(
            ["request.body.email generators.format v1", "request.body.quantity generators.format v1", "request.body.name traffic masked", "response.body.nonce traffic masked"],
            Origins(candidate));
        Assert.Equal(
            [new ValueNote(new ValuePath("request.body.name"), "MaskedValueToComplete"), new ValueNote(new ValuePath("response.body.nonce"), "MaskedValueToComplete")],
            candidate.Values().Notes);
    }

    [Fact]
    public void AMaskedValueTheResponseSendsBackTakesTheValueTheRequestTook()
    {
        var candidate = Unmasked(Pay("{\"email\":\"***\",\"name\":\"Léa\",\"quantity\":1}", "{\"email\":\"***\"}"));

        var sent = Member(RequestBody(candidate), "email") ?? throw new InvalidOperationException("no email");
        Assert.True(sent.Text().EndsWith("@example.com", StringComparison.Ordinal), sent.Json);
        Assert.Equal(sent, Member(ResponseBody(candidate), "email"));
    }

    [Fact]
    public void EveryResponseMemberHoldingATemplateIsNotedDeclaredOrNot()
    {
        var candidate = Candidate(Read(
            "P-1", "{\"note\":\"{{ a }}\",\"extra\":\"{{ request.body }}\",\"meta\":{\"x\":\"{{ y }}\",\"n\":1},\"plain\":\"ok\"}"));

        Assert.Equal(
            ["response.body.note", "response.body.extra", "response.body.meta.x"],
            candidate.Values().Notes.Where(note => note.Reason == "ObservedTemplate").Select(note => note.Path.Text));
    }

    [Fact]
    public void AMaskedValueIsResolvedWhenOnlyOneClassAmongOthersHoldsOne()
    {
        var cases = new ObservedCalls([Read("P-1", "{\"note\":\"ok\"}"), Pay("{\"email\":\"***\",\"name\":\"Léa\",\"quantity\":1}", "{}")]).CasesFor(Payments);

        var paid = cases.Unmasked(Resolution).Candidates().Stream().Single(candidate => candidate.Request().Body is not null);

        var email = (Member(RequestBody(paid), "email") ?? throw new InvalidOperationException("no email")).Text();
        Assert.True(email.EndsWith("@example.com", StringComparison.Ordinal), email);
    }

    [Fact]
    public void WithoutResolutionEveryMaskedBodyFieldIsKeptAndNotedToComplete()
    {
        var cases = new ObservedCalls([Pay("{\"email\":\"***\",\"name\":\"Léa\",\"quantity\":1}", "{}")]).CasesFor(Payments);

        var candidate = cases.Unmasked(null).Candidates().Stream().First();

        Assert.True(cases.HoldsMaskedValue());
        Assert.Equal(new ExampleValue("\"***\""), Member(RequestBody(candidate), "email"));
        Assert.Equal([new ValueNote(new ValuePath("request.body.email"), "MaskedValueToComplete")], candidate.Values().Notes);
    }

    [Fact]
    public void AValueItsSchemaEnumeratesIsNotMasked()
    {
        var cases = new ObservedCalls([Pay("{\"grade\":\"***\"}", "{}")]).CasesFor(Payments);

        Assert.False(cases.HoldsMaskedValue());
    }

    [Fact]
    public void AMaskedParameterKeepsItsValueAndAsksNoResolution()
    {
        var cases = new ObservedCalls([Read("P-1", "token=***", "{\"stamp\":\"" + Uuid1 + "\"}")]).CasesFor(Payments);

        Assert.False(cases.HoldsMaskedValue());
        Assert.Same(cases, cases.Unmasked(Resolution));
        var parameters = new Dictionary<string, ExampleValue>();
        cases.Candidates().Stream().First().Request().Parameters.ForEach((name, value) => parameters[name] = value);
        Assert.Equal(new ExampleValue("\"***\""), parameters["token"]);
        Assert.Contains("request.parameters.token traffic masked", Origins(cases.Candidates().Stream().First()));
    }

    [Fact]
    public void AMaskedPathParameterIsTracedMaskedNotAsTraffic()
    {
        var candidate = Candidate(Read("***", "{\"stamp\":\"" + Uuid1 + "\"}"));

        Assert.Contains("request.parameters.id traffic masked", Origins(candidate));
    }

    [Fact]
    public void TheSameTrafficAndSeedGiveTheSameSyntheticValues()
    {
        var call = Pay("{\"email\":\"***\",\"name\":\"Léa\",\"quantity\":1}", "{}");

        Assert.Equal(Unmasked(call).Request().Body, Unmasked(call).Request().Body);
    }

    private static string Repeat(string text, int times) => string.Concat(Enumerable.Repeat(text, times));

    private static Example Candidate(params ObservedCall[] calls) => new ObservedCalls(calls).CasesFor(Payments).Candidates().Stream().First();

    private static Example Unmasked(ObservedCall call) =>
        new ObservedCalls([call]).CasesFor(Payments).Unmasked(Resolution).Candidates().Stream().First();

    private static ExampleValue ResponseBody(Example candidate) =>
        candidate.Response().Payload?.Body ?? throw new InvalidOperationException("no response body");

    private static ExampleValue RequestBody(Example candidate) => candidate.Request().Body ?? throw new InvalidOperationException("no request body");

    private static ExampleValue? Member(ExampleValue body, string name) =>
        JsonMembers.Of(body.Json).Member(name) is { } member ? new ExampleValue(member) : null;

    private static ObservedCall Read(string id, string body) => Read(id, "", body);

    private static ObservedCall Read(string id, string query, string body) =>
        new(new ObservedRequest(new CallTarget("GET", "/payments/" + id), new ObservedInput(query, null)), new ObservedResponse("200", new ObservedBody(body, Json)));

    private static ObservedCall Order(string id, string body) =>
        new(new ObservedRequest(new CallTarget("GET", "/orders/" + id), new ObservedInput("", null)), new ObservedResponse("200", new ObservedBody(body, Json)));

    private static ObservedCall Pay(string request, string response) =>
        new(
            new ObservedRequest(new CallTarget("POST", "/payments"), new ObservedInput("", new ObservedBody(request, Json))),
            new ObservedResponse("201", new ObservedBody(response, Json)));

    /// <summary>
    /// Reading a payment answers free text fields, whatever form traffic gives them, and an amount; it takes a token in its
    /// query. Paying sends an email, a name, a nonce and a quantity from 1 to 10, and answers the nonce.
    /// </summary>
    private static RestContract PaymentsContract()
    {
        var text = Scalar(SchemaType.Of("string"), NumericRange.None());
        var payment = new OrderedDictionary<string, SchemaSpecification>
        {
            ["id"] = text,
            ["stamp"] = text,
            ["note"] = text,
            ["amount"] = Scalar(SchemaType.Of("number"), NumericRange.None()),
            ["code"] = Constrained(SchemaType.Of("string"), DeclaredValues.None(), new SchemaConstraints(NumericRange.None(), LengthRange.None(), "^[A-Za-z0-9]{24}$")),
            ["digest"] = Scalar(new SchemaType("string", "byte"), NumericRange.None()),
            ["ref"] = Constrained(SchemaType.Of("string"), DeclaredValues.None(), new SchemaConstraints(NumericRange.None(), new LengthRange(null, 20), null)),
            ["slot"] = Constrained(
                SchemaType.Of("string"),
                new DeclaredValues(null, new EnumeratedValues([ExampleValue.OfText("kDJV4s1VsqNfR7YKvn5e1rko"), ExampleValue.OfText("dE29vaAx5sQWXHLbsgipKn44")])),
                SchemaConstraints.None()),
            ["label"] = Constrained(SchemaType.Of("string"), DeclaredValues.None(), new SchemaConstraints(NumericRange.None(), new LengthRange(8, 64), null)),
            ["payment"] = Object(new OrderedDictionary<string, SchemaSpecification> { ["id"] = text }),
        };
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["id"] = text, ["token"] = text };
        var order = new OrderedDictionary<string, SchemaSpecification>
        {
            ["email"] = Scalar(new SchemaType("string", "email"), NumericRange.None()),
            ["name"] = text,
            ["nonce"] = text,
            ["quantity"] = Scalar(SchemaType.Of("integer"), new NumericRange(new NumericBound(1m, false), new NumericBound(10m, false))),
        };
        var paid = new OrderedDictionary<string, SchemaSpecification>
        {
            ["nonce"] = text,
            ["email"] = Scalar(new SchemaType("string", "email"), NumericRange.None()),
        };
        order["grade"] = Constrained(
            SchemaType.Of("string"),
            new DeclaredValues(null, new EnumeratedValues([ExampleValue.OfText("***"), ExampleValue.OfText("A")])),
            SchemaConstraints.None());
        var readOrder = new ContractOperation(
            new OperationKey("GET /orders/{orderId}"),
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["orderId"] = text }), null),
                new ResponseSpecifications([JsonResponse("200", Object(new OrderedDictionary<string, SchemaSpecification> { ["id"] = text }))])));
        var read = new ContractOperation(
            new OperationKey("GET /payments/{id}"),
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters), null),
                new ResponseSpecifications([JsonResponse("200", Object(payment))])));
        var pay = new ContractOperation(
            new OperationKey("POST /payments"),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), Object(order)),
                new ResponseSpecifications([JsonResponse("201", Object(paid))])));
        return new RestContract(ApiIdentity.Of("Payments API", "1.0"), new ContractPaths(new ContractOperations([read, pay, readOrder]), new UnresolvedReferences([])));
    }

    private static ResponseSpecification JsonResponse(string status, SchemaSpecification schema) =>
        new(status, new DeclaredContent(Json, new BodySpecification(schema, DeclaredExamples.None())));

    private static SchemaSpecification Scalar(SchemaType type, NumericRange range) =>
        new(DeclaredValues.None(), new SchemaStructure(type, SchemaMembers.None()), new SchemaConstraints(range, (string?)null));

    private static SchemaSpecification Constrained(SchemaType type, DeclaredValues declared, SchemaConstraints constraints) =>
        new(declared, new SchemaStructure(type, SchemaMembers.None()), constraints);

    private static SchemaSpecification Object(OrderedDictionary<string, SchemaSpecification> properties) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties), null)));

    /// <summary>Each traced value of the candidate as its path and its origin.</summary>
    private static List<string> Origins(Example candidate) =>
        [.. candidate.Values().Values.Select(value => value.Path.Text + " " + value.Origin().Source)];
}
