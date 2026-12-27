using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contributions;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What is added to each API, in the files the replicas share and in the SQLite database of the state: both keep the same.</summary>
public sealed class ContributionStoresTest : IDisposable
{
    private static readonly DateTimeOffset At = new(2026, 12, 27, 10, 10, 0, TimeSpan.Zero);
    private static readonly ApiName Claims = new("../claims / v1");
    private static readonly ApiName Quotes = new("Quotes");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-contributions-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task What_is_added_and_why_it_moved_is_read_as_written_and_replaces_the_one_before(string mode)
    {
        await Store(mode).WriteAsync(Claims, ContributionHistory.StartedBy(Mock(5)), Stop);
        await Store(mode).WriteAsync(Quotes, ContributionHistory.StartedBy(Mock(0)), Stop);
        await Store(mode).WriteAsync(Claims, ContributionHistory.StartedBy(Mock(5)).Then(Mock(10), At), Stop);

        var kept = (await Store(mode).OfAsync(Claims, Stop))!;

        Assert.Equal([new NeedPoints("mock", new Points(10, 10)), new NeedPoints("owner", new Points(5, 5))], kept.Last.Needs);
        var move = Assert.Single(kept.Moves);
        Assert.Equal((At, new PointsChange(new Points(10, 15), new Points(15, 15))), (move.At, move.Change.Total));
        Assert.Equal([new NeedMove("mock", new PointsChange(new Points(5, 10), new Points(10, 10)))], move.Change.Needs);
        Assert.Null(await Store(mode).OfAsync(new ApiName("Unknown"), Stop));
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_ones_asked_are_read_at_once_without_the_unreadable_ones(string mode)
    {
        await Store(mode).WriteAsync(Claims, ContributionHistory.StartedBy(Mock(5)), Stop);
        await Store(mode).WriteAsync(Quotes, ContributionHistory.StartedBy(Mock(0)), Stop);
        await Documents(mode).WriteAsync(new ApiName("Damaged"), """{ "api": "Damaged" }""", Stop);

        var kept = await Store(mode).LastOfAsync([Claims, new("Damaged"), new("Unknown")], Stop);

        Assert.Equal((Claims, 10), (Assert.Single(kept).Key, kept[Claims].Total().Earned));
        Assert.StartsWith("Ignored the unreadable contribution to an API", Assert.Single(told), StringComparison.Ordinal);
    }

    // A document that cannot be read is written again by the next pass: it must read as none, whatever is wrong in it.
    [Theory]
    [InlineData("""{"api":"Damaged","needs":[null],"moves":[]}""")]
    [InlineData("""{"api":"Damaged","needs":[],"moves":[{"at":"yesterday","from":{"earned":0,"possible":10},"to":{"earned":5,"possible":10},"needs":[]}]}""")]
    public async Task A_damaged_document_counts_as_none_and_is_told(string damaged)
    {
        await Documents("file").WriteAsync(new ApiName("Damaged"), damaged, Stop);

        Assert.Null(await Store("file").OfAsync(new ApiName("Damaged"), Stop));
        Assert.Empty(await Store("file").LastOfAsync([new ApiName("Damaged")], Stop));
        Assert.Equal(2, told.Count);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static Contribution Mock(int earned) => new([new NeedPoints("mock", new Points(earned, 10)), new NeedPoints("owner", new Points(5, 5))]);

    private ContributionStore Store(string mode) => new(Documents(mode), told.Add);

    private IApiDocuments Documents(string mode) => mode == "file"
        ? new ApiDocumentFiles(folder, ContributionStore.Folder)
        : new ApiDocumentRows(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder)), ContributionStore.Table);
}
