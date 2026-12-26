using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.TrustedForges;

/// <summary>
/// The journal of the trusted forges (EP-007), in the file the replicas share and in the SQLite database of the state: of two administrators at once
/// one declares, what one replica records the next reads, and a line nobody can read trusts nobody.
/// </summary>
public sealed class ForgeTrustJournalsTest : IDisposable
{
    private static readonly ForgeOrganisationId Contoso = ForgeOrganisationId.Read("7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913")!;

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-forge-trust-").FullName;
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
    public async Task Of_the_same_organisation_declared_at_once_on_eight_replicas_one_counts(string mode)
    {
        var replicas = Enumerable.Range(0, 8).Select(_ => JournalOf(mode)).ToList();

        var refusals = await Task.WhenAll(replicas.Select(replica => Task.Run(async () => await Record.ExceptionAsync(() => DeclareAsync(replica)), Stop)));

        Assert.Equal(1, refusals.Count(refusal => refusal is null));
        Assert.Equal(7, refusals.Count(refusal => refusal is ForgeOrganisationAlreadyDeclaredException));
        Assert.Single((await JournalOf(mode).ReadAsync(Stop)).Journal());
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_withdrawal_is_read_by_the_other_replicas_with_who_decided_it_and_when(string mode)
    {
        var (first, second) = (JournalOf(mode), JournalOf(mode));
        await DeclareAsync(first);
        var trusted = Assert.Single((await second.ReadAsync(Stop)).InForce());

        await second.RecordAsync(NewId(), forges => forges.Withdraw(Contoso, By("Nadia", 15)), Stop);

        var after = await first.ReadAsync(Stop);
        Assert.Equal((new ForgeOrganisation(Contoso, ForgeOrganisationName.Named("contoso")!), By("Thomas", 12)), (trusted.Change.Organisation, trusted.Trace));
        Assert.Empty(after.InForce());
        Assert.Equal([(ForgeTrustStep.Withdrawal, By("Nadia", 15)), (ForgeTrustStep.Declaration, By("Thomas", 12))], after.Journal().Select(decision => (decision.Change.Step, decision.Trace)));
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"step":"suspended","forge":"azure-devops","organisation":"7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","name":"contoso","person":"Thomas","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"withdrawn","forge":"github","organisation":"7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","name":"contoso","person":"Thomas","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"withdrawn","forge":"azure-devops","organisation":"contoso","name":"contoso","person":"Thomas","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"withdrawn","forge":"azure-devops","organisation":"7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","person":"Thomas","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"withdrawn","forge":"azure-devops","organisation":"7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","name":"contoso","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"withdrawn","forge":"azure-devops","organisation":"7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","name":"contoso","person":"Thomas"}""")]
    [InlineData("""{"step":"withdrawn","forge":"azure-devops","organisation":"7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","name":"contoso","person":"Thomas","at":"yesterday"}""")]
    public async Task A_line_nobody_can_read_trusts_nobody_and_the_operator_is_told_once(string damage)
    {
        var journal = JournalOf("file");
        await DeclareAsync(journal);
        var file = Path.Combine(folder, ".access", "trusted-forges.jsonl");
        var sound = await File.ReadAllTextAsync(file, Stop);
        await File.AppendAllTextAsync(file, damage + "\n", Stop);

        await Assert.ThrowsAsync<TrustedForgesUnreadableException>(() => journal.ReadAsync(Stop));
        await Assert.ThrowsAsync<TrustedForgesUnreadableException>(() => journal.RecordAsync(NewId(), forges => forges.Withdraw(Contoso, By("Nadia", 15)), Stop));

        Assert.Equal(sound + damage + "\n", await File.ReadAllTextAsync(file, Stop));
        Assert.StartsWith("No organisation of Azure DevOps is trusted, declared nor withdrawn while the journal of the trusted forges cannot be read", Assert.Single(told), StringComparison.Ordinal);

        // Repaired, then damaged again: the operator is told again.
        await File.WriteAllTextAsync(file, sound, Stop);
        Assert.Single((await journal.ReadAsync(Stop)).InForce());
        await File.AppendAllTextAsync(file, damage + "\n", Stop);
        await Assert.ThrowsAsync<TrustedForgesUnreadableException>(() => journal.ReadAsync(Stop));
        Assert.Equal(2, told.Count);
    }

    // The database went away: no more trust than with a file nobody can read.
    [Fact]
    public async Task A_database_that_does_not_answer_trusts_nobody()
    {
        var journal = JournalOf("sqlite");
        await DeclareAsync(journal);
        SqliteSchema.Execute(database!, "DROP TABLE trusted_forge_decisions");

        await Assert.ThrowsAsync<TrustedForgesUnreadableException>(() => journal.ReadAsync(Stop));
        Assert.Single(told);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static RoleTrace By(string person, int day) => new(person, new DateTimeOffset(2027, 1, day, 9, 0, 0, TimeSpan.Zero));

    private static Task DeclareAsync(ForgeTrustJournal journal) =>
        journal.RecordAsync(NewId(), forges => forges.Declare(new ForgeOrganisation(Contoso, ForgeOrganisationName.Named("contoso")!), By("Thomas", 12)), Stop);

    private ForgeTrustJournal JournalOf(string mode) => new(mode == "file"
        ? new FileForgeTrustLines(folder)
        : new DatabaseForgeTrustLines(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder))), told.Add);
}
