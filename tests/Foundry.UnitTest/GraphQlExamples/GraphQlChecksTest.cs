using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.GraphQlExamples;

/// <summary>What the checks of the delivery say of the examples of a GraphQL API, the ones a person wrote included.</summary>
public sealed class GraphQlChecksTest
{
    private const string Films = "genre: DRAMA, first: 10";
    private const string FilmsQuery = "query films($genre: Genre!, $first: Int) { films(genre: $genre, first: $first) { id title } }";
    private const string FilmsAnswer = "films: [{id: a, title: T}]";

    [Fact]
    public void An_example_of_the_schema_passes_every_check() =>
        Assert.All(Check(One("films", FilmsQuery, Films, FilmsAnswer)).Results(), result => Assert.Empty(result.Findings));

    [Theory]
    [InlineData("films", "genre: WESTERN, first: 10", FilmsAnswer, "request.variables.genre")]
    [InlineData("films", "genre: DRAMA, first: 3000000000", FilmsAnswer, "request.variables.first")]
    [InlineData("films", "genre: DRAMA, first: 10, lost: 1", FilmsAnswer, "request.variables.lost")]
    [InlineData("films", Films, "films: [{id: a, title: 12}]", "data.films[0].title")]
    [InlineData("films", Films, "films: [{id: a, title: null}]", "data.films[0].title")]
    [InlineData("films", Films, "films: [{id: a, title: T, genre: null, director: null}]", "")]
    [InlineData("films", Films, "films: [{id: 1, title: T, similar: []}]", "")]
    [InlineData("films", Films, "films: [{id: a}]", "data.films[0].title")]
    [InlineData("films", Films, "films: [{id: a, title: T, lost: 1}]", "data.films[0].lost")]
    [InlineData("films", Films, "films: null", "data.films")]
    [InlineData("films", Films, "other: []", "data.films, data.other")]
    public void What_the_schema_refuses_is_named_at_its_place(string operation, string variables, string answer, string places) =>
        Assert.Equal(places, string.Join(", ", Details(FindingReason.BodyOffContract, One(operation, FilmsQuery, variables, answer))));

    [Theory]
    [InlineData("search: [{__typename: Film, id: a, title: T}]", "")]
    [InlineData("search: [{__typename: Director, id: a}]", "")]
    [InlineData("search: [{id: a, title: T}]", "data.search[0].__typename")]
    [InlineData("search: [{__typename: Rated, id: a, title: T}]", "data.search[0].__typename")]
    public void The_answer_of_a_union_is_one_of_its_types_and_names_it(string answer, string places) =>
        Assert.Equal(places, string.Join(", ", Details(FindingReason.BodyOffContract, One("search", "query search { search { __typename } }", "", answer))));

    /// <summary>What a query does not ask is no defect of its answer (E2.3); what it asks and does not get still is one, and so is all of it when the query says nothing.</summary>
    [Theory]
    [InlineData("films", "query films($genre: Genre!, $first: Int) { films(genre: $genre, first: $first) { id } }", Films, "films: [{id: a}, {id: b}]", "")]
    [InlineData("films", FilmsQuery, Films, "films: [{id: a, title: T}, {id: b}]", "data.films[1].title")]
    [InlineData("films", "query films($genre: Genre!, $first: Int) { films(genre: $genre, first: $first) { id } }", Films, "films: [{id: a, lost: 1}]", "data.films[0].lost")]
    [InlineData("films", "query films($genre: Genre!, $first: Int) { films(genre: $genre, first: $first) { id lost } }", Films, "films: [{id: a}]", "data.films[0].title")]
    [InlineData("films", "query films($genre: Genre!, $first: Int) { films(genre: $genre, first: $first) { id }", Films, "films: [{id: a}]", "data.films[0].title")]
    [InlineData("films", "query films($genre: Genre!, $first: Int) { search { __typename } }", Films, "films: [{id: a}]", "data.films[0].title")]
    [InlineData("search", "query search { search { __typename ... on Film { id } } }", "", "search: [{__typename: Film, id: a}]", "")]
    [InlineData("search", "query search { search { __typename ... on Film { id title } } }", "", "search: [{__typename: Film, id: a}]", "data.search[0].title")]
    [InlineData("search", "query search { search { __typename ... on Film { id title } } }", "", "search: [{__typename: Director}]", "")]
    public void A_field_the_query_does_not_ask_is_not_missing(string operation, string query, string variables, string answer, string places) =>
        Assert.Equal(places, string.Join(", ", Details(FindingReason.BodyOffContract, One(operation, query, variables, answer))));

    /// <summary>An answer with errors is one the mock gives: the errors a client reads are left aside, and the answer they took the place of.</summary>
    [Theory]
    [InlineData("data: {films: null}, errors: [{message: no}]", "")]
    [InlineData("data: null, errors: [{message: no}]", "")]
    [InlineData("errors: [{message: no}, {message: again}]", "")]
    [InlineData("data: {films: [{id: a, title: 12}]}, errors: [{message: no}]", "data.films[0].title")]
    [InlineData("data: {films: null, other: 1}, errors: [{message: no}]", "data.films, data.other")]
    [InlineData("data: {}, errors: [{message: no}]", "data.films")]
    [InlineData("data: {other: null}, errors: [{message: no}]", "data.films, data.other")]
    [InlineData("data: {films: []}, errors: [{message: no}, {code: 1}]", "errors")]
    [InlineData("data: {films: []}, errors: [{message: 12}]", "errors")]
    [InlineData("data: {films: []}, errors: [no]", "errors")]
    [InlineData("data: {films: []}, errors: []", "errors")]
    [InlineData("data: {films: []}, errors: no", "errors")]
    public void An_answer_with_errors_is_held_against_what_it_still_gives(string answer, string places)
    {
        var example = "  films:\n    a:\n      request: {body: {query: \"" + FilmsQuery + "\", variables: {" + Films + "}}}\n      response: {status: \"200\", mediaType: application/json, body: {" + answer + "}}\n";

        Assert.Equal(places, string.Join(", ", Details(FindingReason.BodyOffContract, example)));
    }

    /// <summary>What sends no query tells nothing of what it asks: all the schema requires is.</summary>
    [Theory]
    [InlineData("body: {variables: {genre: DRAMA, first: 10}}")]
    [InlineData("headers: {}")]
    public void An_example_whose_query_is_not_known_owes_every_required_field(string request)
    {
        var example = "  films:\n    a:\n      request: {" + request + "}\n      response: {status: \"200\", mediaType: application/json, body: {data: {films: [{id: a}]}}}\n";

        Assert.Contains("data.films[0].title", string.Join(", ", Details(FindingReason.BodyOffContract, example)));
    }

    /// <summary>The operation is read from the first word of the query, which may be a fragment: what follows may be of a type the schema does not have.</summary>
    [Fact]
    public void A_query_of_a_root_type_the_schema_does_not_have_tells_nothing()
    {
        var schema = new ContractDocument("films-graph.graphql", FilmsGraph.Heading + "\ntype Query { best: Film } type Film { id: ID! title: String! }");

        var findings = Check(One("best", "fragment F on Film { id } mutation best { best { ...F } }", "", "best: {id: a}"), schema).Results().Single(result => result.Check == DeliveryCheck.BodiesConform).Findings;

        Assert.Equal(["data.best.title"], findings.Where(finding => finding.Reason == FindingReason.BodyOffContract).Select(finding => finding.Detail()));
    }

    [Fact]
    public void A_field_the_query_asks_with_arguments_is_owed()
    {
        const string Asked = "query films($genre: Genre!, $first: Int) { films(genre: $genre, first: $first) { id title(size: 1) } }";

        Assert.Equal(["data.films[0].title"], Details(FindingReason.BodyOffContract, One("films", Asked, Films, "films: [{id: a}]")));
    }

    [Theory]
    [InlineData(2_000, 0)]
    [InlineData(2_001, 2_001)]
    public void A_query_too_large_for_its_answer_is_not_read(int films, int missing)
    {
        var query = "query films($genre: Genre!, $first: Int) { films(genre: $genre, first: $first) { " + string.Join(' ', Enumerable.Repeat("id", 500)) + " } }";

        var places = string.Join(", ", Details(FindingReason.BodyOffContract, One("films", query, Films, "films: [" + string.Join(", ", Enumerable.Repeat("{id: a}", films)) + "]")));

        Assert.Equal(missing, places.Split("title").Length - 1);
    }

    [Theory]
    [InlineData("rated", "query rated($stars: Int!) { rated(stars: $stars) { name } }", "stars: 6", "rated: null", "request.variables.stars")]
    [InlineData("rated", "query rated($stars: Int!) { rated(stars: $stars) { name } }", "", "rated: null", "request.variables")]
    [InlineData("addReview", "mutation addReview { addReview { stars } }", "filmId: 12, review: {stars: 3, comment: null}", "addReview: {stars: 3}", "")]
    [InlineData("addReview", "mutation addReview { addReview { stars } }", "filmId: a, review: {comment: x}", "addReview: {stars: 3}", "request.variables.review.stars")]
    public void The_variables_are_held_against_the_arguments(string operation, string query, string variables, string answer, string places) =>
        Assert.Equal(places, string.Join(", ", Details(FindingReason.BodyOffContract, One(operation, query, variables, answer))));

    // Beyond films-graph: an input of which one field alone is sent, a scalar of the schema, and a field that takes a required argument.
    [Theory]
    [InlineData("v: {a: 1}", "{price: 1}", "")]
    [InlineData("v: {a: 1, b: 2}", "{price: 1}", "request.variables.v")]
    [InlineData("v: {}", "{price: 1}", "request.variables.v")]
    [InlineData("v: {a: 1}, at: {day: 1}", "{price: {cents: 1}}", "")]
    [InlineData("v: {a: 1}", "{}", "data.pick.price")]
    public void The_types_of_the_schema_say_what_is_held(string variables, string answer, string places)
    {
        var schema = FilmsGraph.Schema("pick(v: One!, at: Moment): Priced", types: "input One @oneOf { a: Int b: Int } scalar Moment type Priced { price: Money! in(currency: String!): Int! } scalar Money");

        Assert.Equal(places, string.Join(", ", Check(One("pick", "query pick($v: One!) { pick(v: $v) { price } }", variables, "pick: " + answer), schema).Results()
            .Single(result => result.Check == DeliveryCheck.BodiesConform).Findings.Select(finding => finding.Detail())));
    }

    // The mock refuses a call with a variable it has no value for beside others, but one the query requires is said to complete.
    [Theory]
    [InlineData(FilmsQuery, "genre: DRAMA, first: null", "request.variables.first")]
    [InlineData(FilmsQuery, "genre: DRAMA", "request.variables.first")]
    [InlineData(FilmsQuery, "first: 10", "")]
    [InlineData(FilmsQuery, "genre: null, first: 10", "request.variables.genre")]
    [InlineData(FilmsQuery, "genre: null, first: null", "request.variables.genre, request.variables.first")]
    [InlineData("query films { films { id } }", "", "")]
    [InlineData("query films($genre : Genre) { films(genre: $genre) { id } }", "genre: DRAMA", "")]
    public void A_variable_without_value_blocks_the_delivery(string query, string variables, string places)
    {
        Assert.Equal(places, string.Join(", ", Details(FindingReason.VariableWithoutValue, One("films", query, variables, FilmsAnswer))));
        Assert.Empty(Details(FindingReason.NotAnsweredAsWritten, One("films", query, variables, FilmsAnswer)));
        Assert.True(FindingReason.VariableWithoutValue.Fails());
    }

    [Theory]
    [InlineData("genre: DRAMA, first: 10", "first: 10.0, genre: DRAMA", "a")]
    [InlineData("genre: DRAMA, first: 10", "genre: DRAMA, first: 11", "")]
    public void Of_two_examples_with_the_same_arguments_the_second_is_never_given(string first, string second, string given)
    {
        var both = "  films:\n" + Example("a", FilmsQuery, first, FilmsAnswer) + Example("b", FilmsQuery, second, FilmsAnswer);

        Assert.Equal(given, string.Join(", ", Details(FindingReason.SameArgumentsAsBefore, both)));
        Assert.Empty(Details(FindingReason.VariableWithoutValue, both));
        Assert.True(FindingReason.SameArgumentsAsBefore.Fails());
    }

    [Fact]
    public void Two_operations_may_take_the_same_arguments() =>
        Assert.Empty(Details(FindingReason.SameArgumentsAsBefore, One("film", "query film($id: ID!) { film(id: $id) { id } }", "id: a", "film: {id: a, title: T}")
            + One("node", "query node($id: ID!) { node(id: $id) { __typename id } }", "id: a", "node: {__typename: Director, id: a}")));

    [Fact]
    public void An_answer_in_double_braces_is_named_even_for_an_operation_the_schema_does_not_declare() =>
        Assert.Equal(["response"], Details(FindingReason.NotAnsweredAsWritten, One("lost", "query lost { lost }", "", "lost: '{{ now() }}'")));

    // What Foundry writes for a field that changes is evaluated as it means; anything else would be too, and was not meant.
    [Theory]
    [InlineData("films: '{{ uuid() }}'", "")]
    [InlineData("films: [{id: '{{ now(yyyy-MM-dd) }}'}, '{{ randomString(16) }}']", "")]
    [InlineData("films: '{{ randomString(128) }}'", "")]
    [InlineData("films: '{{ randomString(15) }}'", "response")]
    [InlineData("films: '{{ randomString(129) }}'", "response")]
    [InlineData("films: '{{ uuid() }} '", "response")]
    [InlineData("films: ['{{ now() }}']", "response")]
    [InlineData("films: {'{{ uuid() }}': 1}", "response")]
    [InlineData("films: '{{ uuid() }}'}, errors: [{message: '{{ uuid() }}'}], more: {a: 1", "response")]
    [InlineData("films: 1}, '{{ uuid() }}': {a: 1", "response")]
    [InlineData("films: 1}, extensions: , more: {a: 1", "")]
    public void Only_an_expression_foundry_writes_is_an_answer(string answer, string place) =>
        Assert.Equal(place.Length == 0 ? [] : [place], Details(FindingReason.NotAnsweredAsWritten, One("films", FilmsQuery, Films, answer)));

    [Fact]
    public void An_answer_that_is_no_object_is_read_too() =>
        Assert.Equal(["response"], Details(FindingReason.NotAnsweredAsWritten, One("films", FilmsQuery, Films, "films: 1").Replace("body: {data: { films: 1 } }", "body: '{{ uuid() }}'", StringComparison.Ordinal)));

    // Three examples of the same arguments: each of the last two names the first, the one the mock gives.
    [Fact]
    public void The_first_of_the_examples_with_the_same_arguments_is_the_one_named() =>
        Assert.Equal(["a", "a"], Details(FindingReason.SameArgumentsAsBefore,
            "  films:\n" + Example("a", FilmsQuery, Films, FilmsAnswer) + Example("b", FilmsQuery, Films, FilmsAnswer) + Example("c", FilmsQuery, Films, FilmsAnswer)));

    // The schemas of the operations are built together: a rule the validator cannot read leaves the others judged.
    [Fact]
    public void A_rule_that_is_no_regular_expression_leaves_the_other_operations_checked()
    {
        var schema = FilmsGraph.Schema("bad(code: String @constraint(pattern: \"[\")): Int");

        Assert.Equal(["data.films[0].title"], Check(One("films", FilmsQuery, Films, "films: [{id: a, title: 12}]"), schema).Results()
            .Single(result => result.Check == DeliveryCheck.BodiesConform).Findings.Select(finding => finding.Detail()));
    }

    // Built apart, the schemas of 800 operations over 40 types take three times the memory: bytes, which another test running beside does not change, tell it.
    [Fact]
    public void The_checks_of_hundreds_of_operations_over_the_same_types_build_them_once()
    {
        var types = string.Join('\n', Enumerable.Range(0, 40).Select(rank => $"type T{rank} {{ id: ID! a: T{(rank + 1) % 40} b: T{(rank + 3) % 40} c: [T{(rank + 7) % 40}!]! d: Int e: Float }}"));
        var schema = FilmsGraph.Schema(string.Join('\n', Enumerable.Range(0, 800).Select(rank => $"q{rank}(id: ID!): T{rank % 40}")), types: types);
        var examples = string.Concat(Enumerable.Range(0, 800).Select(rank => One("q" + rank, $"query q{rank}($id: ID!) {{ q{rank}(id: $id) {{ id }} }}", "id: a", $"q{rank}: {{id: a, d: x}}")));
        var before = GC.GetAllocatedBytesForCurrentThread();

        var findings = Check(examples, schema).Results().Single(result => result.Check == DeliveryCheck.BodiesConform).Findings;

        Assert.Equal(Enumerable.Range(0, 800).Select(rank => $"data.q{rank}.d"), findings.Select(finding => finding.Detail()));
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 900_000_000);
    }

    [Fact]
    public void An_operation_the_schema_does_not_declare_or_the_mock_does_not_serve_is_named() =>
        Assert.Equal(["QUERY film", "lost"], Check(One("lost", "query lost { lost }", "", "lost: 1") + One("QUERY film", "query film { film }", "", "film: null")).Results()
            .Single(result => result.Check == DeliveryCheck.OperationKeysConform).Findings.Select(finding => finding.Detail()).Order(StringComparer.Ordinal));

    [Fact]
    public void A_body_a_person_wrote_as_the_text_of_its_json_is_named_as_for_rest() =>
        Assert.Equal(["request.body, body"], Details(FindingReason.BodyOffContract, """
              films:
                a:
                  request:
                    body: '{"query": "query films($genre: Genre!) { films(genre: $genre) { id } }", "variables": {"genre": "WESTERN"}}'
                  response:
                    mediaType: application/json
                    body: '{"data": {"films": []}}'

            """));

    [Fact]
    public void The_status_of_an_example_is_told_under_the_key_of_its_operation()
    {
        var statuses = new ApiExamplesStatuses().Of(new ProposedFiles([File(One("addReview", "mutation addReview { addReview { stars } }", "", "addReview: null"))]));

        var delivered = new DeliveredExample(new ExampleSubject(ApiIdentity.Of("films-graph", "1.0.0"), new ReviewItemKey(new OperationKey("MUTATION addReview"), new ItemName("a"))),
            new ExampleReview(new ExampleProduction("nominal", new ValueOrigins(new[] { OriginKind.Contract }.ToValueList())), new Reviewer("ines")));
        Assert.Equal("200", statuses.Answered(delivered).Review.Production.Status);
    }

    private static IEnumerable<string> Details(FindingReason reason, string operations) =>
        Check(operations).Results().Single(result => result.Check == DeliveryCheck.BodiesConform).Findings.Where(finding => finding.Reason == reason).Select(finding => finding.Detail());

    private static CheckReport Check(string operations) => Check(operations, FilmsGraph.Schema());

    private static CheckReport Check(string operations, ContractDocument schema)
    {
        return new ParsedDeliveryChecks().Check(new DeliveryCandidate(new DeliveryContent(new ProposedContent(
                new ProposalSubject(ApiIdentity.Of("films-graph", "1.0.0"), new FileStem("films-graph-1.0.0")), new ProposedFiles([File(operations)]), new CoverageReport([])),
            new PullRequestText("foundry: examples", string.Empty)), new SourceContract(schema.Name, schema.Content)));
    }

    private static string One(string operation, string query, string variables, string answer) => "  " + operation + ":\n" + Example("a", query, variables, answer);

    private static string Example(string name, string query, string variables, string answer) => $$"""
            {{name}}:
              request:
                body:
                  query: "{{query}}"
        {{(variables.Length == 0 ? string.Empty : "          variables: {" + variables + "}\n")}}      response:
                status: "200"
                mediaType: application/json
                body: {data: { {{answer}} } }

        """;

    private static ProposedFile File(string operations) => new("examples/films-graph-1.0.0.examples.yaml",
        "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata: {name: films-graph, version: 1.0.0}\noperations:\n" + operations);
}
