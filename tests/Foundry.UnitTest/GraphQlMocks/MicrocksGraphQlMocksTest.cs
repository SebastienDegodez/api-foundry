using System.Text.Json.Nodes;
using Foundry.Application.Design.Published;
using Foundry.Infrastructure.Microcks;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.UnitTest.GraphQlMocks;

/// <summary>
/// What Foundry reads of the examples of a GraphQL API in the answer of Microcks. What the mock answers to each call is proven against a real one by
/// GraphQlMocksInMicrocksTest; here, what its importers write less often.
/// </summary>
public sealed class MicrocksGraphQlMocksTest
{
    private const string ById = "query film($id: String) { film(id: $id) { id } }";
    private const string Given = """{"data":{"film":{"id":"1"}}}""";

    [Fact]
    public void Each_operation_has_its_mock_even_without_example_and_one_without_verb_or_name_has_none()
    {
        var mocks = MicrocksGraphQlMocks.Of(JsonTree.Read("""
            {"service":{"type":"GRAPHQL","operations":[{"method":"QUERY","name":"film","dispatcher":"QUERY_ARGS","dispatcherRules":"id"},{"method":"MUTATION","name":"add"},{"method":"QUERY"},{"name":"x"}]},"messagesMap":{"film":[]}}
            """));

        Assert.Equal([("QUERY film", GraphQlMockChoice.Arguments, 0), ("MUTATION add", GraphQlMockChoice.First, 0)], mocks.Select(mock => (mock.Operation, mock.Choice, mock.Examples.Count)));
    }

    [Fact]
    public void An_example_of_a_Postman_collection_keeps_its_variables_on_one_line()
    {
        var example = Read("QUERY_ARGS", ("un film", "{\"query\": \"query film($id: String) {\\n  film(id: $id) { id }\\n}\", \"variables\": {\n  \"id\": \"é\",\n  \"n\": 1.50\n}}", "?id=é", Given))[0];

        Assert.Equal(("query film($id: String) {\n  film(id: $id) { id }\n}", """{"id":"é","n":1.50}""", GraphQlMockAnswer.Itself), (example.Query, example.Variables, example.Answer));
    }

    [Theory]
    [InlineData("query film { film }")]
    [InlineData("""{"film": 1}""")]
    [InlineData("""{"query": 1}""")]
    [InlineData("")]
    public void A_content_that_is_no_call_is_shown_as_it_is_and_the_mock_answers_nothing_to_it(string content)
    {
        var example = Read("", ("un film", content, null, Given))[0];

        Assert.Equal((content, null, null, GraphQlMockAnswer.Nothing), (example.Query, example.Variables, example.OperationName, example.Answer));
    }

    [Theory]
    [InlineData("null", null)]
    [InlineData("{}", "{}")]
    [InlineData("\"{}\"", "\"{}\"")]
    public void Variables_are_kept_as_they_are_written_unless_there_are_none(string written, string? kept) =>
        Assert.Equal(kept, Read("", ("un film", $$"""{"query":"{ film { id } }","variables":{{written}}}""", null, Given))[0].Variables);

    [Fact]
    public void An_example_without_name_is_left_out_and_one_named_by_its_request_alone_is_kept()
    {
        var mock = Assert.Single(MicrocksGraphQlMocks.Of(JsonTree.Read("""
            {"service":{"operations":[{"method":"QUERY","name":"film"}]},"messagesMap":{"film":[
              {"request":{"content":"{}"},"response":{}},{"request":{"name":"seul","content":"{\"query\":\"{ film { id } }\"}"},"response":{"content":"{\"data\":{\"film\":null}}"}}]}}
            """)));

        Assert.Equal(("seul", GraphQlMockAnswer.Itself), (Assert.Single(mock.Examples).Name, mock.Examples[0].Answer));
    }

    [Fact]
    public void Without_dispatcher_the_first_example_found_by_nothing_answers_before_those_found_by_their_values()
    {
        var examples = Read("", ("par valeur", Call(ById, "1"), "?id=1", Given), ("sans valeur", Call(ById, "2"), null, Given));

        Assert.Equal([(GraphQlMockAnswer.Another, "sans valeur"), (GraphQlMockAnswer.Itself, null)], examples.Select(example => (example.Answer, example.Given)));
        Assert.Equal(GraphQlMockAnswer.Itself, Read("", ("par valeur", Call(ById, "1"), "?id=1", Given))[0].Answer);
    }

    [Theory]
    [InlineData("""{"data":{"film":{"id":{{ randomInt() }}}}}""", GraphQlMockAnswer.Itself)]
    [InlineData("pas de JSON", GraphQlMockAnswer.Nothing)]
    [InlineData("""{"errors":[]}""", GraphQlMockAnswer.Nothing)]
    [InlineData("""{"errors":[],"data":null}""", GraphQlMockAnswer.Itself)]
    [InlineData("""{"data":null}""", GraphQlMockAnswer.Itself)]
    [InlineData("""{"data":{}}""", GraphQlMockAnswer.Nothing)]
    [InlineData("""{"errors":[{"message":"non"}],"data":null}""", GraphQlMockAnswer.Itself)]
    [InlineData("""{"data":{"film":null}}""", GraphQlMockAnswer.Itself)]
    public void A_response_the_mock_cannot_give_is_not_promised(string response, GraphQlMockAnswer answer) =>
        Assert.Equal(answer, Read("QUERY_ARGS", ("un film", Call(ById, "1"), "?id=1", response))[0].Answer);

    [Theory]
    [InlineData("query autre($id: String) { autre(id: $id) }", GraphQlMockAnswer.Nothing)]
    [InlineData("mutation film($id: String) { film(id: $id) { id } }", GraphQlMockAnswer.Nothing)]
    [InlineData("query film($id: String) { ...F } fragment F on Query { film(id: $id) { id } }", GraphQlMockAnswer.Untold)]
    [InlineData("fragment F on Film { id } query film($id: String) { film(id: $id) { ...F } }", GraphQlMockAnswer.Itself)]
    [InlineData("fragment F on Film { id }", GraphQlMockAnswer.Nothing)]
    [InlineData("query film { film(id: \"1\") { id } }", GraphQlMockAnswer.Itself)]
    [InlineData("query film { film(id: 1) { id } }", GraphQlMockAnswer.Nothing)]
    [InlineData("query film($id: String) { film(id: $id, lang: \"fr\") { id } }", GraphQlMockAnswer.Itself)]
    public void The_call_is_read_as_the_mock_reads_it(string query, GraphQlMockAnswer answer) =>
        Assert.Equal(answer, Read("QUERY_ARGS", ("un film", Call(query, "1"), "?id=1", Given))[0].Answer);

    [Fact]
    public void A_query_too_large_or_too_deep_is_not_read_and_what_the_mock_answers_to_it_is_not_told()
    {
        var deep = string.Concat(Enumerable.Repeat("{ a ", 200)) + string.Concat(Enumerable.Repeat("}", 200));

        Assert.All(["{ film }" + new string(' ', 3 * 1024 * 1024), deep], query =>
            Assert.Equal(GraphQlMockAnswer.Untold, Read("QUERY_ARGS", ("un film", Call(query, "1"), "?id=1", Given))[0].Answer));
    }

    [Theory]
    [InlineData("""{"id":"\ud800"}""", GraphQlMockAnswer.Itself)]
    [InlineData("""{"\udc00":1}""", GraphQlMockAnswer.Itself)]
    public void Variables_that_hold_half_of_a_character_are_kept_as_the_example_writes_them(string variables, GraphQlMockAnswer answer)
    {
        var example = Read("", ("un film", $$"""{"query":"{ film { id } }","variables":{{variables}}}""", null, Given))[0];

        Assert.Equal(("{ film { id } }", variables, answer), (example.Query, example.Variables, example.Answer));
    }

    [Fact]
    public void A_content_whose_names_hold_half_of_a_character_is_shown_as_it_is()
    {
        const string Content = """{"\ud800aaaaaaa":1,"query":"{ film { id } }"}""";

        var example = Read("", ("un film", Content, null, Given))[0];

        Assert.Equal((Content, null, GraphQlMockAnswer.Nothing), (example.Query, example.Variables, example.Answer));
    }

    [Fact]
    public void Variables_nested_as_deep_as_Microcks_reads_them_are_kept()
    {
        var variables = "{\"id\":" + new string('[', 200) + new string(']', 200) + "}";

        Assert.Equal(variables, Read("", ("un film", "{\"query\":\"{ film { id } }\",\"variables\":" + variables + "}", null, Given))[0].Variables);
    }

    [Theory]
    [InlineData(null, GraphQlMockAnswer.Itself)]
    [InlineData("201", GraphQlMockAnswer.Itself)]
    [InlineData("500", GraphQlMockAnswer.Itself)]
    [InlineData("400", GraphQlMockAnswer.Nothing)]
    [InlineData("600", GraphQlMockAnswer.Nothing)]
    [InlineData("abc", GraphQlMockAnswer.Nothing)]
    public void A_response_whose_status_is_400_or_none_is_not_given(string? status, GraphQlMockAnswer answer) =>
        Assert.Equal(answer, Assert.Single(Mocks("QUERY_ARGS", "id", status, 1)).Examples[0].Answer);

    [Theory]
    [InlineData("id && lang", GraphQlMockAnswer.Itself)]
    [InlineData("id&&lang", GraphQlMockAnswer.Itself)]
    [InlineData("id, lang", GraphQlMockAnswer.Untold)]
    [InlineData("id &&", GraphQlMockAnswer.Untold)]
    [InlineData("", GraphQlMockAnswer.Untold)]
    public void Rules_that_are_no_names_separated_as_Microcks_does_are_not_read(string rules, GraphQlMockAnswer answer) =>
        Assert.Equal(answer, Assert.Single(Mocks("QUERY_ARGS", rules, null, 1)).Examples[0].Answer);

    [Fact]
    public void Beyond_fifty_the_examples_are_counted_and_thousands_are_read_at_once()
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        var mock = Assert.Single(Mocks("QUERY_ARGS", "id", null, 20_000));

        Assert.Equal((50, 19_950), (mock.Examples.Count, mock.LeftOut));
        Assert.All(mock.Examples, example => Assert.Equal(GraphQlMockAnswer.Itself, example.Answer));
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(10), $"read in {started.Elapsed}");
    }

    /// <summary>The mock of <c>QUERY film</c>, served by these rules, with as many examples, each with its own value and this status.</summary>
    private static IReadOnlyList<GraphQlOperationMock> Mocks(string dispatcher, string rules, string? status, int count) => MicrocksGraphQlMocks.Of(JsonTree.Read(new JsonObject
    {
        ["service"] = new JsonObject { ["operations"] = new JsonArray(new JsonObject { ["method"] = "QUERY", ["name"] = "film", ["dispatcher"] = dispatcher, ["dispatcherRules"] = rules }) },
        ["messagesMap"] = new JsonObject
        {
            ["film"] = new JsonArray([.. Enumerable.Range(1, count).Select(number => new JsonObject
            {
                ["name"] = "exemple " + number,
                ["request"] = new JsonObject { ["content"] = Call(ById, number.ToString(System.Globalization.CultureInfo.InvariantCulture)) },
                ["response"] = new JsonObject { ["content"] = Given, ["status"] = status, ["dispatchCriteria"] = "?id=" + number },
            })]),
        },
    }.ToJsonString()));

    private static string Call(string query, string id) => new JsonObject { ["query"] = query, ["variables"] = new JsonObject { ["id"] = id } }.ToJsonString();

    /// <summary>The examples of <c>QUERY film</c>, served by this dispatcher on <c>id</c>.</summary>
    private static IReadOnlyList<GraphQlMockExample> Read(string dispatcher, params (string Name, string Content, string? Criteria, string Response)[] held)
    {
        var pairs = held.Select(one =>
        {
            var response = new JsonObject { ["content"] = one.Response };
            if (one.Criteria is not null)
            {
                response["dispatchCriteria"] = one.Criteria;
            }

            return (JsonNode)new JsonObject { ["name"] = one.Name, ["request"] = new JsonObject { ["content"] = one.Content }, ["response"] = response };
        });
        return Assert.Single(MicrocksGraphQlMocks.Of(JsonTree.Read(new JsonObject
        {
            ["service"] = new JsonObject
            {
                ["operations"] = new JsonArray(new JsonObject { ["method"] = "QUERY", ["name"] = "film", ["dispatcher"] = dispatcher, ["dispatcherRules"] = "id" }),
            },
            ["messagesMap"] = new JsonObject { ["film"] = new JsonArray([.. pairs]) },
        }.ToJsonString()))).Examples;
    }
}
