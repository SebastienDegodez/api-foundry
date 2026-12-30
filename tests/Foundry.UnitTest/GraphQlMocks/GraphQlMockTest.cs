using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.GraphQlOperations;

namespace Foundry.UnitTest.GraphQlMocks;

/// <summary>The examples of a GraphQL operation, one rule at a time: the call each gives, what is kept of them, and what a page says of the mock.</summary>
public sealed class GraphQlMockTest
{
    private const string Schema = "type Query { film(id: String): String }";

    private static readonly ApiIdentity Films = ApiIdentity.Of("films-graph", "1.0.0");
    private static readonly Uri Microcks = new("https://mocks.acme.test");
    private static readonly MockAddress Mock = MockAddress.OfGraphQl(Microcks, Films);
    private static readonly CatalogueGraphQlExample Kept = new("un film", "{ film }", "{}", "itself");

    [Theory]
    [InlineData(null, null, """{"query":"{ film }"}""")]
    [InlineData("""{"id":1.50}""", null, """{"query":"{ film }","variables":{"id":1.50}}""")]
    [InlineData(null, "l'été", """{"query":"{ film }","operationName":"l'été"}""")]
    [InlineData("{}", "a", """{"query":"{ film }","operationName":"a","variables":{}}""")]
    public void The_body_of_a_call_holds_what_the_example_sends_and_nothing_more(string? variables, string? operation, string body) =>
        Assert.Equal(body, new GraphQlRequest("{ film }", new GraphQlRequestInput(variables, operation)).Body());

    [Theory]
    [InlineData(GraphQlAnswered.Itself, true)]
    [InlineData(GraphQlAnswered.Untold, true)]
    [InlineData(GraphQlAnswered.Another, false)]
    [InlineData(GraphQlAnswered.Nothing, false)]
    public void Only_a_call_the_mock_may_answer_with_its_example_gives_a_command(GraphQlAnswered answered, bool given) => Assert.Equal(
        given ? "curl -X POST 'https://mocks.acme.test/graphql/films-graph/1.0.0' \\\n  -H 'Content-Type: application/json' \\\n  --data-raw '{\"query\":\"{ film }\"}'" : null,
        new GraphQlExampleCall(new GraphQlRequest("{ film }", new GraphQlRequestInput(null, null)), answered).CurlTo(Mock));

    [Fact]
    public void A_command_needs_the_address_of_the_mock() =>
        Assert.Throws<ArgumentNullException>(() => new GraphQlExampleCall(new GraphQlRequest("{ film }", new GraphQlRequestInput(null, null)), GraphQlAnswered.Itself).CurlTo(null!));

    [Theory]
    [InlineData("arguments", GraphQlDispatch.Arguments)]
    [InlineData("first", GraphQlDispatch.First)]
    [InlineData("rule", GraphQlDispatch.Rule)]
    [InlineData("tomorrow", GraphQlDispatch.Rule)]
    public void A_way_to_choose_is_read_back_by_its_word_and_an_unknown_one_is_a_rule(string word, GraphQlDispatch dispatch) =>
        Assert.Equal(dispatch, MockOf(new CatalogueGraphQlMock("QUERY film", word, []))!.Dispatch);

    [Theory]
    [InlineData("itself", GraphQlAnswered.Itself)]
    [InlineData("another", GraphQlAnswered.Another)]
    [InlineData("nothing", GraphQlAnswered.Nothing)]
    [InlineData("untold", GraphQlAnswered.Untold)]
    [InlineData("tomorrow", GraphQlAnswered.Untold)]
    public void An_answer_is_read_back_by_its_word_and_an_unknown_one_is_not_told(string word, GraphQlAnswered answered) =>
        Assert.Equal(answered, Assert.Single(MockOf(Held(Kept with { Answered = word }))!.Examples).Answered);

    [Fact]
    public void An_example_is_shown_as_it_is_kept()
    {
        var example = Assert.Single(MockOf(Held(new CatalogueGraphQlExample("un film", "query a { film }", """{"data":{}}""", "another") { Variables = """{"id":1}""", OperationName = "a", Given = "premier" }))!.Examples);

        Assert.Equal(("un film", "query a { film }", """{"id":1}""", """{"data":{}}""", "premier"), (example.Name, example.Query, example.Variables, example.Response, example.Given));
        Assert.Equal((null, false, "https://mocks.acme.test/#/services/films-graph:1.0.0?operation=film&exchange=un%20film"), (example.Curl, example.Reviewed, example.MicrocksUrl));
        Assert.Contains("\"operationName\":\"a\",\"variables\":{\"id\":1}", Assert.Single(MockOf(Held(Kept with { Variables = """{"id":1}""", OperationName = "a" }))!.Examples).Curl, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("QUERY other")]
    [InlineData("MUTATION film")]
    public void The_mock_of_another_operation_says_nothing_of_this_one(string operation)
    {
        Assert.Null(MockOf(new CatalogueGraphQlMock(operation, "first", [Kept])));
        Assert.Null(GraphQlMockViewModel.Of(Entry(), "QUERY film", null, Microcks));
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(1, 0, true)]
    [InlineData(0, 1, true)]
    public void The_call_written_from_the_schema_loses_its_command_only_when_the_mock_holds_no_example(int shown, int leftOut, bool kept)
    {
        var mock = MockOf(new CatalogueGraphQlMock("QUERY film", "first", [.. Enumerable.Repeat(Kept, shown)]) { LeftOut = leftOut });

        var page = Sdl.Page(Schema).With(mock);

        Assert.Same(mock, page.Mock);
        Assert.Equal(kept, page.Detail!.Call!.Curl is not null);
        Assert.StartsWith("query film", page.Detail.Call.Query, StringComparison.Ordinal);
    }

    [Fact]
    public void A_page_without_detail_or_without_call_keeps_its_mock()
    {
        var mock = MockOf(new CatalogueGraphQlMock("QUERY film", "first", []));
        var page = Sdl.Page(Schema);

        Assert.Equal((null, mock), ((page with { Detail = null }).With(mock).Detail, (page with { Detail = null }).With(mock).Mock));
        Assert.Null((page with { Detail = page.Detail! with { Call = null } }).With(mock).Detail!.Call);
        Assert.NotNull(page.With(null).Detail!.Call!.Curl);
    }

    [Fact]
    public async Task A_Microcks_that_tells_nothing_of_the_examples_leaves_them_unknown() =>
        Assert.Null(await new GraphQlOfDesign(new Silent()).MocksOfAsync(Films, TestContext.Current.CancellationToken));

    [Fact]
    public void What_is_kept_stays_within_what_a_page_shows_for_the_whole_API()
    {
        GraphQlMockExample Sized(string name, int characters) => new(name, new string('q', characters - name.Length), string.Empty, GraphQlMockAnswer.Itself);
        var kept = PublishedGraphQlMocks.Of([
            new("QUERY a", GraphQlMockChoice.Arguments, [Sized("a", 499_990), Sized("b", 11)]),
            new("QUERY b", GraphQlMockChoice.First, [Sized("c", 10), Sized("d", 1)]),
            new("QUERY c", GraphQlMockChoice.Rule, []),
        ]);

        Assert.Equal([("arguments", "a", 1), ("first", "c", 1), ("rule", "", 0)], kept.Select(mock => (mock.Dispatch, string.Concat(mock.Examples.Select(example => example.Name)), mock.LeftOut)));
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void Every_text_of_an_example_counts(int each, bool fits)
    {
        var text = new string('x', each);
        GraphQlMockExample whole = new(text, text, text, GraphQlMockAnswer.Another) { Variables = text, OperationName = text, Given = text };
        var kept = PublishedGraphQlMocks.Of([new("QUERY a", GraphQlMockChoice.First, [new("", new string('q', 499_988), "", GraphQlMockAnswer.Untold), whole])]);

        Assert.Equal(fits ? 2 : 1, kept[0].Examples.Count);
        if (fits)
        {
            Assert.Equal(new CatalogueGraphQlExample(text, text, text, "another") { Variables = text, OperationName = text, Given = text }, kept[0].Examples[1]);
        }
    }

    [Fact]
    public void An_unknown_word_of_Test_design_is_never_kept()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PublishedGraphQlMocks.Of([new("QUERY a", (GraphQlMockChoice)9, [])]));
        Assert.Throws<ArgumentOutOfRangeException>(() => PublishedGraphQlMocks.Of([new("QUERY a", GraphQlMockChoice.First, [new("a", "", "", (GraphQlMockAnswer)9)])]));
    }

    private static CatalogueGraphQlMock Held(CatalogueGraphQlExample example) => new("QUERY film", "arguments", [example]);

    private static GraphQlMockViewModel? MockOf(CatalogueGraphQlMock mock) => GraphQlMockViewModel.Of(Entry(), "QUERY film", CatalogueGraphQl.Unreadable with { Mocks = [mock] }, Microcks);

    private static CatalogueEntry Entry() => new(new ServedApi(Films, ApiProtocol.GraphQl), new ApiImport(ApiOwner.Of([new TeamSpaceId("movies-team")]), new ImportDate(null)));

    private sealed class Silent : IMicrocksGraphQlGateway
    {
        public ValueTask<IReadOnlyList<string>> GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<string>>([]);

        public ValueTask<Foundry.Domain.Design.ContractDocument?> GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<Foundry.Domain.Design.ContractDocument?>(null);
    }
}
