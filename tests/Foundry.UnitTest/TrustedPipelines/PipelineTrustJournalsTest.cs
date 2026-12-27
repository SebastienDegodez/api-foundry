using Foundry.Application.Access;
using Foundry.Application.Access.Published;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.TrustedPipelines;

/// <summary>
/// The journal of the trusted pipelines (EP-007), in the file the replicas share and in the SQLite database of the state: of several persons at once one
/// authorises, what one replica revokes the next reads, and a line nobody can read trusts nobody.
/// </summary>
public sealed class PipelineTrustJournalsTest : IDisposable
{
    private const string Whole = """{"step":"authorised","api":"acme-payments","forge":"github","repository":"payments-team/docs","repositoryId":"101","accountId":"7","space":"payments-team","person":"Inès","at":"2027-01-12T09:00:00Z"}""";
    private static readonly PipelineAccess Docs = new(new ApiName("acme-payments"), new RepositoryName(Forge.GitHub, "payments-team/acme-payments-docs"));
    private static readonly PipelineGrant Grant = new(new ForgeRepositoryId("101", "7"), new TeamSpaceId("payments-team"));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-pipeline-trust-").FullName;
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
    public async Task Of_the_same_pipeline_authorised_at_once_on_eight_replicas_one_counts(string mode)
    {
        var replicas = Enumerable.Range(0, 8).Select(_ => JournalOf(mode)).ToList();

        var refusals = await Task.WhenAll(replicas.Select(replica => Task.Run(async () => await Record.ExceptionAsync(() => AuthoriseAsync(replica)), Stop)));

        Assert.Equal(1, refusals.Count(refusal => refusal is null));
        Assert.Equal(7, refusals.Count(refusal => refusal is PipelineAlreadyAuthorisedException));
        Assert.Single((await JournalOf(mode).ReadAsync(Stop)).Journal());
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_revocation_is_read_by_the_other_replicas_with_who_decided_it_and_when(string mode)
    {
        var (first, second) = (JournalOf(mode), JournalOf(mode));
        await AuthoriseAsync(first);
        var trusted = Assert.Single((await second.ReadAsync(Stop)).InForce());

        await second.RecordAsync(NewId(), held => held.Revoke(Docs, By("Thomas", 15)), Stop);

        var after = await first.ReadAsync(Stop);
        Assert.Equal(new TrustedPipeline(Docs, new PipelineOrigin(By("Inès", 12), Grant)), trusted);
        Assert.Empty(after.InForce());
        Assert.Equal([new(new PipelineChange(Docs, null), By("Thomas", 15)), new(new PipelineChange(Docs, Grant), By("Inès", 12))], after.Journal());
    }

    [Fact]
    public async Task A_line_as_an_operator_reads_it_is_the_decision()
    {
        await JournalOf("file").RecordAsync(NewId(), _ => new PipelineDecision(new PipelineChange(Docs, Grant), By("Inès", 12)), Stop);
        await File.WriteAllTextAsync(Path.Combine(folder, ".access", "trusted-pipelines.jsonl"), Whole + "\n", Stop);

        Assert.Equal("payments-team/docs", Assert.Single((await JournalOf("file").ReadAsync(Stop)).InForce()).Access.Repository.Value);
    }

    // The SDK repository of an API on Azure DevOps is named by three texts, and its revocation is read again as such.
    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_decision_on_a_repository_of_Azure_DevOps_is_read_again(string kind)
    {
        var sdk = Docs with { Repository = new RepositoryName(Forge.AzureDevOps, "contoso/payments/acme-payments-sdk-dotnet") };
        await JournalOf(kind).RecordAsync(NewId(), _ => new PipelineDecision(new PipelineChange(sdk, null), By("Thomas", 15)), Stop);

        Assert.Equal([new(new PipelineChange(sdk, null), By("Thomas", 15))], (await JournalOf(kind).ReadAsync(Stop)).Journal());
    }

    // Whole, but for one thing each: a revocation skipped would trust its pipeline again.
    [Theory]
    [InlineData(Whole, "{ torn")]
    [InlineData(Whole, "null")]
    [InlineData("\"authorised\"", "\"suspended\"")]
    [InlineData("\"step\":\"authorised\",", "")]
    [InlineData("\"api\":\"acme-payments\"", "\"api\":\"\"")]
    [InlineData("\"api\":\"acme-payments\",", "")]
    [InlineData("\"github\"", "\"azure-devops\"")]
    [InlineData("\"payments-team/docs\"", "\"docs\"")]
    [InlineData("\"repository\":\"payments-team/docs\",", "")]
    [InlineData("\"repositoryId\":\"101\",", "")]
    [InlineData("\"accountId\":\"7\",", "")]
    [InlineData("\"accountId\":\"7\"", "\"accountId\":\"\"")]
    [InlineData("\"space\":\"payments-team\",", "")]
    [InlineData("\"space\":\"payments-team\"", "\"space\":\"partner:lumen\"")]
    [InlineData("\"person\":\"Inès\",", "")]
    [InlineData(",\"at\":\"2027-01-12T09:00:00Z\"", "")]
    [InlineData("2027-01-12T09:00:00Z", "yesterday")]
    public async Task A_line_nobody_can_read_trusts_nobody_and_the_operator_is_told_once(string part, string instead)
    {
        var damage = Whole.Replace(part, instead, StringComparison.Ordinal);
        Assert.NotEqual(Whole, damage);
        var journal = JournalOf("file");
        await AuthoriseAsync(journal);
        var file = Path.Combine(folder, ".access", "trusted-pipelines.jsonl");
        var sound = await File.ReadAllTextAsync(file, Stop);
        await File.AppendAllTextAsync(file, damage + "\n", Stop);

        await Assert.ThrowsAsync<TrustedPipelinesUnreadableException>(() => journal.ReadAsync(Stop));
        await Assert.ThrowsAsync<TrustedPipelinesUnreadableException>(() => journal.RecordAsync(NewId(), held => held.Revoke(Docs, By("Thomas", 15)), Stop));

        Assert.Equal(sound + damage + "\n", await File.ReadAllTextAsync(file, Stop));
        Assert.StartsWith("No pipeline reads a contract, and none is authorised nor revoked while the journal of the trusted pipelines cannot be read", Assert.Single(told), StringComparison.Ordinal);
    }

    // The database went away: no more trust than with a file nobody can read.
    [Fact]
    public async Task A_database_that_does_not_answer_trusts_nobody()
    {
        var journal = JournalOf("sqlite");
        await AuthoriseAsync(journal);
        SqliteSchema.Execute(database!, "DROP TABLE trusted_pipeline_decisions");

        await Assert.ThrowsAsync<TrustedPipelinesUnreadableException>(() => journal.ReadAsync(Stop));
        Assert.Single(told);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static RoleTrace By(string person, int day) => new(person, new DateTimeOffset(2027, 1, day, 9, 0, 0, TimeSpan.Zero));

    private static Task AuthoriseAsync(PipelineTrustJournal journal) => journal.RecordAsync(NewId(), held => held.Authorise(Docs, Grant, By("Inès", 12)), Stop);

    private PipelineTrustJournal JournalOf(string mode) => new(mode == "file"
        ? new FilePipelineTrustLines(folder)
        : new DatabasePipelineTrustLines(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder))), told.Add);
}
