using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.AgentCards;

/// <summary>The card of the agent of each API, in the files the replicas share and in the SQLite database of the state: both keep the same.</summary>
public sealed class AgentCardsStoreTest : IDisposable
{
    private static readonly ApiName Claims = new("claims");
    private static readonly KeptAgentCard Kept = new(
        new PublishedAgentCard(FileOf("aa11", 5), new RepositoryText("{\r\n\"name\":\"é\" }", new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero))),
        new RefusedAgentCard(FileOf("bb22", null), [new CardFault("skills", CardExpectation.FilledList), new CardFault("3", CardExpectation.Json)]));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-agent-cards-store-").FullName;
    private readonly List<string> told = [];

    public static TheoryData<bool> Storages => [false, true];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Theory]
    [MemberData(nameof(Storages))]
    public async Task What_a_pass_wrote_is_read_again_whole_for_its_API_alone(bool database)
    {
        var documents = Documents(database);

        await Store(documents).WriteAsync(Claims, Kept, Token);

        Assert.Equal(Kept, await Store(documents).OfAsync(Claims, Token));
        Assert.Equal(KeptAgentCard.None, await Store(documents).OfAsync(new ApiName("rates"), Token));
        var undated = new KeptAgentCard(new PublishedAgentCard(FileOf("aa11", 5), new RepositoryText("{}", null)), null);
        await Store(documents).WriteAsync(Claims, undated, Token);
        Assert.Equal(undated, await Store(documents).OfAsync(Claims, Token));
        Assert.Empty(told);
    }

    [Theory]
    [MemberData(nameof(Storages))]
    public async Task The_cards_published_are_read_together_without_those_refused_nor_unreadable(bool database)
    {
        var documents = Documents(database);
        await Store(documents).WriteAsync(Claims, Kept, Token);
        await Store(documents).WriteAsync(new ApiName("rates"), Kept with { Published = null }, Token);
        await documents.WriteAsync(new ApiName("orders"), "{ torn", Token);

        var published = await Store(documents).PublishedAmongAsync([Claims, new ApiName("rates"), new ApiName("orders"), new ApiName("quotes")], Token);

        Assert.Equal([KeyValuePair.Create(Claims, Kept.Published!)], published);
        Assert.StartsWith("Ignored the unreadable agent card of an API: ", Assert.Single(told), StringComparison.Ordinal);
    }

    // The next pass finds no card kept, so it reads it in the repository again.
    [Theory]
    [InlineData("{ torn")]
    [InlineData("""{"api":"claims","published":{"file":null,"text":"","changedAt":null},"refused":null}""")]
    [InlineData("""{"api":"claims","published":null,"refused":{"file":{"name":"a","blob":"b","size":1},"faults":[{"place":"","expected":"Tomorrow"}]}}""")]
    public async Task A_card_that_cannot_be_read_is_none_and_told(string document)
    {
        var documents = Documents(database: false);
        await documents.WriteAsync(Claims, document, Token);

        Assert.Equal(KeptAgentCard.None, await Store(documents).OfAsync(Claims, Token));
        Assert.StartsWith("Ignored the unreadable agent card of an API: ", Assert.Single(told), StringComparison.Ordinal);
    }

    private static RepositoryFile FileOf(string blob, long? size) => new("agent-card.json", new RepositoryContent(new BlobId(blob), size));

    private AgentCardsStore Store(IApiDocuments documents) => new(documents, told.Add);

    private IApiDocuments Documents(bool database) => database
        ? new ApiDocumentRows(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), AgentCardsStore.Table)
        : new ApiDocumentFiles(folder, AgentCardsStore.Folder);
}
