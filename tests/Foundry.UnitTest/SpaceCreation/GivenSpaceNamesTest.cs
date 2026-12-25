using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.SpaceCreation;

/// <summary>
/// The names given to the team spaces, which no text for a partner may hold (A2.2, FR-607), read from the journal in files and in
/// SQLite: every identifier and every name, present and past. A journal that does not read whole leaves them unknown, and is told
/// to the operator once for each state.
/// </summary>
public sealed class GivenSpaceNamesTest : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-given-names-").FullName;
    private readonly List<string> told = [];

    private string Journal => Path.Combine(folder, ".access", "spaces.jsonl");

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task Every_identifier_and_every_name_ever_given_is_told_once(string mode)
    {
        ISpaceJournalGateway journal = mode == "file" ? new FileSpaceJournal(folder) : new DatabaseSpaceJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)));
        var names = new GivenSpaceNames(journal, told.Add);
        Assert.Equal([], await names.EverGivenAsync(Token));

        await RecordAsync(journal, SpaceStep.Creation, "reglements", "Équipe Encaissement");
        await RecordAsync(journal, SpaceStep.Renaming, "reglements", "Paiements");
        await RecordAsync(journal, SpaceStep.Renaming, "checkout", "Paiements");

        Assert.Equal(["reglements", "Équipe Encaissement", "Paiements", "checkout"], await names.EverGivenAsync(Token));
        Assert.Empty(told);
    }

    [Theory]
    [InlineData("""{"id":"1","step":"archived","space":"livraison"}""", "this version cannot apply a line about livraison")]
    [InlineData("{ torn", "this version cannot apply a line about a space nobody can tell")]
    public async Task A_line_not_applied_leaves_every_name_unknown_and_is_told_once_for_each_state(string line, string reason)
    {
        const string Applied = """{"id":"0","step":"created","space":"paiements","name":"Paiements","person":"Nadia","at":"2026-12-25T09:00:00Z"}""";
        var names = new GivenSpaceNames(new FileSpaceJournal(folder), told.Add);
        await WriteAsync(Applied, line);

        Assert.Null(await names.EverGivenAsync(Token));
        Assert.Null(await names.EverGivenAsync(Token));
        Assert.EndsWith("while the journal of the team spaces cannot be read: " + reason, Assert.Single(told), StringComparison.Ordinal);

        // Mended, then damaged again as before: told again.
        await WriteAsync(Applied);
        Assert.Equal(["paiements", "Paiements"], await names.EverGivenAsync(Token));
        await WriteAsync(Applied, line);
        Assert.Null(await names.EverGivenAsync(Token));
        Assert.Equal(2, told.Count);
    }

    [Fact]
    public async Task A_journal_that_cannot_be_opened_leaves_every_name_unknown_and_is_told()
    {
        var elsewhere = Path.Combine(folder, "elsewhere.jsonl");
        await File.WriteAllTextAsync(elsewhere, string.Empty, Token);
        Directory.CreateDirectory(Path.GetDirectoryName(Journal)!);
        File.CreateSymbolicLink(Journal, elsewhere);

        Assert.Null(await new GivenSpaceNames(new FileSpaceJournal(folder), told.Add).EverGivenAsync(Token));
        Assert.Single(told);
    }

    [Fact]
    public async Task A_database_that_does_not_answer_the_query_leaves_every_name_unknown_and_is_told()
    {
        var file = SqliteSchema.AppliedIn(folder);
        await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + file))
        {
            await connection.OpenAsync(Token);
            await using var drop = connection.CreateCommand();
            drop.CommandText = "DROP TABLE team_space_decisions";
            await drop.ExecuteNonQueryAsync(Token);
        }

        Assert.Null(await new GivenSpaceNames(new DatabaseSpaceJournal(new SqliteStateDatabase(file)), told.Add).EverGivenAsync(Token));
        Assert.Single(told);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Task RecordAsync(ISpaceJournalGateway journal, SpaceStep step, string space, string name) => journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()),
        new SpaceDecision(new SpaceChange(step, NamedSpace.Typed(space, name)), new RoleTrace("Nadia", new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero))), Token);

    private async Task WriteAsync(params string[] lines)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Journal)!);
        await File.WriteAllTextAsync(Journal, string.Join('\n', lines) + "\n", Token);
    }
}
