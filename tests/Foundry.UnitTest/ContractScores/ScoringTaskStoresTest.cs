using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ContractScores;

/// <summary>The scorings to do, in the files the replicas share and in the SQLite database of the state: both keep the same.</summary>
public sealed class ScoringTaskStoresTest : IDisposable
{
    private static readonly ScoringTask Claims = new(new ScoringSubject(new ScoredText(ApiIdentity.Of("../claims / v1", "1.0"), "print"), 7),
        new ScoringProgress(ScoringState.ToDo, new ScoringAttempts(2, new DateTimeOffset(2026, 12, 27, 10, 15, 30, TimeSpan.Zero))));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-scorings-").FullName;
    private readonly List<string> told = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_scoring_of_an_API_replaces_the_one_before_and_no_other(string mode)
    {
        var (store, _) = Store(mode);
        var quotes = Claims with { Subject = new ScoringSubject(new ScoredText(ApiIdentity.Of("Quotes", "2.0"), new ScoredFiles("other", AgentCardStanding.Invalid)), 7) };
        await store.WriteAsync(Claims, Stop);
        await store.WriteAsync(quotes, Stop);
        await store.WriteAsync(Claims.Scored(), Stop);

        Assert.Equal(Claims.Scored(), await store.OfAsync(Claims.Text.Api.Name, Stop));
        Assert.Equal([Claims.Scored(), quotes], (await store.AmongAsync([Claims.Text.Api.Name, quotes.Text.Api.Name, new ApiName("Unknown")], Stop)).OrderBy(task => task.Text.Api.Name.Value, StringComparer.Ordinal));
        Assert.Null(await store.OfAsync(new ApiName("Unknown"), Stop));
        Assert.Empty(told);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_scoring_that_cannot_be_read_is_none_and_said_so_and_leaves_the_others(string mode)
    {
        var (store, documents) = Store(mode);
        await store.WriteAsync(Claims, Stop);
        await documents.WriteAsync(new ApiName("Damaged"), """{"api":"Damaged","state":"Unheard"}""", Stop);

        Assert.Null(await store.OfAsync(new ApiName("Damaged"), Stop));
        Assert.Equal([Claims], await store.AmongAsync([Claims.Text.Api.Name, new ApiName("Damaged")], Stop));
        Assert.All(told, reason => Assert.StartsWith("Ignored the unreadable scoring of a contract", reason, StringComparison.Ordinal));
        Assert.Equal(2, told.Count);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private (ScoringTaskStore Store, IApiDocuments Documents) Store(string mode)
    {
        IApiDocuments documents = mode == "file"
            ? new ApiDocumentFiles(folder, ScoringTaskStore.Folder)
            : new ApiDocumentRows(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), ScoringTaskStore.Table);
        return (new ScoringTaskStore(documents, told.Add), documents);
    }
}
