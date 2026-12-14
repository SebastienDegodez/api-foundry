using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The decision journal kept on disk (E1.13, PRD §11 Audit): it survives a restart, keeps the order, reads only the team
/// space's own file, skips a line it cannot read and keeps a stable format.
/// </summary>
public sealed class FileDecisionJournalTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset Noon = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-decisions-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public void TheDecisionsAreReadBackInTheirOrderAfterARestart()
    {
        Journal().Record(Payments, Decided("nominal-1", Verdict.Accepted(), Noon));
        Journal().Record(Payments, Decided("nominal-2", Verdict.AutomaticallyAccepted(new DecisionReason("team rule nominal")), Noon.AddMinutes(1)));

        var decisions = Journal().Decisions(Payments);

        Assert.Equal([Decided("nominal-1", Verdict.Accepted(), Noon),
            Decided("nominal-2", Verdict.AutomaticallyAccepted(new DecisionReason("team rule nominal")), Noon.AddMinutes(1))], decisions);
    }

    [Fact]
    public void ATeamSpaceReadsItsOwnJournalOnly()
    {
        Journal().Record(Payments, Decided("nominal-1", Verdict.Accepted(), Noon));

        Assert.Empty(Journal().Decisions(Claims));
    }

    [Fact]
    public void ALineIsWrittenInTheJournalFormat()
    {
        Journal().Record(Payments, Decided("nominal-1", Verdict.AutomaticallyAccepted(new DecisionReason("rule")), Noon));

        Assert.Equal(
            """{"proposalId":"proposal-1","operation":"GET /orders/{id}","itemName":"nominal-1","decision":"AUTOMATICALLY_ACCEPTED","reason":"rule","reviewer":"Nadia","decidedAt":"2026-12-06T12:00:00Z"}""" + "\n",
            File.ReadAllText(Path.Combine(directory, "payments-team", "decisions.jsonl")));
    }

    [Fact]
    public void ALineIsReadWithItsFractionOfASecond()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        File.WriteAllText(Path.Combine(directory, "payments-team", "decisions.jsonl"),
            """{"proposalId":"proposal-1","operation":"GET /orders/{id}","itemName":"nominal-1","decision":"REJECTED","reason":"wrong size","reviewer":"Nadia","decidedAt":"2026-12-06T12:00:00.250Z","later":"ignored"}""" + "\n");

        var decided = Assert.Single(Journal().Decisions(Payments));

        Assert.Equal(Decided("nominal-1", Verdict.Rejected(new DecisionReason("wrong size")), Noon.AddMilliseconds(250)), decided);
    }

    [Fact]
    public void ATornLineOrAnUnknownDecisionIsSkippedAndReported()
    {
        Journal().Record(Payments, Decided("nominal-1", Verdict.Accepted(), Noon));
        File.AppendAllText(Path.Combine(directory, "payments-team", "decisions.jsonl"),
            """{"proposalId":"proposal-1","operation":"GET /orders/{id}","itemName":"nominal-2","decision":"ESCALATED","reason":"","reviewer":"Nadia","decidedAt":"2026-12-06T12:00:00Z"}""" + "\n{\"proposalId\":\"pro");

        var decisions = Journal().Decisions(Payments);

        Assert.Equal([Decided("nominal-1", Verdict.Accepted(), Noon)], decisions);
        Assert.Equal(2, skipped.Count);
    }

    [Fact]
    public async Task TheDecisionsAreKeptAndReadBackAsynchronouslyAndATornLineOrAnUnknownDecisionIsSkippedAndReported()
    {
        var token = TestContext.Current.CancellationToken;
        Assert.Empty(await Journal().DecisionsAsync(Payments, token));
        await Journal().RecordAsync(Payments, Decided("nominal-1", Verdict.Accepted(), Noon), token);
        File.AppendAllText(Path.Combine(directory, "payments-team", "decisions.jsonl"),
            """{"proposalId":"proposal-1","operation":"GET /orders/{id}","itemName":"nominal-2","decision":"ESCALATED","reason":"","reviewer":"Nadia","decidedAt":"2026-12-06T12:00:00Z"}""" + "\n{\"proposalId\":\"pro");
        await Journal().RecordAsync(Payments, Decided("nominal-3", Verdict.Accepted(), Noon.AddMinutes(1)), token);

        var decisions = await Journal().DecisionsAsync(Payments, token);

        Assert.Equal([Decided("nominal-1", Verdict.Accepted(), Noon), Decided("nominal-3", Verdict.Accepted(), Noon.AddMinutes(1))], decisions);
        Assert.Equal(2, skipped.Count);
        Assert.Empty(await Journal().DecisionsAsync(Claims, token));
    }

    [Fact]
    public void ConcurrentRecordsKeepEveryLineWhole()
    {
        Parallel.For(0, 50, index => Journal().Record(Payments, Decided("nominal-" + index, Verdict.Accepted(), Noon)));

        Assert.Equal(50, Journal().Decisions(Payments).Count);
        Assert.Empty(skipped);
    }

    [Fact]
    public void ADecisionRecordedAfterATornLineStartsALineOfItsOwn()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        File.WriteAllText(Path.Combine(directory, "payments-team", "decisions.jsonl"), "{\"proposalId\":\"pro");

        Journal().Record(Payments, Decided("nominal-1", Verdict.Accepted(), Noon));

        Assert.Equal([Decided("nominal-1", Verdict.Accepted(), Noon)], Journal().Decisions(Payments));
        Assert.Single(skipped);
    }

    [Fact]
    public void ALineWithoutItsItemIsSkipped()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        File.WriteAllText(Path.Combine(directory, "payments-team", "decisions.jsonl"),
            """{"proposalId":"proposal-1","operation":"GET /orders/{id}","decision":"ACCEPTED","reason":"","reviewer":"Nadia","decidedAt":"2026-12-06T12:00:00Z"}""" + "\n");

        Assert.Empty(Journal().Decisions(Payments));
        Assert.Single(skipped);
    }

    [Fact]
    public void AnAccentedReasonIsWrittenAsItIs()
    {
        Journal().Record(Payments, Decided("nominal-1", Verdict.Rejected(new DecisionReason("taille érronée")), Noon));

        Assert.Contains("\"reason\":\"taille érronée\"", File.ReadAllText(Path.Combine(directory, "payments-team", "decisions.jsonl")), StringComparison.Ordinal);
        Assert.Equal([Decided("nominal-1", Verdict.Rejected(new DecisionReason("taille érronée")), Noon)], Journal().Decisions(Payments));
    }

    [Fact]
    public void AFolderWhereTheJournalShouldBeIsRefusedNotReadAsEmpty()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", "decisions.jsonl"));

        Assert.Throws<UnauthorizedAccessException>(() => Journal().Decisions(Payments));
    }

    [Fact]
    public void AJournalLinkedOutsideTheStoreIsRefused()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);

            Assert.Throws<IOException>(() => Journal().Record(Payments, Decided("nominal-1", Verdict.Accepted(), Noon)));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public void AJournalHeldByAnotherReplicaBeyondThePatienceIsRefused()
    {
        Journal().Record(Payments, Decided("nominal-1", Verdict.Accepted(), Noon));
        using var held = new FileStream(Path.Combine(directory, "payments-team", "decisions.jsonl"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var impatient = new FileDecisionJournal(directory, patience: TimeSpan.Zero);

        Assert.Throws<IOException>(() => impatient.Record(Payments, Decided("nominal-2", Verdict.Accepted(), Noon)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ABlankDirectoryIsRefused(string blank)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FileDecisionJournal(blank));
    }

    [Theory]
    [InlineData("Record", "teamSpaceId")]
    [InlineData("Record", "decided")]
    [InlineData("Decisions", "teamSpaceId")]
    public void EveryArgumentIsRequired(string member, string parameter)
    {
        Action call = (member, parameter) switch
        {
            ("Record", "teamSpaceId") => () => Journal().Record(null!, Decided("nominal-1", Verdict.Accepted(), Noon)),
            ("Record", _) => () => Journal().Record(Payments, null!),
            _ => () => Journal().Decisions(null!),
        };

        Assert.Throws<ArgumentNullException>(parameter, call);
    }

    private FileDecisionJournal Journal() => new(directory, reason => { lock (skipped) { skipped.Add(reason); } });

    private static ProposalItemDecided Decided(string item, Verdict verdict, DateTimeOffset at) => new(
        new DecidedItem(new ProposalId("proposal-1"), new ReviewItemKey(new OperationKey("GET /orders/{id}"), new ItemName(item))),
        new Ruling(verdict, new DecisionStamp(new Reviewer("Nadia"), at)));
}
