using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ChannelContexts;
using Foundry.UnitTest.GraphQlOperations;

namespace Foundry.UnitTest.GraphQlContexts;

/// <summary>The Markdown of an operation of a GraphQL API and of the list of them, by the keys of their labels: each line, and what is written when something is missing.</summary>
public sealed class GraphQlMarkdownTest
{
    private static readonly ApiIdentity Films = ApiIdentity.Of("films-graph", "1.0.0");
    private static readonly GraphQlFieldsViewModel NoField = new([], 0);
    private static readonly GraphQlTypesViewModel NoType = new([], 0);
    private static readonly GraphQlOperationDetailViewModel Bare = new(new("film", "Film", true), NoField, NoType, NoType, null);
    private static readonly GraphQlMockViewModel Silent = new(GraphQlDispatch.First, [], 0);

    [Fact]
    public void An_operation_of_which_the_schema_says_the_least_is_written_whole() => Assert.Equal(
        "## operation.context.operation\n\nT\n\n```text\nQUERY film\n```\n\n"
        + "## ui.graphql.sent\n\nui.graphql.sent.none\n\n"
        + "## ui.graphql.received\n\nT\n\n```text\nFilm · ui.graphql.nullable\n```\n\n"
        + "## ui.graphql.examples\n\nui.graphql.examples.none\n\n"
        + "## ui.graphql.call\n\nui.graphql.call.none\n", Written(Bare, Silent));

    [Fact]
    public void A_field_holds_in_one_line_and_what_the_schema_says_of_it_follows_set_back()
    {
        var field = new GraphQlFieldViewModel("lang", "[Lang!]!", false)
        {
            Description = "La langue\nid · ID!",
            Deprecation = "vieux\r\nfaux",
            Default = "[FR]",
            Arguments = ["a: Int", "b: Int = 1"],
            TypeDescription = "Un\u2028type",
            Values = [new("FR", "français", false), new("DE", null, true)],
            OneOf = ["A", "B"],
        };

        Assert.Equal(
        [
            "lang · ui.operations.meaning.deprecated · [Lang!]! · ui.graphql.required",
            "  operation.context.line(ui.operations.meaning.description; La langue\n    id · ID!)",
            "  ui.graphql.deprecation.reason(vieux\n    faux)",
            "  ui.operations.meaning.default([FR])",
            "  ui.graphql.meaning(Lang; Un\n    type)",
            "  ui.graphql.values(FR, ui.graphql.value.deprecated(DE))",
            "  ui.graphql.meaning(FR; français)",
            "  ui.graphql.oneOf(A, B)",
            "  ui.graphql.arguments(a: Int, b: Int = 1)",
        ], Lines(field));
    }

    [Theory]
    [InlineData(null, "f · Int · ui.graphql.nullable")]
    [InlineData("", "f · ui.operations.meaning.deprecated · Int · ui.graphql.nullable")]
    public void A_field_of_which_the_schema_says_nothing_is_one_line(string? deprecation, string line) =>
        Assert.Equal([line], Lines(new("f", "Int", true) { Deprecation = deprecation }));

    [Theory]
    [InlineData("", "graphql.context.deprecation.unsaid\n\n")]
    [InlineData("vieux", "T\n\n```text\nvieux\n```\n\n")]
    public void A_deprecated_operation_says_why_or_that_nobody_says_it(string reason, string said) => Assert.Contains(
        "operation.context.description\n\nT\n\n```text\nUn film\n```\n\nui.operations.meaning.deprecated\n\n" + said + "## ui.graphql.sent",
        Written(Bare with { Result = Bare.Result with { Description = "Un film", Deprecation = reason } }, Silent), StringComparison.Ordinal);

    [Fact]
    public void What_Foundry_left_out_is_counted_where_it_is_missing()
    {
        var written = Written(Bare with { Arguments = new([new("id", "ID", true)], 1), Inputs = new([Type("In", 2)], 3), Types = new([Type("Film", 0)], 4) }, Silent);

        Assert.Contains(
            "```text\nid · ID · ui.graphql.nullable\n```\n\nui.graphql.leftOut(1)\n\n"
            + "### ui.graphql.inputs\n\nT\n\n```text\nui.graphql.fieldsOf(In)\n  operation.context.line(ui.operations.meaning.description; dit In)\nf · Int · ui.graphql.nullable\n```\n\nui.graphql.leftOut(2)\n\nui.graphql.leftOut(3)\n\n"
            + "## ui.graphql.received", written, StringComparison.Ordinal);
        Assert.Contains("```text\nui.graphql.fieldsOf(Film)\n  operation.context.line(ui.operations.meaning.description; dit Film)\nf · Int · ui.graphql.nullable\n```\n\nui.graphql.leftOut(4)\n\n## ", written, StringComparison.Ordinal);
    }

    [Fact]
    public void From_the_first_type_too_long_each_type_but_the_main_one_and_each_example_is_named_alone()
    {
        var written = Written(
            Bare with { Inputs = new([Type("In", 0), Type("Long", 0) with { Description = new string('x', AgentAnswerCap.Most) }], 0), Types = new([Type("Film", 0), Type("Autre", 0), Type("Encore", 0)], 0) },
            Silent with { Examples = [Example("court"), Example("fermé") with { ReadableByAgents = false }] });

        Assert.Contains("dit In)\nf · Int · ui.graphql.nullable\n```\n\nT\n\n```text\nui.graphql.fieldsOf(Long)\n```\n\ngraphql.context.types.cut.one(1)\n\n", written, StringComparison.Ordinal);
        Assert.Contains("dit Film)\nf · Int · ui.graphql.nullable\n```\n\nT\n\n```text\nui.graphql.fieldsOf(Autre)\nui.graphql.fieldsOf(Encore)\n```\n\ngraphql.context.types.cut.many(2)\n\n", written, StringComparison.Ordinal);
        Assert.Contains("```text\ncourt\nui.channels.examples.notReviewed\nui.graphql.answered.itself\n```\n\nT\n\n```text\nfermé\n", written, StringComparison.Ordinal);
        Assert.Contains("operation.context.example.withheld\n\noperation.context.example.cut.one(1)\n\n## ui.graphql.call", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, 1, AgentAnswerCap.Most);
    }

    [Fact]
    public void A_main_type_too_long_loses_its_descriptions_alone()
    {
        var fields = Many(300, field => new("f" + field, "Lang", true) { Description = new string('d', 200), Deprecation = "vieux", TypeDescription = "dit Lang", Values = [new("FR", "dit FR", false)] });
        var written = Written(Bare with { Types = new([new("Film", "dit Film", new(fields, 2))], 0) }, Silent);

        Assert.Contains("```text\nui.graphql.fieldsOf(Film)\nf0 · ui.operations.meaning.deprecated · Lang · ui.graphql.nullable\n  ui.graphql.values(FR)\nf1 · ui.operations.meaning.deprecated · Lang · ui.graphql.nullable\n  operation.context.type.elsewhere(Lang)\nf2 ", written, StringComparison.Ordinal);
        Assert.Contains("f299 · ui.operations.meaning.deprecated · Lang · ui.graphql.nullable\n  operation.context.type.elsewhere(Lang)\n```\n\ngraphql.context.descriptions.cut\n\nui.graphql.leftOut(2)\n\n## ui.graphql.examples", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, 1, AgentAnswerCap.Most);
    }

    [Fact]
    public void A_main_type_still_too_long_loses_its_last_fields_and_nothing_it_does_not_have()
    {
        var written = Written(Bare with { Types = new([new("Film", null, new(Many(1000, field => new($"f{field}_{new string('n', 90)}", "Int", true)), 5))], 0) }, Silent);

        var given = Regex.Count(written, "^f\\d+_n+ · Int", RegexOptions.Multiline);
        Assert.Contains($"\n```\n\nui.graphql.leftOut({1005 - given})\n\n## ui.graphql.examples", written, StringComparison.Ordinal);
        Assert.Contains($"\nf{given - 1}_", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, AgentAnswerCap.Most - 1_000, AgentAnswerCap.Most);
    }

    [Theory]
    [InlineData("description")]
    [InlineData("deprecation")]
    [InlineData("type")]
    [InlineData("value")]
    [InlineData("head")]
    public void Descriptions_left_out_are_said_so_whatever_they_describe(string described)
    {
        var said = new string('d', AgentAnswerCap.Most);
        var field = new GraphQlFieldViewModel("f", "Lang", true)
        {
            Description = described == "description" ? said : null,
            Deprecation = described == "deprecation" ? said : null,
            TypeDescription = described == "type" ? said : null,
            Values = [new("FR", described == "value" ? said : null, false)],
        };

        var written = Written(Bare with { Types = new([new("Film", described == "head" ? said : null, new([field], 0))], 0) }, Silent);

        Assert.Contains("  ui.graphql.values(FR)\n```\n\ngraphql.context.descriptions.cut\n\n## ui.graphql.examples", written, StringComparison.Ordinal);
    }

    [Fact]
    public void Long_lists_of_a_type_still_too_long_keep_their_start()
    {
        var names = Enumerable.Range(0, 5000).Select(name => $"n{name:0000}abcd").ToList();
        var written = Written(Bare with
        {
            Types = new([new("Film", null, new(
        [
            new("a", "Lang", true) { Values = [.. names.Select(name => new GraphQlValueViewModel(name, null, false))] },
            new("b", "Either", true) { OneOf = names },
            new("c", "Int", true) { Arguments = names, Default = new string('x', 499) + "\U0001F600" },
            new("d", "Int", true) { Arguments = ["court"], Default = new string('y', 500) },
        ], 0))], 0)
        }, Silent);

        var start = string.Join(", ", names.Take(55)) + ", …";
        Assert.Contains(
            $"a · Lang · ui.graphql.nullable\n  ui.graphql.values({start})\nb · Either · ui.graphql.nullable\n  ui.graphql.oneOf({start})\nc · Int · ui.graphql.nullable\n  ui.operations.meaning.default({new string('x', 499)}…)\n  ui.graphql.arguments({start})\n"
            + $"d · Int · ui.graphql.nullable\n  ui.operations.meaning.default({new string('y', 500)})\n  ui.graphql.arguments(court)\n```\n\ngraphql.context.lists.cut\n\n## ui.graphql.examples", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("values")]
    [InlineData("types")]
    [InlineData("arguments")]
    [InlineData("default")]
    public void A_long_list_cut_is_said_so_whatever_it_lists(string listed)
    {
        IReadOnlyList<string> names = [.. Enumerable.Range(0, 5000).Select(name => $"n{name:0000}abcd")];
        var field = new GraphQlFieldViewModel("f", "Lang", true)
        {
            Values = listed == "values" ? [.. names.Select(name => new GraphQlValueViewModel(name, null, false))] : [],
            OneOf = listed == "types" ? names : [],
            Arguments = listed == "arguments" ? names : [],
            Default = listed == "default" ? new string('x', AgentAnswerCap.Most) : null,
        };

        Assert.Contains("…)\n```\n\ngraphql.context.lists.cut\n\n## ui.graphql.examples", Written(Bare with { Types = new([new("Film", null, new([field], 0))], 0) }, Silent), StringComparison.Ordinal);
    }

    [Fact]
    public void An_enumeration_is_given_once_across_the_arguments_the_result_the_input_types_and_the_types()
    {
        var lang = new GraphQlFieldViewModel("l", "[Lang!]", true) { Values = [new("FR", null, false)] };
        var type = new GraphQlTypeViewModel("Film", null, new([lang], 0));
        var written = Written(new(lang with { Type = "Lang" }, new([lang], 0), new([type], 0), new([type, type], 0), null), Silent);

        Assert.Equal((1, 4), (Regex.Count(written, "graphql.values"), Regex.Count(written, Regex.Escape("operation.context.type.elsewhere(Lang)"))));
    }

    [Fact]
    public void Input_types_leave_the_main_type_half_of_the_room_when_it_needs_it()
    {
        static GraphQlTypeViewModel Of(string name, int characters) => new(name, new string('d', characters), new([new("f", "Int", true)], 0));

        var needed = Written(Bare with { Inputs = new([Of("In", 25_000)], 0), Types = new([Of("Film", 30_000)], 0) }, Silent);
        var spared = Written(Bare with { Inputs = new([Of("In", 25_000)], 0), Types = new([Of("Film", 5_000)], 0) }, Silent);

        Assert.Contains("```text\nui.graphql.fieldsOf(In)\n```\n\ngraphql.context.types.cut.one(1)", needed, StringComparison.Ordinal);
        Assert.Contains(new string('d', 30_000), needed, StringComparison.Ordinal);
        Assert.Contains(new string('d', 25_000), spared, StringComparison.Ordinal);
        Assert.Contains(new string('d', 5_000) + ")\nf · Int", spared, StringComparison.Ordinal);
    }

    [Fact]
    public void Around_the_types_an_answer_too_long_keeps_each_part_to_its_share()
    {
        var values = Enumerable.Range(0, 3000).Select(value => new GraphQlValueViewModel($"n{value:0000}abcd", "dit", false)).ToList();
        var written = Written(
            new(
                new("film", "Lang", true) { Description = new string('p', 30_000), Deprecation = new string('r', 5_000), Values = values },
                new(Many(1000, field => new("a" + field, "Int", true) { Description = "dit" }), 0),
                NoType,
                new([Type("Film", 0), Type(new string('N', 101), 0) with { Description = new string('x', AgentAnswerCap.Most) }], 0),
                new(new string('q', 4_000), new string('v', 2_000), "curl")),
            Silent with { Examples = [.. Enumerable.Range(0, 50).Select(example => Example($"e{example}_{new string('n', 200)}"))] });

        Assert.Contains("\n" + new string('p', 2_000) + "…\n```\n\ngraphql.context.text.cut\n\nui.operations.meaning.deprecated", written, StringComparison.Ordinal);
        Assert.Contains("\n" + new string('r', 1_000) + "…\n```\n\ngraphql.context.text.cut\n\n## ui.graphql.sent", written, StringComparison.Ordinal);
        Assert.InRange(Between("## ui.graphql.sent\n\n", "## ui.graphql.received", written).Length, 7_900, 8_000);
        Assert.Contains("abcd, …)\n```\n\ngraphql.context.descriptions.cut\n\ngraphql.context.lists.cut\n\n", Between("## ui.graphql.received\n\n", "ui.graphql.fieldsOf(Film)", written), StringComparison.Ordinal);
        Assert.Contains($"dit Film)\nf · Int · ui.graphql.nullable\n```\n\nT\n\n```text\nui.graphql.fieldsOf({new string('N', 100)}…)\n```", written, StringComparison.Ordinal);
        var named = Regex.Count(written, "^e\\d+_", RegexOptions.Multiline);
        Assert.InRange(named, 15, 49);
        Assert.Contains($"operation.context.example.cut.many({named})\n\nui.channels.examples.leftOut.many({50 - named})\n\n", written, StringComparison.Ordinal);
        Assert.EndsWith(new string('v', 2_000) + "\n```\n\noperation.context.call.cut\n", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, 1, AgentAnswerCap.Most);
    }

    [Theory]
    [InlineData("Lang")]
    [InlineData("Either")]
    [InlineData("In0")]
    public void A_schema_whose_names_are_all_the_longest_stays_within_what_an_agent_reads(string given)
    {
        var pad = new string('n', 490);
        string Types(string kind, string name, string value) => Sdl.Many(30, type => $"{kind} {name}{type}{pad} {{ {Sdl.Many(20, field => $"f{field}{pad}: {value}{(type + field + 1) % 30}{pad}")} l: Lang{pad} }}");
        var schema = $"type Query {{ film({Sdl.Many(30, argument => $"a{argument}{pad}: In{argument}{pad} = {{}}")}): {(given == "In0" ? "Out0" : given)}{pad} }}\n"
            + Types("input", "In", "In") + Types("type", "Out", "Out") + $" union Either{pad} = {string.Join('|', Enumerable.Range(0, 30).Select(type => $"Out{type}{pad}"))} enum Lang{pad} {{ {Sdl.Many(40, value => $"\"{pad}\" V{value}{pad}")} }}";

        var written = Written(Sdl.Page(schema) with { Mock = Silent with { Examples = [.. Enumerable.Range(0, 50).Select(example => Example(example + pad))] } }, true);

        Assert.DoesNotContain("ui.graphql.reading", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, 10_000, AgentAnswerCap.Most);
    }

    [Fact]
    public void A_name_too_long_for_its_share_is_counted()
    {
        var name = new string('n', 10_000);
        var written = Written(Bare with { Result = new("film", name, true), Arguments = new([new(name, "Int", true)], 0) }, Silent with { Examples = [Example("un")] });

        Assert.Contains("## ui.graphql.sent\n\nui.graphql.leftOut(1)\n\n## ui.graphql.received\n\nui.graphql.leftOut(1)\n\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void An_example_says_what_the_mock_answers_and_gives_the_texts_it_has()
    {
        var examples = Between("## ui.graphql.examples\n\n", "## ui.graphql.call", Written(Bare, new(GraphQlDispatch.Rule,
            [Example("un\ndeux") with { Reviewed = true, Variables = "{}", Curl = "curl" }, Example("autre") with { Answered = GraphQlAnswered.Another, Given = "un\nfaux" }], 2)));

        Assert.Equal(
            "ui.graphql.mock.rule\n\nui.graphql.mock.fields\n\n"
            + "T\n\n```text\nun deux\nui.channels.examples.reviewed\nui.graphql.answered.itself\n```\n\n"
            + "ui.graphql.examples.query\n\nT\n\n```text\n{ film }\n```\n\nui.graphql.examples.variables\n\nT\n\n```text\n{}\n```\n\nui.graphql.examples.response\n\nT\n\n```text\nRép\n```\n\nui.graphql.examples.curl\n\nT\n\n```text\ncurl\n```\n\n"
            + "T\n\n```text\nautre\nui.channels.examples.notReviewed\nui.graphql.answered.another(un faux)\n```\n\n"
            + "ui.graphql.examples.query\n\nT\n\n```text\n{ film }\n```\n\nui.graphql.examples.response\n\nT\n\n```text\nRép\n```\n\n"
            + "ui.channels.examples.leftOut.many(2)\n\n", examples);
    }

    [Fact]
    public void Examples_not_known_yet_are_said_so_beside_what_the_schema_says() =>
        Assert.Contains("## ui.graphql.examples\n\nui.graphql.examples.awaited\n\n## ui.graphql.call", Written(Bare, null), StringComparison.Ordinal);

    [Theory]
    [InlineData(GraphQlDispatch.Arguments, true, "ui.graphql.call.ofExamples")]
    [InlineData(GraphQlDispatch.Arguments, false, "ui.graphql.call.text")]
    [InlineData(GraphQlDispatch.First, true, "ui.graphql.call.text")]
    public void The_call_sends_to_the_values_of_an_example_only_when_the_mock_knows_no_other_and_one_is_written(GraphQlDispatch dispatch, bool readable, string note)
    {
        var written = Written(Bare with { Call = new("query film", "{}", null) }, new(dispatch, [Example("un") with { ReadableByAgents = readable }], 0));

        Assert.EndsWith($"## ui.graphql.call\n\n{note}\n\nui.graphql.call.query\n\nT\n\n```text\nquery film\n```\n\nui.graphql.call.variables\n\nT\n\n```text\n{{}}\n```\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void What_Foundry_could_not_read_is_said_and_the_examples_stay()
    {
        var unread = new GraphQlOperationViewModel(Films, "QUERY film", GraphQlReading.TooLarge, null);

        Assert.Equal("## operation.context.operation\n\nT\n\n```text\nQUERY film\n```\n\nui.graphql.reading.tooLarge\n", Written(unread, false));
        Assert.EndsWith("ui.graphql.reading.tooLarge\n\n## ui.graphql.examples\n\nui.graphql.examples.none\n", Written(unread with { Mock = Silent }, false), StringComparison.Ordinal);
    }

    [Fact]
    public void The_schema_is_offered_when_it_can_be_downloaded()
    {
        var page = new GraphQlOperationViewModel(Films, "QUERY film", GraphQlReading.Undescribed, null);

        Assert.EndsWith("QUERY film\n```\n\n[ui.api.contract.download](/api/portal/apis/films-graph/contract)\n\nui.graphql.reading.undescribed\n", Written(page, true), StringComparison.Ordinal);
    }

    [Fact]
    public void The_list_gives_the_queries_then_the_mutations_then_the_subscriptions()
    {
        var listed = new GraphQlOperationsViewModel(
            Films, GraphQlReading.Read, [new("MUTATION add", null, false), new("QUERY film", "Un film\nQUERY faux", true), new("QUERY long", new string('x', 201), false)], ["a", "b"]);

        Assert.Equal(
            "### ui.graphql.queries\n\n"
            + "T\n\n```text\nQUERY film\n  Un film\n  QUERY faux\n```\n\nui.operations.meaning.deprecated\n\n[api.context.operation](/api/portal/apis/films-graph/operations/QUERY%20film/context.md)\n\n"
            + $"T\n\n```text\nQUERY long\n  {new string('x', 200)}…\n```\n\n[api.context.operation](/api/portal/apis/films-graph/operations/QUERY%20long/context.md)\n\n"
            + "### ui.graphql.mutations\n\nT\n\n```text\nMUTATION add\n```\n\n[api.context.operation](/api/portal/apis/films-graph/operations/MUTATION%20add/context.md)\n\n"
            + "### ui.graphql.subscriptions\n\nui.graphql.subscriptions.text\n\nT\n\n```text\na\nb\n```\n", List(listed));
    }

    [Fact]
    public void An_API_that_lists_none_says_why() => Assert.Equal("ui.graphql.reading.unserved\n", List(new(Films, GraphQlReading.Unserved, [], [])));

    [Theory]
    [InlineData("technique", true)]
    [InlineData("dictionary", false)]
    [InlineData(null, false)]
    public void An_example_is_open_to_an_agent_by_the_origins_of_its_delivery_and_never_without_one(string? origin, bool open)
    {
        var kept = new CatalogueGraphQl(true, [], []) { Mocks = [new("QUERY film", "first", [new("un", "{ film }", "{}", "itself")])] };
        var delivered = new DeliveredApiExample(new ExampleOfOperation(new OperationKey("QUERY film"), "un"), new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", null), new ValueList<string>([origin ?? string.Empty])), new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", DateTimeOffset.UnixEpoch), DateTimeOffset.UnixEpoch), null)));
        var entry = new CatalogueEntry(new ServedApi(Films, ApiProtocol.GraphQl), new ApiImport(ApiOwner.Common(), new ImportDate(null))).ExaminedAs(ApiExamples.Of(origin is null ? [] : [delivered]));

        Assert.Equal(open, Assert.Single(GraphQlMockViewModel.Of(entry, "QUERY film", kept, null)!.Examples).ReadableByAgents);
    }

    private static GraphQlTypeViewModel Type(string name, int leftOut) => new(name, "dit " + name, new([new("f", "Int", true)], leftOut));

    private static IReadOnlyList<GraphQlFieldViewModel> Many(int count, Func<int, GraphQlFieldViewModel> field) => [.. Enumerable.Range(0, count).Select(field)];

    private static GraphQlExampleViewModel Example(string name) => new(name, "{ film }", null, "Rép", GraphQlAnswered.Itself, null) { ReadableByAgents = true };

    private static IReadOnlyList<string> Lines(GraphQlFieldViewModel field) => [.. GraphQlOperationWords.Field(field, elsewhere: false).Select(line => new LabelKeys().Said(line, Language.French))];

    private static string Written(GraphQlOperationDetailViewModel detail, GraphQlMockViewModel? mock) =>
        Written(new GraphQlOperationViewModel(Films, "QUERY film", GraphQlReading.Read, detail) { Mock = mock }, false);

    /// <summary>What follows the card of the API.</summary>
    private static string Written(GraphQlOperationViewModel operation, bool downloadable)
    {
        var page = new ApiOperationViewModel(Films, ApiOwner.Common(), null, null, false, [], new OperationPageViewModel("QUERY film", "QUERY film", null, [])) { Protocol = "GRAPHQL", Downloadable = downloadable };
        var text = new WriteOperationContextUseCase(new LabelKeys()).Handle(new WriteOperationContextQuery(page, Language.French) { GraphQl = operation });
        return text[text.IndexOf("## operation.context.operation", StringComparison.Ordinal)..];
    }

    /// <summary>What follows the title of the operations of the API.</summary>
    private static string List(GraphQlOperationsViewModel listed)
    {
        var page = new ApiOperationViewModel(Films, ApiOwner.Of([new TeamSpaceId("movies-team")]), null, null, false, [], null) { Protocol = "GRAPHQL" };
        return new WriteApiContextUseCase(new LabelKeys())
            .Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, page, Language.French) { GraphQl = listed })
            .Split("## ui.catalogue.operations\n\n")[1];
    }

    private static string Between(string start, string end, string text) => text.Split(start)[1].Split(end)[0];
}
