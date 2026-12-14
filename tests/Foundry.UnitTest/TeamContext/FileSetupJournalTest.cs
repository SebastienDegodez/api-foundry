using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The audit of first launches on disk (E5.6, PRD §11 Audit, §11 Isolation): each run appends who, when and what to its
/// own team space's journal beside the decisions, never rewritten, never through a link. Real temporary directories, no
/// double.
/// </summary>
public sealed class FileSetupJournalTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2026-12-02T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-setups-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private string FileOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, "setups.jsonl");

    private FileSetupJournal Journal() => new(directory, new FixedTime(Noon));

    [Fact]
    public async Task Each_first_launch_appends_who_when_and_what_to_its_team_space_journal()
    {
        await Journal().RecordAsync(Payments, new SetupAuthor("nadia"), Setup(null), TestContext.Current.CancellationToken);
        await Journal().RecordAsync(Payments, new SetupAuthor("omar"), Setup(MicrocksLink.Of("https://microcks.preprod.local", "foundry-reader")), TestContext.Current.CancellationToken);

        Assert.Equal(
            [
                """{"setAt":"2026-12-02T12:00:00Z","author":"nadia","repository":"payments/order-api","contractFiles":"**/openapi.yaml","delivery":"zip","microcks":"skipped"}""",
                """{"setAt":"2026-12-02T12:00:00Z","author":"omar","repository":"payments/order-api","contractFiles":"**/openapi.yaml","delivery":"zip","microcks":"https://microcks.preprod.local"}""",
            ],
            File.ReadAllLines(FileOf(Payments)));
        Assert.False(File.Exists(FileOf(Claims)));
    }

    [Fact]
    public async Task Each_first_launch_appends_its_line_to_the_journal_asynchronously()
    {
        await Journal().RecordAsync(Payments, new SetupAuthor("nadia"), Setup(null), TestContext.Current.CancellationToken);

        Assert.Equal(
            ["""{"setAt":"2026-12-02T12:00:00Z","author":"nadia","repository":"payments/order-api","contractFiles":"**/openapi.yaml","delivery":"zip","microcks":"skipped"}"""],
            File.ReadAllLines(FileOf(Payments)));
    }

    [Fact]
    public async Task A_journal_linked_outside_the_store_is_refused_and_nothing_is_written_there()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);

            await Assert.ThrowsAsync<IOException>(async () => await Journal().RecordAsync(Payments, new SetupAuthor("nadia"), Setup(null), TestContext.Current.CancellationToken));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task Concurrent_first_launches_are_all_kept_one_whole_line_each()
    {
        await Parallel.ForEachAsync(
            Enumerable.Range(0, 40),
            TestContext.Current.CancellationToken,
            async (index, token) => await Journal().RecordAsync(Payments, new SetupAuthor("person-" + index), Setup(null), token));

        var lines = File.ReadAllLines(FileOf(Payments));
        Assert.Equal(40, lines.Length);
        Assert.All(lines, line => Assert.StartsWith("""{"setAt":""", line, StringComparison.Ordinal));
    }

    private static TeamSetup Setup(MicrocksLink? microcks) => new(
        new ContractSource(new RepositoryName(Forge.GitHub, "payments/order-api"), new ContractFilePattern("**/openapi.yaml")),
        new DeliveryPlan(DeliveryChannel.Zip, microcks));

    /// <summary>A clock stopped at one instant.</summary>
    private sealed class FixedTime(DateTimeOffset at) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => at;
    }
}
