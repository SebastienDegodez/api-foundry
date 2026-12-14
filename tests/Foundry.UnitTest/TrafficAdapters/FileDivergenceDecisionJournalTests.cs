using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.TrafficAdapters;

/// <summary>
/// The divergence decisions kept on disk (E2.10, PRD §11 Audit): read back in their order after a restart, a team space's
/// own only, refused when what the journal holds does not admit them, written in a stable format, a line it cannot read
/// skipped.
/// </summary>
public sealed class FileDivergenceDecisionJournalTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset Noon = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-divergences-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task TheDecisionsAreReadBackInTheirOrderAfterARestart()
    {
        Assert.True(await Journal().RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, Noon), 10, _ => true, TestContext.Current.CancellationToken));
        Assert.True(await Journal().RecordAsync(Payments, Decided("total", DivergenceChoice.RuleIgnored, Noon.AddMinutes(1)), 10, _ => true, TestContext.Current.CancellationToken));

        Assert.Equal([Decided("status", DivergenceChoice.ContractOutdated, Noon), Decided("total", DivergenceChoice.RuleIgnored, Noon.AddMinutes(1))],
            await Journal().DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
        Assert.Single(await Journal().DecisionsAsync(Payments, 1, TestContext.Current.CancellationToken));
        Assert.Empty(await Journal().DecisionsAsync(Claims, 10, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ADecisionTheJournalDoesNotAdmitIsNotKept()
    {
        await Journal().RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, Noon), 10, _ => true, TestContext.Current.CancellationToken);

        var kept = await Journal().RecordAsync(Payments, Decided("total", DivergenceChoice.RuleIgnored, Noon), 10, held => held.Count < 1, TestContext.Current.CancellationToken);

        Assert.False(kept);
        Assert.Single(await Journal().DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ALineIsWrittenInTheJournalFormat()
    {
        await Journal().RecordAsync(Payments, Decided("status", DivergenceChoice.ImplementationSuspect, Noon), 10, _ => true, TestContext.Current.CancellationToken);

        Assert.Equal(
            """{"api":"order-api","version":"1.3","operation":"GET /orders/{id}","part":"response.200","location":"body","field":["status"],"rule":"value-outside-enum","choice":"implementation-suspect","decider":"Nadia","decidedAt":"2026-12-06T12:00:00Z"}""" + "\n",
            File.ReadAllText(Path.Combine(directory, "payments-team", "divergence-decisions.jsonl")));
    }

    [Fact]
    public async Task ALineItCannotReadIsSkippedAndTold()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        File.WriteAllText(Path.Combine(directory, "payments-team", "divergence-decisions.jsonl"),
            "not json\n"
            + """{"api":"order-api","version":"1.3","operation":"GET /orders/{id}","part":"response.200","location":"body","field":["status"],"rule":"value-outside-enum","choice":"contract-outdated","decider":"Nadia","decidedAt":"2026-12-06T12:00:00.250Z","later":"ignored"}""");

        var decided = Assert.Single(await Journal().DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));

        Assert.Equal(Noon.AddMilliseconds(250), decided.Stamp.DecidedAt);
        Assert.Single(skipped);
    }

    [Fact]
    public async Task AFolderWhereTheJournalShouldBeIsRefusedNotReadAsEmpty()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value, "divergence-decisions.jsonl"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await Journal().DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AJournalLinkedOutsideTheStoreIsRefused()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);

            await Assert.ThrowsAsync<IOException>(async () => await Journal().RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, Noon), 10, _ => true, TestContext.Current.CancellationToken));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task AJournalHeldByAnotherReplicaBeyondThePatienceIsRefused()
    {
        await Journal().RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, Noon), 10, _ => true, TestContext.Current.CancellationToken);
        using var held = new FileStream(Path.Combine(directory, "payments-team", "divergence-decisions.jsonl"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var impatient = new FileDivergenceDecisionJournal(directory, patience: TimeSpan.Zero);

        await Assert.ThrowsAsync<IOException>(async () => await impatient.RecordAsync(Payments, Decided("total", DivergenceChoice.RuleIgnored, Noon), 10, _ => true, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<IOException>(async () => await impatient.DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnAccentedDeciderIsWrittenAsItIs()
    {
        await Journal().RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, Noon, "Zoé"), 10, _ => true, TestContext.Current.CancellationToken);

        Assert.Contains("\"decider\":\"Zoé\"", File.ReadAllText(Path.Combine(directory, "payments-team", "divergence-decisions.jsonl")), StringComparison.Ordinal);
        Assert.Equal([Decided("status", DivergenceChoice.ContractOutdated, Noon, "Zoé")], await Journal().DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ABlankDirectoryIsRefused(string blank)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FileDivergenceDecisionJournal(blank));
    }

    [Theory]
    [InlineData("Record", "teamSpaceId")]
    [InlineData("Record", "decided")]
    [InlineData("Record", "admits")]
    [InlineData("Decisions", "teamSpaceId")]
    public async Task EveryArgumentIsRequired(string member, string parameter)
    {
        var decided = Decided("status", DivergenceChoice.ContractOutdated, Noon);
        Func<Task> call = (member, parameter) switch
        {
            ("Record", "teamSpaceId") => async () => await Journal().RecordAsync(null!, decided, 10, _ => true, TestContext.Current.CancellationToken),
            ("Record", "decided") => async () => await Journal().RecordAsync(Payments, null!, 10, _ => true, TestContext.Current.CancellationToken),
            ("Record", _) => async () => await Journal().RecordAsync(Payments, decided, 10, null!, TestContext.Current.CancellationToken),
            _ => async () => await Journal().DecisionsAsync(null!, 10, TestContext.Current.CancellationToken),
        };

        await Assert.ThrowsAsync<ArgumentNullException>(parameter, call);
    }

    [Fact]
    public async Task The_decisions_kept_asynchronously_are_read_back_and_a_refused_one_is_not_kept()
    {
        var token = TestContext.Current.CancellationToken;

        Assert.True(await Journal().RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, Noon), 10, _ => true, token));
        Assert.False(await Journal().RecordAsync(Payments, Decided("total", DivergenceChoice.RuleIgnored, Noon), 10, _ => false, token));

        var kept = Assert.Single(await Journal().DecisionsAsync(Payments, 10, token));
        Assert.Equal(Decided("status", DivergenceChoice.ContractOutdated, Noon), kept);
        Assert.Empty(await Journal().DecisionsAsync(Claims, 10, token));
    }

    private FileDivergenceDecisionJournal Journal() => new(directory, skipped.Add);

    private static DivergenceDecided Decided(string field, DivergenceChoice choice, DateTimeOffset at, string decider = "Nadia") => new(
        new DivergenceVerdict(
            new DivergenceSubject(ApiIdentity.Of("order-api", "1.3"),
                new DivergencePoint(new OperationKey("GET /orders/{id}"),
                    new DivergenceKey(new DivergencePlace("response.200", new DivergenceField(DivergenceLocation.Body, new FieldPath(new ValueList<string>([field])))),
                        DivergenceRule.ValueOutsideEnum))),
            choice),
        new DivergenceStamp(new Decider(decider), at));
}
