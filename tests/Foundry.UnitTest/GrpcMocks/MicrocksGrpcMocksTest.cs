using System.Text.Json.Nodes;
using Acme.Lab.V1;
using Foundry.Application.Design.Published;
using Foundry.Infrastructure.Microcks;
using Foundry.Toolkit.JsonTrees;
using Foundry.UnitTest.GrpcMethods;

namespace Foundry.UnitTest.GrpcMocks;

/// <summary>
/// What Foundry reads of the examples of a gRPC service in the answer of Microcks. What the mock answers to each message is proven against a real
/// one by GrpcMocksInMicrocksTest, on the examples of the same contract; here, each rule alone, and what its importers write less often.
/// </summary>
public sealed class MicrocksGrpcMocksTest
{
    private const string Service = "acme.lab.v1.LabService";
    private const string Named = """{"name":"x"}""";
    private const string Untold = nameof(GrpcMockAnswer.Untold);
    private const string Unsent = nameof(GrpcMockAnswer.Unsent);
    private const string Failed = nameof(GrpcMockAnswer.Failed);
    private const string Itself = nameof(GrpcMockAnswer.Itself);

    private static readonly string Contract = ProtoFiles.InBase64(ProtoFiles.Compiled(LabReflection.Descriptor));

    [Fact]
    public void Each_method_has_its_mock_even_without_example_and_one_without_name_has_none()
    {
        var mocks = MicrocksGrpcMocks.Of(JsonTree.Read("""
            {"service":{"type":"GRPC","operations":[{"name":"One","dispatcher":"QUERY_ARGS","dispatcherRules":"id && page"},{"name":"Nested"},{"dispatcher":"SCRIPT"}]},"messagesMap":{"One":[]}}
            """), Service, Contract);

        Assert.Equal([("One", 0), ("Nested", 0)], mocks.Select(mock => (mock.Method, mock.Examples.Count)));
    }

    [Fact]
    public void An_example_without_name_is_left_out_and_one_named_by_its_request_alone_is_kept()
    {
        var mock = Assert.Single(MicrocksGrpcMocks.Of(JsonTree.Read("""
            {"service":{"operations":[{"name":"Nested"}]},"messagesMap":{"Nested":[{"request":{"content":"{}"},"response":{}},{"request":{"name":"seul"},"response":{"content":"{}"}}]}}
            """), Service, Contract));

        Assert.Equal(("seul", "{}", "{}", GrpcMockAnswer.Itself), (Assert.Single(mock.Examples).Name, mock.Examples[0].Request, mock.Examples[0].Response, mock.Examples[0].Answer));
    }

    [Theory]
    [InlineData("QUERY_ARGS", "id && page", GrpcMockChoice.Fields, "id,page")]
    [InlineData("QUERY_ARGS", "id&&page", GrpcMockChoice.Fields, "id,page")]
    [InlineData("QUERY_ARGS", "page", GrpcMockChoice.Fields, "page")]
    [InlineData("QUERY_ARGS", "gone", GrpcMockChoice.Same, "")]
    [InlineData("QUERY_ARGS", "id, page", GrpcMockChoice.Untold, "")]
    [InlineData("QUERY_ARGS", "id &&", GrpcMockChoice.Untold, "")]
    [InlineData("QUERY_ARGS", null, GrpcMockChoice.Untold, "")]
    [InlineData("SCRIPT", "id", GrpcMockChoice.Untold, "")]
    [InlineData("FALLBACK", null, GrpcMockChoice.Untold, "")]
    [InlineData("", null, GrpcMockChoice.Same, "")]
    [InlineData(null, null, GrpcMockChoice.Same, "")]
    public void How_the_mock_chooses_is_told_by_its_dispatcher_alone(string? dispatcher, string? rules, GrpcMockChoice choice, string compared)
    {
        var mock = Mock("One", dispatcher, rules, Contract, Held("a", """{"id":"1"}""", Named, criteria: "?id=1"));

        Assert.Equal((choice, compared), (mock.Choice, string.Join(',', mock.Compared)));
        Assert.Equal(choice == GrpcMockChoice.Untold ? Untold : Itself, mock.Examples[0].Answer.ToString());
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("0", null)]
    [InlineData(" 0 ", null)]
    [InlineData("200", null)]
    [InlineData("404", null)]
    [InlineData("599", null)]
    [InlineData("1", "CANCELLED")]
    [InlineData("5", "NOT_FOUND")]
    [InlineData("16", "UNAUTHENTICATED")]
    [InlineData("17", "UNKNOWN")]
    [InlineData("199", "UNKNOWN")]
    [InlineData("600", "UNKNOWN")]
    [InlineData("-1", "UNKNOWN")]
    [InlineData("NOT_FOUND", "UNKNOWN")]
    public void A_status_is_the_error_it_names_unless_it_is_one_of_HTTP(string? status, string? error)
    {
        var example = Assert.Single(Mock("One", null, null, Contract, Held("a", "{}", Named, status)).Examples);

        Assert.Equal((error, GrpcMockAnswer.Itself), (example.Error, example.Answer));
    }

    [Theory]
    [InlineData("perdu", "5", Itself)]
    [InlineData("", "5", Itself)]
    [InlineData("{{ uuid() }}", "5", Untold)]
    [InlineData("""{"name":"{{ uuid() }}"}""", null, Untold)]
    [InlineData("perdu", null, Failed)]
    [InlineData("", null, Failed)]
    [InlineData("""{"nom":"x"}""", null, Failed)]
    [InlineData("""{name: 'x'}""", null, Untold)]
    [InlineData("""{"name":5}""", null, Itself)]
    [InlineData("""{"name":"\ud800"}""", null, Untold)]
    [InlineData("""{"\ud800":"x"}""", null, Untold)]
    [InlineData("""{"name":"x","name":"y"}""", null, Untold)]
    [InlineData("""{"name":null,"more":null}""", null, Itself)]
    [InlineData("""{"more":[null]}""", null, Failed)]
    [InlineData("""{"more":{"name":"x"}}""", null, Failed)]
    [InlineData("""{"more":["x"]}""", null, Failed)]
    [InlineData("""{"more":[{"more":[{"nom":"x"}]}]}""", null, Failed)]
    [InlineData("""{"kind":"KIND_B"}""", null, Itself)]
    [InlineData("""{"kind":2}""", null, Itself)]
    [InlineData("""{"kind":9}""", null, Untold)]
    [InlineData("""{"kind":true}""", null, Failed)]
    [InlineData("""{"kind":"KIND_Z"}""", null, Failed)]
    [InlineData("""{"kind":"\ud800"}""", null, Untold)]
    [InlineData("null", null, Untold)]
    [InlineData("[]", null, Failed)]
    public void A_response_the_mock_cannot_give_is_not_promised(string response, string? status, string answer) =>
        Assert.Equal(answer, Answer("One", """{"id":"1"}""", response, status));

    [Theory]
    [InlineData("s", "true", Itself)]
    [InlineData("s", """{"a":1}""", Failed)]
    [InlineData("s", """["a"]""", Untold)]
    [InlineData("i", "5.0", Itself)]
    [InlineData("i", "5e0", Itself)]
    [InlineData("i", "5.5", Failed)]
    [InlineData("i", "5e99", Untold)]
    [InlineData("i", "2147483648", Failed)]
    [InlineData("i", "-2147483648", Itself)]
    [InlineData("i", "\"5\"", Itself)]
    [InlineData("i", "\"cinq\"", Failed)]
    [InlineData("i", "\"0x5\"", Untold)]
    [InlineData("i", "false", Failed)]
    [InlineData("l", "9223372036854775807", Itself)]
    [InlineData("l", "9223372036854775808", Failed)]
    [InlineData("l", "123456789012345678901234", Failed)]
    [InlineData("u", "4294967295", Itself)]
    [InlineData("u", "4294967296", Failed)]
    [InlineData("u", "-1", Failed)]
    [InlineData("b", "\"false\"", Itself)]
    [InlineData("b", "0", Failed)]
    [InlineData("b", "\"oui\"", Failed)]
    [InlineData("d", "1e300", Itself)]
    [InlineData("d", "\"-Infinity\"", Itself)]
    [InlineData("d", "\"beaucoup\"", Failed)]
    [InlineData("d", "\"1f\"", Untold)]
    [InlineData("f", "1e300", Failed)]
    [InlineData("f", "3.4e38", Itself)]
    [InlineData("y", "\"Ynl0ZXM=\"", Itself)]
    [InlineData("y", "\"Ynl0ZXM\"", Untold)]
    [InlineData("y", "5", Untold)]
    [InlineData("m", """{"a":1}""", Itself)]
    [InlineData("m", """{"a":"x"}""", Failed)]
    [InlineData("m", """{"a":null}""", Failed)]
    [InlineData("m", """{"\ud800":1}""", Untold)]
    [InlineData("m", "[]", Failed)]
    [InlineData("t", "\"2026-01-01T00:00:00.123456789-02:00\"", Itself)]
    [InlineData("t", "\"2026-02-30T00:00:00Z\"", Untold)]
    [InlineData("t", "\"2026-01-01\"", Untold)]
    [InlineData("w", "\"x\"", Itself)]
    [InlineData("w", "{}", Untold)]
    public void Each_type_is_read_as_the_mock_reads_it(string field, string value, string answer) =>
        Assert.Equal(answer, Answer("Rich", """{"id":"1"}""", "{\"" + field + "\":" + value + "}"));

    [Theory]
    [InlineData("s", "5", Unsent)]
    [InlineData("s", "\"\\ud800\"", Untold)]
    [InlineData("s", "null", Itself)]
    [InlineData("o", "null", Untold)]
    [InlineData("i", "5.0", Unsent)]
    [InlineData("i", "\"5\"", Itself)]
    [InlineData("i", "\"5.0\"", Untold)]
    [InlineData("i", "[5]", Untold)]
    [InlineData("i", "2147483648", Unsent)]
    [InlineData("b", "\"true\"", Itself)]
    [InlineData("b", "1", Unsent)]
    [InlineData("f", "1e300", Untold)]
    [InlineData("k", "\"KIND_A\"", Itself)]
    [InlineData("k", "1", Itself)]
    [InlineData("k", "7", Untold)]
    [InlineData("k", "\"1\"", Untold)]
    [InlineData("k", "\"KIND_Z\"", Unsent)]
    [InlineData("custom", "\"a\"", Itself)]
    [InlineData("other", "\"a\"", Itself)]
    [InlineData("x\":\"a\",\"y", "1", Untold)]
    [InlineData("s\":\"a\",\"s", "\"b\"", Untold)]
    [InlineData("inconnu", "1", Unsent)]
    [InlineData("\\ud800", "1", Untold)]
    public void Each_type_is_read_as_the_client_reads_it(string field, string value, string answer) =>
        Assert.Equal(answer, Answer("Scalars", "{\"" + field + "\":" + value + "}", Named));

    [Theory]
    [InlineData("free", "{}", Untold)]
    [InlineData("length", "\"-1.5s\"", Itself)]
    [InlineData("length", "\"1m\"", Untold)]
    [InlineData("none", "{}", Itself)]
    [InlineData("none", """{"a":1}""", Untold)]
    [InlineData("flag", "true", Itself)]
    [InlineData("n", "\"x\"", Untold)]
    [InlineData("ds", "[1,2.5]", Itself)]
    [InlineData("ds", "1", Untold)]
    [InlineData("ds", "[null]", Untold)]
    [InlineData("ds", "[\"x\"]", Unsent)]
    [InlineData("kinds", """{"-1":"KIND_A"}""", Itself)]
    [InlineData("kinds", """{"un":"KIND_A"}""", Unsent)]
    [InlineData("kinds", """{"1":"KIND_Z"}""", Unsent)]
    [InlineData("m", "[]", Unsent)]
    [InlineData("replies", "[{\"more\":[{}]}]", Itself)]
    public void Each_shape_of_a_message_is_read_as_the_client_reads_it(string field, string value, string answer) =>
        Assert.Equal(answer, Answer("Typed", "{\"" + field + "\":" + value + "}", Named));

    [Theory]
    [InlineData("pas du JSON", Unsent)]
    [InlineData("[]", Unsent)]
    public void A_text_that_is_no_message_cannot_be_sent(string request, string answer)
    {
        Assert.Equal(answer, Answer("One", request, Named));
        Assert.Equal(answer, Assert.Single(Mock("One", null, null, null, Held("a", request, Named)).Examples).Answer.ToString());
    }

    [Fact]
    public void Half_of_a_character_written_as_it_is_leaves_the_example_untold()
    {
        var example = Assert.Single(Assert.Single(MicrocksGrpcMocks.Of(JsonTree.Read("""
            {"service":{"operations":[{"name":"One"}]},"messagesMap":{"One":[{"name":"a","request":{"content":"{\"id\":\"\ud800\"}"},"response":{"content":"{}"}}]}}
            """), Service, Contract)).Examples);

        Assert.Equal(("{\"id\":\"\ud800\"}", GrpcMockAnswer.Untold), (example.Request, example.Answer));
    }

    /// <summary>What the mock looks an example up by, for this message: found, its example is given; else the first of all.</summary>
    [Theory]
    [InlineData("""{"s":"z","i":5}""", "?i=5?s=z")]
    [InlineData("""{"i":0}""", "")]
    [InlineData("""{"s":""}""", "")]
    [InlineData("""{"b":false}""", "")]
    [InlineData("""{"d":-0.0,"b":true}""", null)]
    [InlineData("""{"d":0}""", "")]
    [InlineData("""{"k":0}""", "")]
    [InlineData("""{"k":2}""", "?k=KIND_B")]
    [InlineData("""{"o":0}""", "?o=0")]
    [InlineData("""{"x":""}""", "?x=")]
    [InlineData("""{"l":"08"}""", null)]
    [InlineData("""{"l":"8"}""", "?l=8")]
    [InlineData("""{"d":3}""", "?d=3.0")]
    [InlineData("""{"d":0.001}""", "?d=0.001")]
    [InlineData("""{"d":0.0009}""", null)]
    [InlineData("""{"d":9999999}""", "?d=9999999.0")]
    [InlineData("""{"d":10000000}""", null)]
    [InlineData("""{"f":0.1}""", "?f=0.1")]
    [InlineData("""{"f":10000000}""", null)]
    [InlineData("""{"custom":"a"}""", "")]
    [InlineData("""{"b":true,"s":null}""", "?b=true")]
    public void A_message_is_compared_as_Microcks_writes_it_once_received(string request, string? criteria)
    {
        var examples = Mock("Scalars", "QUERY_ARGS", "s && i && l && b && d && k && o && f && u && custom && x && y", Contract,
            Held("premier", """{"s":"premier"}""", Named, criteria: "?s=premier"), Held("essai", request, Named, criteria: criteria ?? "?rien")).Examples;

        Assert.Equal(criteria is null ? GrpcMockAnswer.Untold : GrpcMockAnswer.Itself, examples[1].Answer);
    }

    [Fact]
    public void Without_a_criteria_it_recognises_the_mock_gives_an_example_that_has_none_else_the_first()
    {
        const string Other = """{"id":"9"}""";

        Assert.Equal((GrpcMockAnswer.Another, "a"), Given("One", Other, Held("a", """{"id":"1"}""", Named, criteria: "?id=1")));
        Assert.Equal((GrpcMockAnswer.Another, "?id=9"), Given("One", Other, Held("a", """{"id":"1"}""", Named, criteria: "?id=1"), Held("?id=9", "{}", Named, criteria: "?x")));
        Assert.Equal((GrpcMockAnswer.Another, "b"), Given("Nested", Other, Held("a", """{"id":"1"}""", Named, criteria: "?id=1"), Held("b", "{}", Named)));
        Assert.Equal((GrpcMockAnswer.Failed, null), Given("One", Other, Held("a", """{"id":"1"}""", "perdu", criteria: "?id=1")));
        Assert.Equal((GrpcMockAnswer.Untold, null), Given("One", Other, Held("a", """{"id":"1"}""", "{{ x }}", criteria: "?id=1")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("bm9uZQ==")]
    [InlineData("pas du base64")]
    [InlineData("")]
    public void A_contract_that_cannot_be_read_leaves_what_the_mock_answers_untold(string? descriptor)
    {
        var mock = Mock("One", "QUERY_ARGS", "id", descriptor, Held("a", """{"id":"1"}""", Named, criteria: "?id=1"));

        Assert.Equal((GrpcMockChoice.Untold, 0, GrpcMockAnswer.Untold), (mock.Choice, mock.Compared.Count, Assert.Single(mock.Examples).Answer));
        Assert.Equal(GrpcMockAnswer.Untold, Assert.Single(Mock("Gone", null, null, Contract, Held("a", "{}", Named)).Examples).Answer);
    }

    [Fact]
    public void A_message_the_contract_lacks_leaves_how_the_mock_chooses_untold()
    {
        var files = ProtoFiles.Compiled(LabReflection.Descriptor);
        files.File.SelectMany(file => file.Service).SelectMany(service => service.Method).Single(method => method.Name == "One").InputType = ".acme.missing.v1.OneRequest";

        var mock = Mock("One", "QUERY_ARGS", "id && page", ProtoFiles.InBase64(files), Held("a", """{"id":"1"}""", Named, criteria: "?id=1"));

        Assert.Equal((GrpcMockChoice.Untold, 0, GrpcMockAnswer.Untold), (mock.Choice, mock.Compared.Count, Assert.Single(mock.Examples).Answer));
    }

    [Theory]
    [InlineData("One", """{"id":"1"} {"id":"2"}""", Unsent)]
    [InlineData("Send", """{"id":"1"} {"id":"2"}""", Failed)]
    [InlineData("Send", """{"id":"1"}{"id":"2"}{}""", Failed)]
    [InlineData("Send", """{"id":"1"} {"nom":"x"}""", Unsent)]
    [InlineData("Send", """{"id":"1"} []""", Unsent)]
    [InlineData("Send", """{"id":"1"} null""", Untold)]
    [InlineData("Send", """{"id":"1"} {"id":""", Unsent)]
    [InlineData("Send", """{"id":"1"} pas du JSON""", Unsent)]
    public void Several_messages_are_sent_to_a_method_that_takes_a_stream_alone_and_its_mock_refuses_them(string method, string request, string answer) =>
        Assert.Equal(answer, Answer(method, request, Named));

    [Fact]
    public void Several_messages_are_untold_without_the_contract_that_says_whether_the_method_takes_a_stream()
    {
        Assert.Equal(GrpcMockAnswer.Untold, Assert.Single(Mock("Send", null, null, null, Held("a", """{"id":"1"} {"id":"2"}""", Named)).Examples).Answer);
        Assert.Equal(GrpcMockAnswer.Unsent, Assert.Single(Mock("Send", null, null, null, Held("a", """{"id":"1"} []""", Named)).Examples).Answer);
    }

    [Fact]
    public void Messages_within_one_another_beyond_what_Foundry_follows_are_not_told()
    {
        string Deep(int levels) => string.Concat(Enumerable.Repeat("{\"more\":[", levels)) + "{}" + string.Concat(Enumerable.Repeat("]}", levels));

        Assert.Equal((Itself, Untold, Untold), (Answer("One", "{}", Deep(59)), Answer("One", "{}", Deep(60)), Answer("One", "{}", Deep(20_000))));
        Assert.Equal(Untold, Answer("Nested", "{\"in\":" + Deep(20_000) + "}", Named));
    }

    [Fact]
    public void Beyond_fifty_the_examples_are_counted_and_thousands_are_read_at_once()
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        var mock = Mock("One", "QUERY_ARGS", "id && page", Contract, [.. Enumerable.Range(1, 20_000).Select(number => Held("exemple " + number, $$"""{"id":"{{number}}"}""", Named, criteria: "?id=" + number))]);

        Assert.Equal((50, 19_950), (mock.Examples.Count, mock.LeftOut));
        Assert.All(mock.Examples, example => Assert.Equal(GrpcMockAnswer.Itself, example.Answer));
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(10), $"read in {started.Elapsed}");
    }

    [Fact]
    public void An_example_left_out_is_not_read_and_the_message_it_answers_is_untold()
    {
        var (large, name) = (new string('x', 500_000), new string('n', 501));

        Assert.Equal((GrpcMockAnswer.Untold, null), Given("Nested", "{}", Held("grand", "{}", large)));
        Assert.Equal((GrpcMockAnswer.Untold, null), Given("Nested", "{}", Held(name, "{}", "{}")));
        Assert.Equal((GrpcMockAnswer.Another, name[1..]), Given("Nested", "{}", Held(name[1..], "{}", "{}")));
    }

    [Theory]
    [InlineData(499_996, 2)]
    [InlineData(499_997, 1)]
    public void All_the_texts_of_the_service_count_together(int characters, int shown)
    {
        // Its name, its message and its response: the first weighs its characters and two more, the second three.
        var mock = Mock("Nested", null, null, Contract, Held("a", new string('q', characters - 2), "rr"), Held("b", "q", "r"));

        Assert.Equal((shown, 2 - shown), (mock.Examples.Count, mock.LeftOut));
    }

    /// <summary>What the mock answers to the message of the example named « essai », held after these.</summary>
    private static (GrpcMockAnswer Answer, string? Given) Given(string method, string request, params JsonObject[] before)
    {
        var example = Mock(method, method == "One" ? "QUERY_ARGS" : null, method == "One" ? "id && page" : null, Contract, [.. before, Held("essai", request, Named, criteria: "?autre")]).Examples[^1];
        return (example.Answer, example.Given);
    }

    /// <summary>What the mock of a method that does not tell the messages apart answers to its only example.</summary>
    private static string Answer(string method, string request, string response, string? status = null) =>
        Assert.Single(Mock(method, null, null, Contract, Held("a", request, response, status)).Examples).Answer.ToString();

    private static GrpcMethodMock Mock(string method, string? dispatcher, string? rules, string? descriptor, params JsonObject[] held) => Assert.Single(MicrocksGrpcMocks.Of(
        JsonTree.Read(new JsonObject
        {
            ["service"] = new JsonObject { ["operations"] = new JsonArray(new JsonObject { ["name"] = method, ["dispatcher"] = dispatcher, ["dispatcherRules"] = rules }) },
            ["messagesMap"] = new JsonObject { [method] = new JsonArray([.. held]) },
        }.ToJsonString()), Service, descriptor));

    private static JsonObject Held(string name, string request, string response, string? status = null, string? criteria = null) => new()
    {
        ["name"] = name,
        ["request"] = new JsonObject { ["content"] = request },
        ["response"] = new JsonObject { ["content"] = response, ["status"] = status, ["dispatchCriteria"] = criteria },
    };
}
