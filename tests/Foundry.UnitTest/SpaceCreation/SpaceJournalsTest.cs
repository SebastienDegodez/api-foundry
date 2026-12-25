using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.SpaceCreation;

/// <summary>
/// The journal of the team spaces (A2.2), <see cref="FileSpaceJournal"/> and <see cref="DatabaseSpaceJournal"/> on SQLite: each
/// decision reads back as recorded, one identifier is kept once, and of two administrators who create a space at once one is
/// refused. A line that cannot be read stops the reading: skipped, a creation would let the space be created again.
/// </summary>
public sealed class SpaceJournalsTest : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-space-journal-").FullName;
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_decision_reads_back_as_recorded_and_one_identifier_is_kept_once(string mode)
    {
        var journal = JournalOf(mode);
        var id = NewId();
        var (created, renamed) = (Decision(SpaceStep.Creation, "Équipe Paiements", 25), Decision(SpaceStep.Renaming, "<b>\"Paiements\"</b>\\ Europe", 26));

        await journal.RecordAsync(id, created, Token);
        await journal.RecordAsync(NewId(), renamed, Token);
        await journal.RecordAsync(id, created, Token);

        var read = await JournalOf(mode).ReadAsync(Token);
        Assert.Equal([new RecordedSpaceDecision(renamed, created.Change.Named.Name), new RecordedSpaceDecision(created, null)], read.Journal());
        Assert.Equal([new TeamSpaceId("paiements")], read.Spaces);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_administrators_who_create_a_space_at_once_one_is_admitted(string mode)
    {
        var journals = Enumerable.Range(0, 8).Select(_ => JournalOf(mode)).ToList();

        var refusals = await Task.WhenAll(journals.Select(journal => Task.Run(
            async () => await Record.ExceptionAsync(() => journal.RecordAsync(NewId(), Decision(SpaceStep.Creation, "Équipe Paiements", 25), Token)), Token)));

        Assert.Single(refusals, refusal => refusal is null);
        Assert.All(refusals.OfType<Exception>(), refusal => Assert.IsType<SpaceIdentifierTakenException>(refusal));
        Assert.Single((await journals[0].ReadAsync(Token)).Journal());
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("""{"id":"1","step":"archived","space":"paiements","name":"Paiements","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"created","space":"Paiements","name":"Paiements","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"created","space":"paiements","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"created","space":"paiements","name":"Paiements","person":"Nadia","at":"yesterday"}""")]
    [InlineData("""{"id":"1","step":"created","space":"paiements","name":"Paiements","at":"2026-12-25T09:00:00Z"}""")]
    public async Task A_line_it_cannot_read_stops_the_reading(string line)
    {
        Directory.CreateDirectory(Path.Combine(folder, ".access"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".access", "spaces.jsonl"), line + "\n", Token);

        await Assert.ThrowsAsync<InvalidDataException>(() => JournalOf("file").ReadAsync(Token));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static SpaceDecision Decision(SpaceStep step, string name, int day) =>
        new(new SpaceChange(step, NamedSpace.Typed("paiements", name)), new RoleTrace("Nadia", new DateTimeOffset(2026, 12, day, 9, 0, 0, TimeSpan.Zero)));

    private ISpaceJournalGateway JournalOf(string mode) => mode == "file"
        ? new FileSpaceJournal(folder)
        : new DatabaseSpaceJournal(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder)));
}
