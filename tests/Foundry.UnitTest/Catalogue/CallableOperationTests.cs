using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The request of an operation made from what a person types (FR-501, FR-502): where each argument goes, the value the kind
/// of the contract makes of it, and what is refused before anything is sent. The scenarios of operation-call.feature tell
/// the story of the two reference contracts; these cases are the shapes those contracts do not have.
/// </summary>
public sealed class CallableOperationTests
{
    private static readonly MockAddress Mock = MockAddress.Of(new Uri("https://microcks.acme.internal"), ApiIdentity.Of("acme-payments", "2.3.0"));

    [Fact]
    public void The_path_takes_the_values_in_order_each_escaped()
    {
        var call = Operation("GET /payments/{paymentId}/refunds/{refundId}").Called(Typed(["pay 1", "é"]));

        Assert.Equal("https://microcks.acme.internal/rest/acme-payments/2.3.0/payments/pay%201/refunds/%C3%A9", call.On(Mock).Address.AbsoluteUri);
        Assert.Null(call.Request.Body);
        Assert.Equal("GET", Operation("GET /payments").Method);
    }

    [Theory]
    [InlineData(CallArgumentFlaw.Missing, "<paymentId>, <refundId>")]
    [InlineData(CallArgumentFlaw.Missing, "<refundId>", "a")]
    [InlineData(CallArgumentFlaw.Missing, "<refundId>", "a", "")]
    [InlineData(CallArgumentFlaw.Unexpected, "c", "a", "b", "c", "d")]
    public void As_many_values_as_the_path_has_parameters_are_needed(CallArgumentFlaw flaw, string argument, params string[] values) =>
        AssertRefused(flaw, argument, string.Empty, () => Operation("GET /payments/{paymentId}/refunds/{refundId}").Called(Typed(values)));

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    public void A_value_that_leads_out_of_the_mock_is_no_call(string value)
    {
        var call = Operation("GET /payments/{paymentId}").Called(Typed([value]));

        Assert.Equal(CallArgumentFlaw.NotSendable, Assert.Throws<CallArgumentRefusedException>(() => call.On(Mock)).Flaw);
    }

    [Fact]
    public void The_query_the_headers_and_the_body_take_their_fields_in_the_order_of_the_contract()
    {
        var operation = Operation("POST /refunds",
            Field(CallPlace.Query, "tag", "array", items: "string"), Field(CallPlace.Header, "X-Trace"), Field(CallPlace.Header, "Accept"),
            Field(CallPlace.Body, "paid", "boolean"), Field(CallPlace.Body, "billing", "object"), Field(CallPlace.Body, "billing.city"), Field(CallPlace.Body, "billing.zip"));

        var call = operation.Called(Typed([], ("paid", "true"), ("billing.zip", "45000"), ("tag", "a&b"), ("billing.city", "Orléans"), ("X-Trace", "t1"), ("tag", "c")));

        Assert.Equal("https://microcks.acme.internal/rest/acme-payments/2.3.0/refunds?tag=a%26b&tag=c", call.On(Mock).Address.AbsoluteUri);
        Assert.Equal([new("X-Trace", "t1")], call.HeaderTexts());
        Assert.Equal(
            new CallObject([
                new("paid", new CallLiteral("true")),
                new("billing", new CallObject([new("city", new CallText("Orléans")), new("zip", new CallText("45000"))]))]),
            call.Request.Body);
    }

    [Theory]
    [InlineData("Accept")]
    [InlineData("content-type")]
    [InlineData("AUTHORIZATION")]
    public void A_header_the_client_writes_is_no_field_even_required(string header)
    {
        var operation = Operation("GET /refunds", Field(CallPlace.Header, header, required: true));

        Assert.Empty(operation.Called(Typed([])).HeaderTexts());
        AssertRefused(CallArgumentFlaw.Unknown, "--" + header, string.Empty, () => operation.Called(Typed([], (header, "x"))));
    }

    [Theory]
    [InlineData(CallPlace.Cookie, "session")]
    [InlineData(CallPlace.Header, "Host")]
    [InlineData(CallPlace.Header, "COOKIE")]
    [InlineData(CallPlace.Header, "Proxy-Authorization")]
    [InlineData(CallPlace.Header, "Cookie2")]
    [InlineData(CallPlace.Header, "Connection")]
    [InlineData(CallPlace.Header, "Keep-Alive")]
    [InlineData(CallPlace.Header, "Proxy-Connection")]
    [InlineData(CallPlace.Header, "TE")]
    [InlineData(CallPlace.Header, "Trailer")]
    [InlineData(CallPlace.Header, "Transfer-Encoding")]
    [InlineData(CallPlace.Header, "Upgrade")]
    [InlineData(CallPlace.Header, "Content-Length")]
    [InlineData(CallPlace.Header, "Expect")]
    public void A_cookie_or_a_header_of_the_connection_is_refused_when_required_or_given(CallPlace place, string name)
    {
        var optional = Operation("GET /refunds", Field(place, name));

        AssertRefused(CallArgumentFlaw.NeverSent, "--" + name, string.Empty, () => Operation("GET /refunds", Field(place, name, required: true)).Called(Typed([])));
        AssertRefused(CallArgumentFlaw.NeverSent, "--" + name, string.Empty, () => optional.Called(Typed([], (name, "x"))));
        Assert.Empty(optional.Called(Typed([])).HeaderTexts());
    }

    [Fact]
    public void A_name_a_cookie_shares_with_a_field_of_the_query_is_the_field_of_the_query()
    {
        var call = Operation("GET /refunds", Field(CallPlace.Cookie, "session"), Field(CallPlace.Query, "session")).Called(Typed([], ("session", "x")));

        Assert.EndsWith("/refunds?session=x", call.On(Mock).Address.AbsoluteUri, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("line\nbreak")]
    [InlineData("é")]
    public void A_header_carries_printable_ASCII_only(string value)
    {
        var call = Operation("GET /refunds", Field(CallPlace.Header, "X-Trace")).Called(Typed([], ("X-Trace", value)));

        AssertRefused(CallArgumentFlaw.NotSendable, "--X-Trace", string.Empty, () => call.HeaderTexts());
    }

    [Fact]
    public void A_header_carries_any_printable_ASCII_from_the_space_to_the_tilde()
    {
        var call = Operation("GET /refunds", Field(CallPlace.Header, "X-Trace")).Called(Typed([], ("X-Trace", "a b~")));

        Assert.Equal([new("X-Trace", "a b~")], call.HeaderTexts());
    }

    [Fact]
    public void A_member_an_optional_object_requires_is_asked_only_when_the_object_is_given()
    {
        var operation = Operation("POST /refunds",
            Field(CallPlace.Body, "billing", "object"), Field(CallPlace.Body, "billing.city", required: true), Field(CallPlace.Body, "billing.zip"), Field(CallPlace.Body, "billingNote"));

        Assert.Equal(new CallObject([]), operation.Called(Typed([])).Request.Body);
        Assert.Equal(new CallObject([new("billingNote", new CallText("urgent"))]), operation.Called(Typed([], ("billingNote", "urgent"))).Request.Body);
        AssertRefused(CallArgumentFlaw.Missing, "--billing.city", string.Empty, () => operation.Called(Typed([], ("billing.zip", "45000"))));
    }

    [Fact]
    public void Every_required_field_left_out_is_named_at_once_a_member_of_a_required_object_included()
    {
        var operation = Operation("POST /refunds",
            Field(CallPlace.Query, "page", required: true), Field(CallPlace.Body, "billing", "object", required: true), Field(CallPlace.Body, "billing.city", required: true));

        AssertRefused(CallArgumentFlaw.Missing, "--page, --billing.city", string.Empty, () => operation.Called(Typed([])));
    }

    [Theory]
    [InlineData("colour")]
    [InlineData("billing")]
    [InlineData("lines[].sku")]
    [InlineData("paymentId")]
    public void A_field_that_is_not_typed_itself_is_unknown(string name)
    {
        var operation = Operation("POST /refunds",
            Field(CallPlace.Path, "paymentId"), Field(CallPlace.Body, "billing", "object"), Field(CallPlace.Body, "billing.city"),
            Field(CallPlace.Body, "lines", "array", items: "object"), Field(CallPlace.Body, "lines[].sku", required: true));

        AssertRefused(CallArgumentFlaw.Unknown, "--" + name, string.Empty, () => operation.Called(Typed([], (name, "x"))));
    }

    [Theory]
    [InlineData("integer", "+5", "5")]
    [InlineData("integer", "-5", "-5")]
    [InlineData("number", "25.00", "25.00")]
    [InlineData("boolean", "false", "false")]
    [InlineData("object", "{\"a\":1}", "{\"a\":1}")]
    [InlineData("array", "[{\"a\":1}]", "[{\"a\":1}]")]
    public void The_kind_of_the_contract_makes_the_value(string kind, string text, string written) =>
        Assert.Equal(new CallObject([new("field", new CallLiteral(written))]), Operation("POST /x", Field(CallPlace.Body, "field", kind)).Called(Typed([], ("field", text))).Request.Body);

    [Theory]
    [InlineData("integer", "25.5")]
    [InlineData("integer", "1e3")]
    [InlineData("integer", " 1")]
    [InlineData("integer", "")]
    [InlineData("number", "1,5")]
    [InlineData("boolean", "True")]
    public void A_text_that_is_not_of_the_kind_is_refused_with_the_kind_expected(string kind, string text) =>
        AssertRefused(CallArgumentFlaw.NotOfKind, "--field", kind, () => Operation("POST /x", Field(CallPlace.Body, "field", kind)).Called(Typed([], ("field", text))));

    [Fact]
    public void An_array_of_plain_values_is_typed_once_per_item_each_of_the_kind_of_the_items()
    {
        var operation = Operation("POST /x", Field(CallPlace.Body, "ids", "array", items: "integer"));

        Assert.Equal(new CallObject([new("ids", new CallList([new CallLiteral("1"), new CallLiteral("2")]))]), operation.Called(Typed([], ("ids", "1"), ("ids", "2"))).Request.Body);
        AssertRefused(CallArgumentFlaw.NotOfKind, "--ids", "integer", () => operation.Called(Typed([], ("ids", "a"))));
    }

    [Fact]
    public void Any_other_field_takes_one_value() =>
        AssertRefused(CallArgumentFlaw.Repeated, "--a", string.Empty, () => Operation("POST /x", Field(CallPlace.Body, "a")).Called(Typed([], ("a", "1"), ("a", "2"))));

    [Fact]
    public void A_value_the_contract_does_not_list_is_refused_with_those_it_lists() =>
        AssertRefused(CallArgumentFlaw.NotListed, "--a", "EUR, GBP", () => Operation("POST /x", Field(CallPlace.Body, "a", admitted: new CallableValues(["EUR", "GBP"], new(null, null)))).Called(Typed([], ("a", "USD"))));

    [Theory]
    [InlineData("1", false, "0", CallArgumentFlaw.TooLow)]
    [InlineData("1", true, "1", CallArgumentFlaw.TooLow)]
    [InlineData("1", false, "-5", CallArgumentFlaw.TooLow)]
    [InlineData("1", false, "1", null)]
    [InlineData("1", true, "2", null)]
    [InlineData("99", false, "100", CallArgumentFlaw.TooHigh)]
    [InlineData("99", true, "99", CallArgumentFlaw.TooHigh)]
    [InlineData("99", false, "99", null)]
    [InlineData("99", true, "98", null)]
    [InlineData("none", true, "98", null)]
    public void The_bounds_are_those_of_the_contract(string bound, bool exclusive, string text, CallArgumentFlaw? flaw)
    {
        var given = new CallableBound(bound, exclusive);
        var range = bound == "1" ? new CallableRange(given, null) : new CallableRange(null, given);
        void Call() => Operation("POST /x", Field(CallPlace.Body, "a", "integer", admitted: new CallableValues([], range))).Called(Typed([], ("a", text)));

        if (flaw is { } expected)
        {
            AssertRefused(expected, "--a", bound, Call);
            return;
        }
        Call();
    }

    [Theory]
    [InlineData("https://microcks.acme.internal/rest/a/1/", "https://microcks.acme.internal/rest/a/1")]
    [InlineData("http://localhost:8585/rest/a/1", "http://localhost:8585/rest/a/1")]
    [InlineData("ftp://microcks/rest/a/1", null)]
    [InlineData("https://karim@microcks/rest/a/1", null)]
    [InlineData("https://microcks/rest/a/1?x=1", null)]
    [InlineData("https://microcks/rest/a/1#x", null)]
    [InlineData("https://microcks/rest/a/1?x#x", null)]
    [InlineData("/rest/a/1", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void The_mock_is_the_plain_address_the_catalogue_serves(string? served, string? mock) => Assert.Equal(mock, MockAddress.Served(served)?.Value);

    private static CallableOperation Operation(string key, params CallableField[] fields) =>
        new(new OperationName(new OperationKey(key), new OperationId("operation.id")), new CallableContract(new CallableFields(fields), new DeclaredStatuses([])));

    private static CallableField Field(CallPlace place, string name, string kind = "string", bool required = false, string? items = null, CallableValues? admitted = null) =>
        new(new CallableSpot(place, name), new CallableRule(required, new CallableType(new CallableKind(kind, items), admitted ?? new CallableValues([], new CallableRange(null, null)))));

    private static CallArguments Typed(string[] values, params (string Name, string Value)[] options) =>
        new([.. values], [.. options.Select(option => new CallOption(option.Name, option.Value))]);

    private static void AssertRefused(CallArgumentFlaw flaw, string argument, string expected, Action call)
    {
        var refused = Assert.Throws<CallArgumentRefusedException>(call);
        Assert.Equal((flaw, argument, expected), (refused.Flaw, refused.Argument, refused.Expected));
    }
}
