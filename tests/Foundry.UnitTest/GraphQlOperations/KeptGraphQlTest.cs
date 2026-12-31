using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.GraphQlOperations;

/// <summary>The schema a pass keeps beside the operations of a GraphQL API: read of Microcks, written, read back by each store, absent of a document written before.</summary>
public sealed class KeptGraphQlTest : IDisposable
{
    private const string Schema = """
        schema { query: Root subscription: S }
        "Tout" type Root { "Un film" film("Lequel" id: ID = "a"): Film search: U one(p: P, c: C): I at: Date }
        type S { added: Film }
        type Film implements I { id: ID! kind: Kind @deprecated }
        interface I { id: ID! }
        union U = Film
        enum Kind { "Le premier" ONE @deprecated(reason: "vieux") TWO }
        input P { a: Int! }
        input C @oneOf { a: Int b: Int }
        scalar Date
        """;

    private static readonly ApiIdentity Films = ApiIdentity.Of("films-graph", "1.0.0");
    private static readonly ApiProtocol GraphQl = new("GRAPHQL");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout");
    private static readonly OperationsTraffic NoTraffic = new(new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero), []);
    private static readonly string[] Served = ["QUERY film", "QUERY gone"];

    private static readonly CatalogueOperationDescription Described =
        new([.. Served.Select(key => new CatalogueOperation(key, null, null, []))]) { GraphQlSchemaHeld = true, GraphQl = Sdl.Kept(Schema) };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-kept-graphql-").FullName;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_store_gives_back_the_schema_it_wrote_and_none_for_another_version(bool files)
    {
        var (store, schemas) = Store(files);
        await store.WriteAsync(Films, Described, NoTraffic, [], Stop);

        Assert.Equivalent(Sdl.Kept(Schema), await schemas.GraphQlOfAsync(Films, Stop), strict: true);
        Assert.Null(await schemas.GraphQlOfAsync(ApiIdentity.Of("films-graph", "2.0.0"), Stop));
        var kept = await store.ReadAsync(Films, Stop);
        Assert.Null(kept!.GraphQl);
        Assert.True(kept.GraphQlSchemaHeld);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Operations_kept_without_their_schema_give_none(bool files)
    {
        var (store, schemas) = Store(files);
        await store.WriteAsync(Films, new CatalogueOperationDescription(Described.Operations), NoTraffic, [], Stop);

        Assert.Null(await schemas.GraphQlOfAsync(Films, Stop));
        Assert.False((await store.ReadAsync(Films, Stop))!.GraphQlSchemaHeld);
    }

    [Fact]
    public void Each_kind_of_type_is_kept_by_its_word_and_read_back()
    {
        var kept = Sdl.Kept(Schema);

        Assert.Equal(
            ["Root object", "S object", "Film object", "I interface", "U union", "Kind enum", "P input", "C oneOfInput", "Date scalar"],
            kept.Types.Select(type => type.Name + " " + type.Kind));
        Assert.Equal(["QUERY Root", "SUBSCRIPTION S"], kept.Roots.Select(root => root.Verb + " " + root.Type));
        Assert.Equal(GraphQlKind.OneOfInput, kept.ToSchema().Types.Named("C")!.Kind());
        Assert.Equal("Tout", kept.ToSchema().Types.Named("Root")!.Description());
    }

    [Fact]
    public void A_kind_kept_by_a_later_version_is_left_out()
    {
        var schema = new CatalogueGraphQl(true, [new("QUERY", "Query"), new("MUTATION", "Gone")], [new("Query", "object") { Fields = [new("film", "New")] }, new("New", "tomorrow")]).ToSchema();

        Assert.Null(schema.Types.Named("New"));
        Assert.Equal(["QUERY film"], schema.Operations().Select(operation => operation.Key()));
        Assert.Empty(schema.Types.Named("Query")!.Names());
        Assert.Null(schema.Named("QUERY other"));
    }

    [Fact]
    public async Task The_list_says_which_operations_are_deprecated_and_describes_none_the_schema_does_not()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Films, Described with { GraphQl = Sdl.Kept("type Query { \"Un film\" film: Int @deprecated }") }, NoTraffic, [], Stop);

        var page = await ListAsync(new CatalogueOf(GraphQl));

        Assert.Equal((Films, GraphQlReading.Read), (page.Api, page.Reading));
        Assert.Equal([new GraphQlOperationLineViewModel("QUERY film", "Un film", true), new("QUERY gone", null, false)], page.Operations);
        Assert.Empty(page.Subscriptions);
    }

    [Fact]
    public async Task Before_the_first_pass_the_list_is_empty_and_says_it_waits()
    {
        var page = await ListAsync(new CatalogueOf(GraphQl));

        Assert.Equal(GraphQlReading.Awaited, page.Reading);
        Assert.Empty(page.Operations);
        Assert.Empty((await Assert.ThrowsAsync<OperationNotFoundException>(() => ReadAsync(new CatalogueOf(GraphQl)))).Known);
    }

    [Fact]
    public async Task Without_Microcks_an_operation_is_read_without_its_command_nor_its_console()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Films, Described, NoTraffic, [], Stop);

        var page = await ReadAsync(new CatalogueOf(GraphQl));

        Assert.Equal((Films, "QUERY film", GraphQlReading.Read, null), (page.Api, page.Operation, page.Reading, page.MicrocksUrl));
        Assert.Null(page.Detail!.Call!.Curl);
    }

    [Theory]
    [InlineData("REST", false)]
    [InlineData("EVENT", false)]
    [InlineData("GRAPHQL", true)]
    [InlineData(null, false)]
    public async Task An_API_that_is_no_GraphQL_one_in_force_is_not_known(string? protocol, bool proposed)
    {
        var catalogue = new CatalogueOf(protocol is null ? null : new ApiProtocol(protocol), proposed);

        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => ReadAsync(catalogue));
        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => ListAsync(catalogue));
    }

    [Theory]
    [InlineData("GRAPHQL", true, true)]
    [InlineData("GRAPHQL", false, false)]
    [InlineData("REST", false, true)]
    public async Task The_schema_is_offered_once_a_pass_held_it(string protocol, bool held, bool offered)
    {
        await new FileApiOperationsStore(directory).WriteAsync(Films, Described with { GraphQlSchemaHeld = held }, NoTraffic, [], Stop);

        Assert.Equal(offered, (await ApiPageAsync(protocol)).Downloadable);
    }

    [Fact]
    public async Task The_context_for_an_agent_offers_no_schema_Microcks_does_not_hold()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Films, Described with { GraphQlSchemaHeld = false }, NoTraffic, [], Stop);

        var page = await ApiPageAsync("GRAPHQL", "QUERY film");
        var context = new WriteOperationContextUseCase(new Foundry.Infrastructure.Messages.MessagesOperationContextWording()).Handle(new WriteOperationContextQuery(page, Language.French));

        Assert.Contains("lisez-le dans le schéma", context, StringComparison.Ordinal);
        Assert.DoesNotContain("/contract)", context, StringComparison.Ordinal);
    }

    [Fact]
    public async Task With_neither_operation_nor_schema_nothing_is_described() => Assert.Null(await Texts(new Microcks([], null, false)).GraphQlOperationsAsync(Films, Stop));

    [Theory]
    [InlineData("type Subscription { added: Int }", GraphQlReading.Unserved, 1)]
    [InlineData("openapi: 3.1.0", GraphQlReading.Unreadable, 0)]
    public async Task A_schema_without_operation_served_is_kept_and_the_page_says_why_it_lists_none(string schema, GraphQlReading reading, int subscriptions)
    {
        var described = await Texts(new Microcks([], schema, false)).GraphQlOperationsAsync(Films, Stop);
        await new FileApiOperationsStore(directory).WriteAsync(Films, described!, NoTraffic, [], Stop);

        var page = await ListAsync(new CatalogueOf(GraphQl));

        Assert.Equal((reading, subscriptions), (page.Reading, page.Subscriptions.Count));
        Assert.Empty(page.Operations);
        Assert.True((await ApiPageAsync("GRAPHQL")).Downloadable);
    }

    [Fact]
    public async Task Microcks_not_answering_for_the_schema_is_the_catalogue_s_refusal()
    {
        var microcks = new Microcks(Served, null, true);

        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(async () => await Texts(microcks).GraphQlOperationsAsync(Films, Stop));
        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(async () => await new GraphQlSchemaTexts(new GraphQlOfDesign(microcks)).SchemaOfAsync(Films, Stop));
    }

    [Theory]
    [InlineData(Schema, true, true)]
    [InlineData("openapi: 3.1.0", true, false)]
    [InlineData(null, false, false)]
    public async Task The_operations_come_with_the_schema_and_never_with_a_text_to_score(string? held, bool said, bool readable)
    {
        var described = await Texts(new Microcks(Served, held, false)).GraphQlOperationsAsync(Films, Stop);

        Assert.Equal(Served, described!.Operations.Select(operation => operation.Key));
        Assert.Equal((said, readable, null), (described.GraphQlSchemaHeld, described.GraphQl!.Readable, described.Text));
    }

    [Fact]
    public async Task A_schema_Microcks_does_not_hold_is_no_file()
    {
        Assert.Null(await new GraphQlSchemaTexts(new GraphQlOfDesign(new Microcks(Served, null, false))).SchemaOfAsync(Films, Stop));
        Assert.Equal(Schema, (await new GraphQlSchemaTexts(new GraphQlOfDesign(new Microcks(Served, Schema, false))).SchemaOfAsync(Films, Stop))!.Content);
    }

    [Fact]
    public async Task A_schema_is_downloaded_as_GraphQL_whatever_it_starts_with_and_refused_when_Microcks_holds_none()
    {
        var file = await DownloadAsync("{ film }");

        Assert.Equal(("films-graph-1.0.0.graphql", "{ film }", true, false), (file.Name, file.Text, file.GraphQl, file.Json));
        Assert.False(DownloadedContract.Of(Films, "openapi: 3.1.0").GraphQl);
        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(() => DownloadAsync(null));
    }

    [Fact]
    public async Task The_other_texts_are_those_read_without_it()
    {
        var texts = Texts(new Microcks([], null, true));

        Assert.Null(await texts.TextOfAsync(Films, Stop));
        Assert.Null(await texts.EventOperationsAsync(Films, Stop));
        Assert.Null(await texts.OperationsAsync("rien", Stop));
        Assert.Null(await ((IApiContractTextsGateway)new NothingRead()).GraphQlOperationsAsync(Films, Stop));
    }

    private static TextsWithGraphQl Texts(Microcks microcks) =>
        new(new NothingRead(), new GraphQlOfDesign(microcks), new ContractGraphQlDescriptions(new GraphQlSchemaDescriptions()));

    private static Task<DownloadedContract> DownloadAsync(string? schema)
    {
        var microcks = new Microcks(Served, schema, false);
        return new DownloadContractUseCase(new CatalogueOf(GraphQl), Texts(microcks), new NoOtherContractTexts(), new GraphQlSchemaTexts(new GraphQlOfDesign(microcks)), Karim)
            .HandleAsync(new DownloadContractQuery(Films.Name), Stop);
    }

    private Task<GraphQlOperationsViewModel> ListAsync(CatalogueOf catalogue)
    {
        var operations = new FileApiOperationsStore(directory);
        return new ListGraphQlOperationsUseCase(catalogue, operations, operations, Karim).HandleAsync(new ListGraphQlOperationsQuery(Films.Name), Stop);
    }

    private Task<GraphQlOperationViewModel> ReadAsync(CatalogueOf catalogue)
    {
        var operations = new FileApiOperationsStore(directory);
        return new ReadGraphQlOperationUseCase(catalogue, operations, operations, null, Karim).HandleAsync(new ReadGraphQlOperationQuery(Films.Name, "QUERY film"), Stop);
    }

    private Task<ApiOperationViewModel> ApiPageAsync(string protocol, string? operation = null) =>
        new ReadApiOperationUseCase(new CatalogueOf(new ApiProtocol(protocol)), new FileApiOperationsStore(directory),
            new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System), new Uri("https://mocks.acme.test"), Karim)
            .HandleAsync(new ReadApiOperationQuery(Films.Name, operation), Stop);

    private (IApiOperationsStoreGateway Store, IKeptGraphQlGateway Schemas) Store(bool files)
    {
        if (files)
        {
            var kept = new FileApiOperationsStore(directory);
            return (kept, kept);
        }

        var rows = new SqliteApiOperationsStore(new SqliteStateDatabase(SqliteSchema.AppliedIn(directory)));
        return (rows, rows);
    }

    /// <summary>A Microcks that serves these operations and holds this schema, or stops answering once it is asked for it.</summary>
    private sealed class Microcks(IReadOnlyList<string> served, string? schema, bool silent) : IMicrocksGraphQlGateway
    {
        public ValueTask<IReadOnlyList<string>> GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(served);

        public ValueTask<ContractDocument?> GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            silent ? ValueTask.FromException<ContractDocument?>(new MicrocksUnavailableException()) : ValueTask.FromResult(schema is null ? null : new ContractDocument("films.graphql", schema));
    }

    private sealed class NothingRead : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(null);

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => ValueTask.FromResult<CatalogueOperationDescription?>(null);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<CatalogueOperationDescription?>(null);
    }

    /// <summary>A catalogue of films-graph alone, served with this protocol, without contract when it is proposed; none written yet when there is none.</summary>
    private sealed class CatalogueOf(ApiProtocol? protocol, bool proposed = false) : IKeptCatalogueGateway
    {
        private static readonly DateTimeOffset Pass = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
        private static readonly ApiOwner Movies = ApiOwner.Of([new TeamSpaceId("movies-team")]);
        private static readonly ContractProposal Proposal = new(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(Pass, null)), new ProposedShape([]));

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(protocol is null ? null : InternalCatalogue.Of(
            [proposed ? CatalogueEntry.WithoutContract(new ServedApi(Films, protocol), Movies, Proposal) : new CatalogueEntry(new ServedApi(Films, protocol), new ApiImport(Movies, new ImportDate(null)))], Pass));

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(new Dictionary<ApiName, VisibilityDecisions>()));
    }
}
