using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.GraphQl;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.GraphQlExamples;

/// <summary>What a GraphQL schema answers the generation, whatever teams and strangers write in it, and the written form of what is said of its operations.</summary>
public sealed class GraphQlContractTest
{
    private static readonly GeneratedContractReader Reader = new(new OpenApiContractReader());

    [Fact]
    public async Task The_nominal_and_each_value_of_an_enumeration_are_designed_when_no_technique_is_asked()
    {
        var contract = await ReadAsync("type Query { a: Int }");

        Assert.Equal([Technique.Nominal, Technique.EquivalencePartitions], contract.Selected([]));
        Assert.Equal([Technique.BoundaryValues], contract.Selected([Technique.BoundaryValues]));
        Assert.Equal((ContractKind.GraphQl, "films-graph 1.0.0"), (contract.Kind, contract.Api.DisplayName()));
        Assert.Empty(contract.DeclaredStatuses(new OperationKey("QUERY a")));
    }

    [Fact]
    public async Task A_technique_for_calls_of_rest_is_refused_even_beside_one_that_suits()
    {
        var contract = await ReadAsync("type Query { a: Int }");

        Assert.All(
            [Technique.DeclaredError, Technique.ConstraintNegative, Technique.Gherkin, Technique.Traffic, Technique.StateTransitions, Technique.Arazzo],
            technique => Assert.Equal(technique.Text, Assert.Throws<TechniqueNotForGraphQlException>(() => contract.Selected([Technique.Nominal, technique])).Technique));
    }

    [Fact]
    public async Task No_dispatcher_is_deduced_and_the_fields_of_the_operations_are_known_to_the_dictionaries()
    {
        var contract = await ReadAsync("type Query { film(id: ID!): Film } type Film { title: String } type Subscription { seen: Film }");

        Assert.Contains("id", contract.FieldNames());
        Assert.Contains("title", contract.FieldNames());
        Assert.Equal(["QUERY film", "SUBSCRIPTION seen"], contract.OperationKeys().Select(key => key.Value));
        Assert.Empty(contract.Dispatchers(Designed(contract).Examples, new ApiMetadataFolder([])).Written());
    }

    [Fact]
    public void An_api_of_graphql_has_at_least_one_operation() =>
        Assert.Throws<ContractWithoutOperationException>(() => new GraphQlCalls([], new AnswerTypes(new Dictionary<string, AnswerType>())));

    [Theory]
    [InlineData(GapReason.InvalidNotAnswered, "invalid-not-answered")]
    [InlineData(GapReason.AnswerReadByMicrocks, "answer-read-by-microcks")]
    [InlineData(GapReason.SameArguments, "same-arguments")]
    [InlineData(GapReason.SubscriptionNotServed, "subscription-not-served")]
    [InlineData(GapReason.RootRenamed, "root-renamed")]
    [InlineData(GapReason.AnswerNotDescribed, "answer-not-described")]
    [InlineData(GapReason.TextTooLong, "text-too-long")]
    public void Every_reason_has_its_code(GapReason reason, string code) => Assert.Equal(code, reason.Text());

    [Theory]
    [InlineData("QUERY film", "film")]
    [InlineData("MUTATION addReview", "addReview")]
    [InlineData("QUERY _f1", "_f1")]
    [InlineData("QUERY /films", "QUERY /films")]
    [InlineData("QUERY ", "QUERY ")]
    [InlineData("QUERY 1a", "QUERY 1a")]
    [InlineData("GET /films", "GET /films")]
    [InlineData("SUBSCRIBE films", "SUBSCRIBE films")]
    public void A_file_names_a_query_by_its_field_alone(string key, string written) => Assert.Equal(written, new OperationKey(key).InExamplesFile());

    [Theory]
    [InlineData("film", false, "QUERY film")]
    [InlineData("film", true, "MUTATION film")]
    [InlineData("GET /films", false, "GET /films")]
    [InlineData("GET /films", true, "GET /films")]
    [InlineData("", false, "")]
    public void The_name_a_file_gives_reads_as_the_operation(string written, bool mutation, string key) => Assert.Equal(key, OperationKey.OfGraphQl(written, mutation).Value);

    [Theory]
    [InlineData("""{"b":1.10,"a":"x"}""", "a=\"x\"\nb=1.1")]
    [InlineData("""{"a":582.0}""", "a=582")]
    [InlineData("""{"a":null}""", "a=null")]
    [InlineData("{}", "")]
    [InlineData("[1]", "")]
    [InlineData(null, "")]
    public void The_mock_compares_the_text_of_each_argument(string? variables, string compared) => Assert.Equal(compared, GraphQlAnswering.Compared(variables));

    [Theory]
    [InlineData("""{"a":"{{ now() }}"}""", true)]
    [InlineData("""{"a":"{ now() }"}""", false)]
    [InlineData("""{"a":"request.body"}""", false)]
    public void Only_an_expression_in_double_braces_is_evaluated(string answer, bool evaluated) => Assert.Equal(evaluated, GraphQlAnswering.IsEvaluated(answer));

    [Fact]
    public void A_signature_writes_the_arguments_given_and_those_it_requires()
    {
        var signature = new GraphQlSignature(new OperationKey("QUERY film"), [Argument("id", "ID!"), Argument("lang", "String"), Argument("page", "Int")]);

        Assert.Equal(("film", "query"), (signature.Name(), signature.Verb()));
        Assert.Equal("($id: ID!, $page: Int)", signature.Declared(new HashSet<string> { "page" }));
        Assert.Equal("(id: $id)", signature.Passed(new HashSet<string>()));
        Assert.Equal(string.Empty, new GraphQlSignature(new OperationKey("QUERY all"), []).Declared(new HashSet<string>()));
    }

    // The mock compares the arguments only when every one is a scalar of GraphQL.
    [Theory]
    [InlineData("a(x: String, y: Int, z: Float, t: Boolean, i: ID!): Int", true)]
    [InlineData("a: Int", false)]
    [InlineData("a(x: [String]): Int", false)]
    [InlineData("a(x: ID, d: Date): Int", false)]
    [InlineData("a(x: ID, e: E): Int", false)]
    [InlineData("a(x: I): Int", false)]
    public void What_the_mock_chooses_by_is_told(string field, bool chosen) =>
        Assert.Equal(chosen, Assert.Single(TranslatedGraphQl.Of("scalar Date enum E { A } input I { a: Int } type Query { " + field + " }")!.Calls).Query.IsCompared());

    [Fact]
    public async Task A_first_example_always_given_is_told_only_when_it_hides_another()
    {
        var hidden = Designed(await ReadAsync("enum E { A B } type Query { a(e: E!): Int b: Int c(e: E!): Int } type Mutation { a(e: E!): Int }"));

        Assert.Equal(["QUERY a", "QUERY c"], hidden.Notices().Select(notice => notice.Operation.Value));
        Assert.All(hidden.Notices(), notice => Assert.Equal("MockAnswersFirstExample", notice.Reason.Text()));
    }

    [Fact]
    public async Task A_mutation_named_as_a_query_keeps_its_examples_of_other_arguments_under_a_name_of_its_own()
    {
        var design = Designed(await ReadAsync("type Query { film(id: Int! = 1): Int } type Mutation { film(id: Int! = 2): Int other: Int }"));

        Assert.Equal([("QUERY film", "nominal"), ("MUTATION film", "mutation nominal"), ("MUTATION other", "nominal")],
            design.Examples.Stream().Select(example => (example.Operation().Value, example.Name())));
    }

    private static GraphQlArgument Argument(string name, string type) => new(name, new GraphQlArgumentType(new DeclaredArgument(type, null), true));

    private static ExampleDesign Designed(IExampleContract contract) => GraphQlDesigns.Of(contract);

    private static async Task<IExampleContract> ReadAsync(string types) =>
        await Reader.ExampleContractAsync(new ContractDocument("a.graphql", FilmsGraph.Heading + "\n" + types), TestContext.Current.CancellationToken);
}

/// <summary>What the techniques of a GraphQL API design, with the seed of the tests.</summary>
internal static class GraphQlDesigns
{
    internal static ExampleDesign Of(IExampleContract contract, params Technique[] techniques) =>
        AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()).DesignerFor(contract.Selected(techniques))
            .Design(contract, ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.Of("fr"), new SeededDrawSource()));
}
