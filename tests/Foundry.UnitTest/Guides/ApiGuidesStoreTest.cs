using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.Guides;

/// <summary>The guides of each API, in the files the replicas share and in the SQLite database of the state: both keep the same.</summary>
public sealed class ApiGuidesStoreTest : IDisposable
{
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly FolderGuides Kept = new(new ApiGuides(
        [
            new ApiGuide(new RepositoryFile("01-a.md", new RepositoryContent(new BlobId("aa11"), 5)), new RepositoryText("# A\r\n<b>é</b>", new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero))),
            new ApiGuide(new RepositoryFile("02-b.md", new RepositoryContent(new BlobId("bb22"), null)), new RepositoryText("b", null)),
        ],
        new GuidesLeftOut([new RepositoryFile("03-long.md", new RepositoryContent(new BlobId("cc33"), null))], 2)), new GuidesFolder([new KnownFolder(new RepositoryName(Forge.AzureDevOps, "Acme/shop/apis"), "apis/guides")], [new ApiName("acme-ledger")]));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-guides-store-").FullName;
    private readonly List<string> told = [];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task What_a_pass_wrote_is_read_again_whole_for_its_API_alone(bool database)
    {
        var documents = Documents(database);

        await Store(documents).WriteAsync(Payments, Kept, Token);

        Assert.Equal(Kept, await Store(documents).OfAsync(Payments, Token));
        Assert.Equal(FolderGuides.None, await Store(documents).OfAsync(new ApiName("acme-rates"), Token));
        Assert.Empty(told);
    }

    // The next pass finds no guide kept, so it reads them in the repository again.
    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"guides":[null],"tooLong":[],"tooMany":0}""")]
    public async Task Guides_that_cannot_be_read_are_none_and_told(string document)
    {
        var documents = Documents(database: false);
        await documents.WriteAsync(Payments, document, Token);

        Assert.Equal(FolderGuides.None, await Store(documents).OfAsync(Payments, Token));
        Assert.Equal(document == "null" ? 0 : 1, told.Count);
        Assert.All(told, line => Assert.StartsWith("Ignored the unreadable guides of an API: ", line, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Guides_kept_before_the_sharing_APIs_were_are_read_as_shared_with_none()
    {
        var documents = Documents(database: false);
        await documents.WriteAsync(Payments, """{"guides":[],"tooLong":[],"tooMany":1}""", Token);

        Assert.Equal(new FolderGuides(new ApiGuides([], new GuidesLeftOut([], 1)), GuidesFolder.None), await Store(documents).OfAsync(Payments, Token));
        Assert.Empty(told);
    }

    private ApiGuidesStore Store(IApiDocuments documents) => new(documents, told.Add);

    private IApiDocuments Documents(bool database) => database
        ? new ApiDocumentRows(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), ApiGuidesStore.Table)
        : new ApiDocumentFiles(folder, ApiGuidesStore.Folder);
}
