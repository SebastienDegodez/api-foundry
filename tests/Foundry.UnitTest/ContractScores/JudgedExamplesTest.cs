using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.ContractScores;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What judging an example costs, counted before it is judged: a contract of two kilobytes must not hold a processor for minutes, nor the memory.</summary>
public sealed class JudgedExamplesTest
{
    private const long Most = 1_000;

    [Theory]
    [InlineData("{}", "1", 1)]
    [InlineData("""{"properties":{"a":{},"b":{}}}""", """{"a":1,"c":2}""", 2)]
    [InlineData("""{"properties":{"a":{}},"additionalProperties":{}}""", """{"a":1,"c":null}""", 4)]
    [InlineData("""{"patternProperties":{"^a":{},"^b":{}},"propertyNames":{},"unevaluatedProperties":{}}""", """{"a":1}""", 5)]
    [InlineData("""{"items":{},"contains":{},"unevaluatedItems":{},"prefixItems":[{}]}""", "[1,null]", 8)]
    [InlineData("""{"allOf":[{}],"anyOf":[{}],"oneOf":[{},{}],"not":{},"if":{},"then":{},"else":{},"dependentSchemas":{"a":{}}}""", "1", 10)]
    [InlineData("""{"$ref":"#/$defs/a","$defs":{"a":{"items":true}}}""", "[1,2]", 4)]
    [InlineData("""{"properties":{"next":{"$ref":"#"}}}""", """{"next":{"next":{}}}""", 5)]
    [InlineData("""{"items":{"properties":{"next":{}}}}""", "{}", 1)]
    public void Each_schema_applied_to_each_place_of_the_value_counts_for_one(string schema, string value, long work) =>
        Assert.Equal(work, Work(schema, JsonNode.Parse(value)));

    [Theory]
    [InlineData("""{"allOf":[{"$ref":"#"}]}""")]
    [InlineData("""{"$ref":"#there","$defs":{"a":{"$anchor":"there"}}}""")]
    [InlineData("""{"$dynamicRef":"#/$defs/missing"}""")]
    public void What_cannot_be_followed_counts_as_too_much(string schema) => Assert.Equal(Most + 1, Work(schema, null));

    [Theory]
    [InlineData(7, 510)]
    [InlineData(8, Most + 1)]
    [InlineData(60, Most + 1)]
    public void Alternatives_that_refer_to_the_same_next_one_double_the_work_each_time(int levels, long work) =>
        Assert.Equal(work, Work(Doubling(levels), JsonNode.Parse("{}")));

    [Fact]
    public void Values_compared_with_one_another_or_with_a_long_list_weigh_too()
    {
        var items = new JsonArray([.. Enumerable.Range(0, 100).Select(number => (JsonNode)number)]);

        Assert.Equal((101, 1, 4),
            (Work("""{"uniqueItems":true}""", items), Work("""{"uniqueItems":true}""", JsonNode.Parse("{}")), Work("{\"enum\":[" + string.Join(',', Enumerable.Range(0, 300)) + "]}", JsonNode.Parse("1"))));
    }

    [Fact]
    public void A_chain_too_long_for_the_stack_counts_as_too_much()
    {
        static string Chain(int links) => Definitions(links, link => $"{{'$ref':'#/$defs/s{link + 1}'}}");

        Assert.Equal((501, Most + 1), (Work(Chain(499), null), Work(Chain(500), null)));
    }

    // Two kilobytes whose example asks for sixteen million evaluations, and a pattern whose time doubles with each letter, three hundred times.
    [Theory]
    [InlineData("doubling")]
    [InlineData("pattern")]
    public void A_hostile_contract_is_scored_in_little_time_and_its_examples_prove_nothing(string kind)
    {
        var contents = kind == "doubling" ? 1 : 300;
        var text = Contract(kind == "doubling" ? Alternatives(24) : "    S0: { type: string, pattern: '^(a+)+$' }\n", contents, kind == "doubling" ? "{}" : new string('a', 40) + "!");
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(60));

        var read = ContractScoresModule.Readings().Read(text, limit.Token);

        var judged = Assert.IsType<ContractToScore>(read).Declared.Use.Exchanges.Contents;
        Assert.DoesNotContain(judged.All, content => content.HasConformingExample);
    }

    [Fact]
    public void A_reader_who_leaves_is_not_judged_for()
    {
        using var left = new CancellationTokenSource();
        left.Cancel();

        Assert.Throws<OperationCanceledException>(() => ContractScoresModule.Readings().Read(Contract("    S0: { type: string }\n", 1, "a"), left.Token));
    }

    private static long Work(string schema, JsonNode? value) => new EvaluationWork(JsonNode.Parse(schema)!.AsObject(), Most).Of(value);

    private static string Doubling(int levels) => Definitions(levels, level => $"{{'anyOf':[{{'$ref':'#/$defs/s{level + 1}'}},{{'$ref':'#/$defs/s{level + 1}'}}]}}");

    /// <summary>A schema that refers to the first of these definitions, each written from its rank, the last one accepting anything.</summary>
    private static string Definitions(int count, Func<int, string> definition) =>
        ("{'$ref':'#/$defs/s0','$defs':{" + string.Concat(Enumerable.Range(0, count).Select(rank => $"'s{rank}':{definition(rank)},")) + $"'s{count}':{{}}}}}}").Replace('\'', '"');

    private static string Alternatives(int levels)
    {
        var schemas = new StringBuilder();
        foreach (var level in Enumerable.Range(0, levels))
        {
            schemas.Append(CultureInfo.InvariantCulture, $"    S{level}: {{ anyOf: [{{ $ref: '#/components/schemas/S{level + 1}' }}, {{ $ref: '#/components/schemas/S{level + 1}' }}] }}\n");
        }

        return schemas.Append(CultureInfo.InvariantCulture, $"    S{levels}: {{ type: object }}\n").ToString();
    }

    private static string Contract(string schemas, int contents, string example) =>
        "openapi: 3.0.3\ninfo: { title: a, version: '1' }\npaths:\n"
        + string.Concat(Enumerable.Range(0, contents).Select(path =>
            $"  /a{path}: {{ get: {{ responses: {{ '200': {{ description: ok, content: {{ application/json: {{ schema: {{ $ref: '#/components/schemas/S0' }}, example: {(example == "{}" ? example : "'" + example + "'")} }} }} }} }} }} }}\n"))
        + "components:\n  schemas:\n" + schemas;
}
