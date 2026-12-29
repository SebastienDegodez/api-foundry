using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.UnitTest.AgentCards;

/// <summary>The card of the agent of each API, in the files the replicas share and in the SQLite database of the state: both keep the same.</summary>
public sealed class AgentCardsStoreTest : IDisposable
{
    private static readonly ApiName Claims = new("claims");
    private static readonly KeptAgentCard Kept = new(
        new PublishedAgentCard(FileOf("aa11", 5), new RepositoryText("{\r\n\"name\":\"é\" }", new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero))),
        new RefusedAgentCard(FileOf("bb22", null), [new CardFault("skills", CardExpectation.FilledList), new CardFault("3", CardExpectation.Json)]));

    /// <summary>A card whose last change is no instant.</summary>
    private const string Undated = """{"published":{"file":{"name":"a","blob":"b","size":1},"text":"{}","changedAt":"2026-12-20"},"refused":null}""";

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

        await Store(documents).WriteAsync(Claims, new FolderAgentCard(Kept, []), Token);

        Assert.Equal(Kept, await Store(documents).OfAsync(Claims, Token));
        Assert.Equal(KeptAgentCard.None, await Store(documents).OfAsync(new ApiName("rates"), Token));
        var undated = new KeptAgentCard(new PublishedAgentCard(FileOf("aa11", 5), new RepositoryText("{}", null)), null);
        await Store(documents).WriteAsync(Claims, new FolderAgentCard(undated, []), Token);
        Assert.Equal(undated, await Store(documents).OfAsync(Claims, Token));
        Assert.Empty(told);
    }

    [Theory]
    [MemberData(nameof(Storages))]
    public async Task The_folders_of_the_contract_are_read_again_with_the_card(bool database)
    {
        var documents = Documents(database);
        var known = new FolderAgentCard(Kept, [new KnownFolder(new RepositoryName(Forge.GitHub, "acme/claims"), "apis"), new KnownFolder(new RepositoryName(Forge.AzureDevOps, "Contoso/Claims/apis"), string.Empty)]);

        await Store(documents).WriteAsync(Claims, known, Token);

        Assert.Equal(known, await Store(documents).InFolderAsync(Claims, Token));
        Assert.Equal(FolderAgentCard.None, await Store(documents).InFolderAsync(new ApiName("rates"), Token));
    }

    // Written before the folders were kept.
    [Fact]
    public async Task A_card_kept_without_the_folders_of_its_contract_is_read_with_none()
    {
        var documents = Documents(database: false);
        await documents.WriteAsync(Claims, """{"published":null,"refused":{"file":{"name":"agent-card.json","blob":"bb","size":1},"faults":[]}}""", Token);

        var kept = await Store(documents).InFolderAsync(Claims, Token);

        Assert.Equal("agent-card.json", kept.Card.Refused?.File.Name);
        Assert.Empty(kept.Folders);
        Assert.Empty(told);
    }

    [Theory]
    [MemberData(nameof(Storages))]
    public async Task The_cards_published_are_read_together_without_those_refused_nor_unreadable(bool database)
    {
        var documents = Documents(database);
        await Store(documents).WriteAsync(Claims, new FolderAgentCard(Kept, []), Token);
        await Store(documents).WriteAsync(new ApiName("rates"), new FolderAgentCard(Kept with { Published = null }, []), Token);
        await documents.WriteAsync(new ApiName("orders"), "{ torn", Token);
        await documents.WriteAsync(new ApiName("payments"), Undated, Token);

        var published = await Store(documents).PublishedAmongAsync([Claims, new ApiName("rates"), new ApiName("orders"), new ApiName("quotes"), new ApiName("payments")], Token);

        Assert.Equal([KeyValuePair.Create(Claims, Kept.Published!)], published);
        Assert.Equal(2, told.Count);
        Assert.All(told, reason => Assert.StartsWith("Ignored the unreadable agent card of an API: ", reason, StringComparison.Ordinal));
    }

    // The search asks for them at each letter typed.
    [Fact]
    public async Task The_cards_published_are_read_again_five_seconds_later_or_for_other_APIs()
    {
        var clock = new FakeTimeProvider();
        var store = new AgentCardsStore(Documents(database: false), told.Add, clock);
        ApiName[] asked = [Claims];
        var before = await store.PublishedAmongAsync(asked, Token);
        await store.WriteAsync(Claims, new FolderAgentCard(Kept, []), Token);

        clock.Advance(AgentCardsStore.KeptAtMost - TimeSpan.FromTicks(1));
        var still = await store.PublishedAmongAsync(asked, Token);
        var others = await store.PublishedAmongAsync([Claims, new ApiName("rates")], Token);
        await store.WriteAsync(Claims, FolderAgentCard.None, Token);
        clock.Advance(AgentCardsStore.KeptAtMost);
        var after = await store.PublishedAmongAsync([Claims, new ApiName("rates")], Token);

        Assert.Same(before, still);
        Assert.Equal([Claims], others.Keys);
        Assert.Empty(after);
    }

    // The next pass finds no card kept, so it reads it in the repository again.
    [Theory]
    [InlineData("{ torn")]
    [InlineData("""{"published":{"file":null,"text":"","changedAt":null},"refused":null}""")]
    [InlineData("""{"published":null,"refused":{"file":{"name":"a","blob":"b","size":1},"faults":[{"place":"","expected":"Tomorrow"}]}}""")]
    [InlineData(Undated)]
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
