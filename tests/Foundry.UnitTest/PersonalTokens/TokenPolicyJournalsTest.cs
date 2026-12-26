using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.PersonalTokens;

/// <summary>
/// The journal of what the instance allows its personal tokens (A6.2), in the file the replicas share and in the SQLite database of the state:
/// administrators who decide at once lose nothing of each other, a change without effect writes nothing, and a line nobody can read refuses every token.
/// </summary>
public sealed class TokenPolicyJournalsTest : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-token-policy-journal-").FullName;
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
    public async Task Changes_decided_at_once_on_several_replicas_all_hold_and_the_same_one_twice_is_kept_once(string mode)
    {
        TokenPolicyChange[] changes =
        [
            Changing(open: false), Changing(days: 30), Changing(strongest: TokenAbility.Generation), Changing(open: false), Changing(days: 30), Changing(strongest: TokenAbility.Generation),
        ];
        var replicas = changes.Select(change => (Journal: JournalOf(mode), Change: change)).ToList();

        await Task.WhenAll(replicas.Select(replica => Task.Run(() => DecideAsync(replica.Journal, replica.Change), Stop)));

        var held = await JournalOf(mode).ReadAsync(Stop);
        Assert.Equal(new TokenPolicy(false, new TokenBounds(TokenDuration.OfDays(30), TokenAbility.Generation)), held.InForce());
        Assert.Equal(3, held.Journal().Count);
        Assert.All(held.Journal(), decision => Assert.Equal(By, decision.Trace));
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"longestDays":30,"strongestPermission":"reading","person":"Nadia","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"open":true,"strongestPermission":"reading","person":"Nadia","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"open":true,"longestDays":365,"strongestPermission":"reading","person":"Nadia","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"open":true,"longestDays":30,"strongestPermission":"administration","person":"Nadia","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"open":true,"longestDays":30,"strongestPermission":"reading","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"open":true,"longestDays":30,"strongestPermission":"reading","person":"Nadia"}""")]
    [InlineData("""{"open":true,"longestDays":30,"strongestPermission":"reading","person":"Nadia","at":"yesterday"}""")]
    public async Task A_line_nobody_can_read_allows_no_token_and_the_operator_is_told_once(string damage)
    {
        var journal = JournalOf("file");
        await DecideAsync(journal, Changing(open: false));
        var file = Path.Combine(folder, ".access", "personal-token-policy.jsonl");
        var sound = await File.ReadAllTextAsync(file, Stop);
        await File.AppendAllTextAsync(file, damage + "\n", Stop);

        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => journal.ReadAsync(Stop));
        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => DecideAsync(journal, Changing(open: true)));

        Assert.Equal(sound + damage + "\n", await File.ReadAllTextAsync(file, Stop));
        Assert.StartsWith("Personal tokens are refused while the journal of what the instance allows them cannot be read", Assert.Single(told), StringComparison.Ordinal);

        // Repaired, then damaged again: the operator is told again.
        await File.WriteAllTextAsync(file, sound, Stop);
        Assert.False((await journal.ReadAsync(Stop)).InForce().IsOpen);
        await File.AppendAllTextAsync(file, damage + "\n", Stop);
        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => journal.ReadAsync(Stop));
        Assert.Equal(2, told.Count);
    }

    // The database went away: a policy that may have closed the tokens is not taken for one nobody decided.
    [Fact]
    public async Task A_database_that_does_not_answer_allows_no_token()
    {
        var journal = JournalOf("sqlite");
        await DecideAsync(journal, Changing(open: false));
        SqliteSchema.Execute(database!, "DROP TABLE personal_token_policy_decisions");

        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => journal.ReadAsync(Stop));
        Assert.Single(told);
    }

    // The disk is full, the volume read-only or the database a standby: the tokens still serve, and the administrator must not believe them stopped.
    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(TimeoutDatabaseException))]
    public async Task A_decision_that_cannot_be_written_changes_nothing_and_says_so(Type failure)
    {
        var journal = new TokenPolicyJournal(new UnwritableLines((Exception)Activator.CreateInstance(failure)!), told.Add);

        await Assert.ThrowsAsync<TokenPolicyNotKeptException>(() => DecideAsync(journal, Changing(open: false)));

        Assert.StartsWith("A decision on the personal tokens was not kept, what was allowed before still holds", Assert.Single(told), StringComparison.Ordinal);
        Assert.True((await journal.ReadAsync(Stop)).InForce().IsOpen);
    }

    private sealed class TimeoutDatabaseException : System.Data.Common.DbException;

    private sealed class UnwritableLines(Exception failure) : ITokenPolicyLines
    {
        public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

        public Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> line, CancellationToken cancellationToken) => throw failure;
    }

    private static readonly RoleTrace By = new("Nadia", new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static TokenPolicyChange Changing(bool? open = null, int? days = null, TokenAbility? strongest = null) =>
        new(open, new TokenBoundsChange(days is null ? null : TokenDuration.OfDays(days), strongest));

    private static Task DecideAsync(TokenPolicyJournal journal, TokenPolicyChange change) =>
        journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()), held => held.Decide(change, By), Stop);

    private TokenPolicyJournal JournalOf(string mode) => new(mode == "file"
        ? new FileTokenPolicyLines(folder)
        : new DatabaseTokenPolicyLines(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder))), told.Add);
}
