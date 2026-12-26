using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ApiDeletions;

/// <summary>
/// The journal of the deletions of the APIs (A2.9), in the file the replicas share and in the SQLite database of the state: of two decisions
/// made at once on two replicas one counts, a request sent twice is recorded once, and a line nobody can read shows and decides nothing.
/// </summary>
public sealed class ApiDeletionJournalsTest : IDisposable
{
    private const int Rounds = 20;
    private const string Id = "5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11";
    private const string Line = $$"""{"id":"{{Id}}","step":"deleted","api":"API Stock / v2","owner":{"teams":["paiements"],"known":true},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""";

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-deletion-journal-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_two_deletions_or_two_restorations_at_once_one_counts(string mode)
    {
        var (first, second) = (Replica(mode), Replica(mode));
        for (var round = 0; round < Rounds; round++)
        {
            var api = new ApiName($"api-{round}");

            var deletions = await Task.WhenAll(AtOnce(() => DeleteAsync(first, api)), AtOnce(() => DeleteAsync(second, api)));
            Assert.Single(deletions, refusal => refusal is null);
            Assert.Single(deletions, refusal => refusal is ApiAlreadyDeletedException);
            Assert.Equal([api], await second.DeletedAsync(Stop));

            var restorations = await Task.WhenAll(AtOnce(() => RestoreAsync(first, api)), AtOnce(() => RestoreAsync(second, api)));
            Assert.Single(restorations, refusal => refusal is null);
            Assert.Single(restorations, refusal => refusal is ApiNotDeletedException);
            Assert.Empty(await first.DeletedAsync(Stop));
        }

        Assert.Equal(2 * Rounds, (await first.ReadAsync(Stop)).Journal().Count);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_deletion_sent_twice_is_recorded_once_and_not_made_again_after_a_restoration(string mode)
    {
        var journal = Replica(mode);
        var (id, api) = (new ApiDeletionDecisionId(Guid.Parse(Id)), new ApiName("api-legacy"));

        await DeleteAsync(journal, api, id);
        await DeleteAsync(Replica(mode), api, id);
        await RestoreAsync(journal, api);
        await DeleteAsync(journal, api, id);

        Assert.Empty(await journal.DeletedAsync(Stop));
        Assert.Equal(2, (await journal.ReadAsync(Stop)).Journal().Count);
    }

    [Fact]
    public async Task A_deletion_cut_short_by_a_crash_deletes_nothing_and_is_made_again()
    {
        var journal = Replica("file");
        await DeleteAsync(journal, new ApiName("api-devis"));
        await File.AppendAllTextAsync(Kept, """{"id":"1","step":"dele""", Stop);

        Assert.Equal([new ApiName("api-devis")], await journal.DeletedAsync(Stop));
        await DeleteAsync(journal, new ApiName("api-legacy"));

        Assert.Equal(2, (await journal.DeletedAsync(Stop)).Count);
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"step":"deleted","api":"api-legacy","owner":{"teams":[],"known":true},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"archived","api":"api-legacy","owner":{"teams":[],"known":true},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","api":"api-legacy","owner":{"teams":[],"known":true},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"deleted","api":"api-legacy","person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"deleted","api":"api-legacy","owner":{"teams":[]},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"deleted","api":"api-legacy","owner":{"known":true},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"deleted","api":"api-legacy","owner":{"teams":["paiements"],"known":false},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"deleted","api":"api-legacy","owner":{"teams":["Not A Space"],"known":true},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"deleted","owner":{"teams":[],"known":true},"person":"Nadia","at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"deleted","api":"api-legacy","owner":{"teams":[],"known":true},"at":"2027-02-03T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"deleted","api":"api-legacy","owner":{"teams":[],"known":true},"person":"Nadia"}""")]
    [InlineData("""{"id":"1","step":"deleted","api":"api-legacy","owner":{"teams":[],"known":true},"person":"Nadia","at":"yesterday"}""")]
    public async Task A_line_nobody_can_read_shows_and_decides_nothing_and_the_operator_is_told_once(string damage)
    {
        var journal = Replica("file");
        await DeleteAsync(journal, new ApiName("api-devis"));
        await File.AppendAllTextAsync(Kept, damage + "\n", Stop);
        var kept = await File.ReadAllTextAsync(Kept, Stop);

        await Assert.ThrowsAsync<DeletedApisUnreadableException>(() => journal.DeletedAsync(Stop));
        await Assert.ThrowsAsync<DeletedApisUnreadableException>(() => DeleteAsync(journal, new ApiName("api-stock")));
        await Assert.ThrowsAsync<DeletedApisUnreadableException>(() => RestoreAsync(journal, new ApiName("api-devis")));

        Assert.Equal(kept, await File.ReadAllTextAsync(Kept, Stop));
        Assert.StartsWith("No API is shown, deleted or restored", Assert.Single(told), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_decision_reads_back_as_recorded_and_the_operator_is_told_again_once_the_journal_was_repaired()
    {
        var journal = Replica("file");
        await DeleteAsync(journal, new ApiName("API Stock / v2"), new ApiDeletionDecisionId(Guid.Parse(Id)));
        Assert.Equal(Line + "\n", await File.ReadAllTextAsync(Kept, Stop));

        for (var time = 1; time <= 2; time++)
        {
            await File.AppendAllTextAsync(Kept, "{ torn\n", Stop);
            await Assert.ThrowsAsync<DeletedApisUnreadableException>(() => journal.ReadAsync(Stop));
            Assert.Equal(time, told.Count);
            await File.WriteAllTextAsync(Kept, Line + "\n", Stop);
            Assert.Equal([new ApiName("API Stock / v2")], await journal.DeletedAsync(Stop));
        }
    }

    [Fact]
    public async Task The_owner_of_a_decision_reads_back_as_recorded_and_a_restoration_keeps_that_of_the_deletion_unless_another_is_told()
    {
        var (journal, checkout) = (Replica("file"), ApiOwner.Of([new TeamSpaceId("checkout")]));
        foreach (var (name, owner, told, kept) in new[]
        {
            ("api-stock", Payments, null, Payments), ("api-devis", ApiOwner.Common(), null, ApiOwner.Common()), ("api-facture", ApiOwner.Unknown(), null, ApiOwner.Unknown()), ("api-legacy", Payments, checkout, checkout),
        })
        {
            var api = new ApiName(name);
            await journal.RecordAsync(NewId(), (held, _) => Task.FromResult(held.Delete(api, owner, Nobody, ByNadia)), Stop);
            await journal.RecordAsync(NewId(), (held, _) => Task.FromResult(held.Restore(api, told, Nobody, ByNadia)), Stop);

            Assert.Equal([kept, owner], (await Replica("file").ReadAsync(Stop)).Journal().Take(2).Select(decision => decision.Change.Api.Owner));
        }
    }

    // What the decision reads is another file: its failure is not told as one of this journal, which stays readable.
    [Fact]
    public async Task A_failure_of_what_the_decision_reads_is_not_one_of_the_journal()
    {
        var journal = Replica("file");

        await Assert.ThrowsAsync<InvalidDataException>(() => journal.RecordAsync(NewId(), (_, _) => throw new InvalidDataException("the catalogue"), Stop));

        Assert.Empty(told);
        Assert.Empty(await journal.DeletedAsync(Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static ApiDeletionTrace ByNadia => new("Nadia", new DateTimeOffset(2027, 2, 3, 9, 0, 0, TimeSpan.Zero));

    private static ApiOwner Payments => ApiOwner.Of([new TeamSpaceId("paiements")]);

    private static OutsideReaders Nobody => new([], []);

    private string Kept => Path.Combine(folder, ".catalogue", "api-deletions.jsonl");

    private static ApiDeletionDecisionId NewId() => new(Guid.NewGuid());

    private static Task DeleteAsync(ApiDeletionJournal journal, ApiName api, ApiDeletionDecisionId? id = null) =>
        journal.RecordAsync(id ?? NewId(), (held, _) => Task.FromResult(held.Delete(api, Payments, Nobody, ByNadia)), Stop);

    private static Task RestoreAsync(ApiDeletionJournal journal, ApiName api) =>
        journal.RecordAsync(NewId(), (held, _) => Task.FromResult(held.Restore(api, null, Nobody, ByNadia)), Stop);

    private static Task<Exception?> AtOnce(Func<Task> decision) => Task.Run(async () => await Record.ExceptionAsync(decision), Stop);

    /// <summary>The journal as one replica opens it.</summary>
    private ApiDeletionJournal Replica(string mode) => new(mode == "file" ? new FileApiDeletionLines(folder) : new DatabaseApiDeletionLines(State()), told.Add);

    private SqliteStateDatabase State() => new(database ??= SqliteSchema.AppliedIn(folder));
}
