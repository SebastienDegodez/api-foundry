using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ReleaseCalendar;

/// <summary>
/// The journal of the dates of the calendar (FR-305, Q4), in the file the replicas share and in the SQLite database of the
/// instance's state: each announcement reads back as recorded, in order, with who, when, the old and the new date; an
/// announcement of an identifier already recorded is never kept twice; the announcements of another API are not read; a
/// line it cannot read is skipped and told.
/// </summary>
public sealed class ServiceEndJournalsTest : IDisposable
{
    private static readonly ApiName AcmePayments = new("acme-payments");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-service-end-journal-").FullName;
    private readonly List<string> skipped = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_announcement_reads_back_in_order_with_who_when_and_the_dates_and_one_identifier_is_kept_once(string mode)
    {
        var journal = JournalOf(mode);
        var token = TestContext.Current.CancellationToken;
        var first = Announcement("2027-06-30", null, new DateTimeOffset(2027, 1, 13, 9, 0, 0, TimeSpan.Zero));
        var moved = Announcement("2027-07-31", new DateOnly(2027, 6, 30), new DateTimeOffset(2027, 3, 2, 9, 0, 0, TimeSpan.Zero));
        var id = new AnnouncementId(Guid.NewGuid());

        await journal.RecordAsync(AcmePayments, id, first, token);
        await journal.RecordAsync(AcmePayments, new AnnouncementId(Guid.NewGuid()), moved, token);
        await journal.RecordAsync(AcmePayments, id, moved, token);

        Assert.Equal([first, moved], await journal.ReadAsync(AcmePayments, token));
        Assert.Empty(await journal.ReadAsync(new ApiName("acme-orders"), token));
    }

    [Fact]
    public async Task A_line_it_cannot_read_is_skipped_and_told()
    {
        var journal = new FileServiceEndJournal(folder, skipped.Add);
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "service-ends.jsonl"),
            "{ not json\n{\"id\":\"1\",\"api\":\"acme-payments\",\"version\":\"2.4.1\",\"until\":\"30/06/2027\",\"team\":\"payments-team\",\"at\":\"2027-01-13T09:00:00Z\"}\n",
            TestContext.Current.CancellationToken);
        var recorded = Announcement("2027-06-30", null, new DateTimeOffset(2027, 1, 13, 9, 0, 0, TimeSpan.Zero));

        await journal.RecordAsync(AcmePayments, new AnnouncementId(Guid.NewGuid()), recorded, TestContext.Current.CancellationToken);

        Assert.Equal([recorded], await journal.ReadAsync(AcmePayments, TestContext.Current.CancellationToken));
        Assert.NotEmpty(skipped);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private IServiceEndJournalGateway JournalOf(string mode) => mode == "file"
        ? new FileServiceEndJournal(folder, skipped.Add)
        : new DatabaseServiceEndJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), skipped.Add);

    private static ServiceEndAnnouncement Announcement(string until, DateOnly? previous, DateTimeOffset at) => new(
        new ServiceEndChange(new ServiceEnd(new ApiVersion("2.4.1"), DateOnly.Parse(until, System.Globalization.CultureInfo.InvariantCulture)), previous),
        new AnnouncementTrace(new TeamSpaceId("payments-team"), at));
}
