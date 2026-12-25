using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.MigrationGuides;

/// <summary>
/// The journal of the reviews of the migration guides (FR-304), in the file the replicas share and in the SQLite database
/// of the instance's state: a review reads back as it was recorded, accepted with its explanation and its calls or rejected;
/// a second review of one guide is never kept; the reviews of another API are not read; a line it cannot read is skipped
/// and told.
/// </summary>
public sealed class MigrationGuideJournalsTest : IDisposable
{
    private static readonly ApiName AcmePayments = new("acme-payments");
    private static readonly DateTimeOffset Reviewed = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-migration-guide-journal-").FullName;
    private readonly List<string> skipped = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_review_reads_back_as_recorded_and_a_second_review_of_one_guide_is_never_kept(string mode)
    {
        var journal = JournalOf(mode);
        var accepted = Review("3f9c2a71b04e8d15", new PublishedGuide(new GuideExplanation("« reason » est désormais obligatoire."),
            new MigrationCalls(new GuideExample("remboursement partiel", new GuideValues(false, ["contract", "reviewer"])), new CallPair("before();", "after();"))));
        var rejected = Review("9d41e07a6c2b53f8", null);

        await journal.RecordAsync(AcmePayments, accepted, TestContext.Current.CancellationToken);
        await journal.RecordAsync(AcmePayments, rejected, TestContext.Current.CancellationToken);
        await journal.RecordAsync(AcmePayments, Review("3f9c2a71b04e8d15", null), TestContext.Current.CancellationToken);

        var reviews = await journal.ReadAsync(AcmePayments, TestContext.Current.CancellationToken);
        Assert.Equal(accepted, reviews.Of(accepted.Guide));
        Assert.Equal(rejected, reviews.Of(rejected.Guide));
        Assert.Null((await journal.ReadAsync(new ApiName("acme-orders"), TestContext.Current.CancellationToken)).Of(accepted.Guide));
    }

    [Fact]
    public async Task The_origins_of_the_example_are_kept_and_none_is_known_in_a_line_written_before_they_were()
    {
        var journal = new FileMigrationGuideJournal(folder, skipped.Add);
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "migration-guides.jsonl"),
            """{"api":"acme-payments","guide":"9d41e07a6c2b53f8","team":"payments-team","at":"2026-12-10T09:00:00Z","published":{"explanation":"a","calls":{"example":"b","before":"c","after":null}}}""" + "\n",
            TestContext.Current.CancellationToken);
        await journal.RecordAsync(AcmePayments, Review("3f9c2a71b04e8d15", new PublishedGuide(new GuideExplanation("a"), new MigrationCalls(new GuideExample("d", new GuideValues(true, ["masked"])), new CallPair("c", null)))),
            TestContext.Current.CancellationToken);

        var reviews = await journal.ReadAsync(AcmePayments, TestContext.Current.CancellationToken);

        Assert.Equal([new GuideExample("b", new GuideValues(null, [])), new GuideExample("d", new GuideValues(true, ["masked"]))], reviews.Select(review => review.Published()!.Calls!.Example));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task A_line_it_cannot_read_is_skipped_and_told()
    {
        var journal = new FileMigrationGuideJournal(folder, skipped.Add);
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "migration-guides.jsonl"), "{ not json\n", TestContext.Current.CancellationToken);

        await journal.RecordAsync(AcmePayments, Review("9d41e07a6c2b53f8", null), TestContext.Current.CancellationToken);

        Assert.NotNull((await journal.ReadAsync(AcmePayments, TestContext.Current.CancellationToken)).Of(new MigrationGuideId("9d41e07a6c2b53f8")));
        Assert.NotEmpty(skipped);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private IMigrationGuideJournalGateway JournalOf(string mode) => mode == "file"
        ? new FileMigrationGuideJournal(folder, skipped.Add)
        : new DatabaseMigrationGuideJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), skipped.Add);

    private static MigrationGuideReview Review(string guide, PublishedGuide? published) =>
        new(new MigrationGuideId(guide), new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), Reviewed), published));
}
