using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.Visibility;

/// <summary>
/// The journal of the visibility of the APIs (A5.2), in the file the replicas share and in the SQLite database of the
/// instance's state: each decision reads back as recorded, in order, with who, for which team, when, the old and the new
/// visibility; a decision of an identifier already recorded is never kept twice; the decisions of another API are not read;
/// a line it cannot read is skipped and told.
/// </summary>
public sealed class VisibilityJournalsTest : IDisposable
{
    private static readonly ApiName AcmePayments = new("acme-payments");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-visibility-journal-").FullName;
    private readonly List<string> skipped = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_decision_reads_back_in_order_with_who_when_and_the_visibilities_and_one_identifier_is_kept_once(string mode)
    {
        var journal = JournalOf(mode);
        var token = TestContext.Current.CancellationToken;
        var published = Decision(ApiVisibility.Internal, ApiVisibility.Public, new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero));
        var hidden = Decision(ApiVisibility.Public, ApiVisibility.Private, new DateTimeOffset(2026, 12, 22, 9, 0, 0, TimeSpan.Zero));
        var id = new VisibilityDecisionId(Guid.NewGuid());

        await journal.RecordAsync(AcmePayments, id, published, token);
        await journal.RecordAsync(AcmePayments, new VisibilityDecisionId(Guid.NewGuid()), hidden, token);
        await journal.RecordAsync(AcmePayments, id, hidden, token);

        var read = await journal.ReadAsync(AcmePayments, token);
        Assert.Equal([published, hidden], read);
        Assert.Equal(ApiVisibility.Private, read.Current);
        Assert.Empty(await journal.ReadAsync(new ApiName("acme-orders"), token));
    }

    [Fact]
    public async Task A_line_it_cannot_read_is_skipped_and_told()
    {
        var journal = new FileVisibilityJournal(folder, skipped.Add);
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "visibilities.jsonl"),
            "{ not json\n{\"id\":\"1\",\"api\":\"acme-payments\",\"from\":\"internal\",\"to\":\"everyone\",\"person\":\"Inès\",\"team\":\"payments-team\",\"at\":\"2026-12-20T09:00:00Z\"}\n",
            TestContext.Current.CancellationToken);
        var recorded = Decision(ApiVisibility.Internal, ApiVisibility.Private, new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero));

        await journal.RecordAsync(AcmePayments, new VisibilityDecisionId(Guid.NewGuid()), recorded, TestContext.Current.CancellationToken);

        Assert.Equal([recorded], await journal.ReadAsync(AcmePayments, TestContext.Current.CancellationToken));
        Assert.NotEmpty(skipped);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private IApiVisibilityJournalGateway JournalOf(string mode) => mode == "file"
        ? new FileVisibilityJournal(folder, skipped.Add)
        : new DatabaseVisibilityJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), skipped.Add);

    private static VisibilityDecision Decision(ApiVisibility from, ApiVisibility to, DateTimeOffset at) => new(
        new VisibilityChange(from, to), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), at));
}
