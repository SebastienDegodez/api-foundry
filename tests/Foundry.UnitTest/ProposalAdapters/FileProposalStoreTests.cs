using Foundry.Application.Proposal;
using System.Globalization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.Proposal;
using Aggregate = Foundry.Domain.Proposal.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The proposals kept on disk (EP-008-S06, P-I4): they survive a restart, replicas sharing the directory see each other's
/// decisions, a stale save is refused, concurrent mutations of one proposal lose nothing, and a file that is not a proposal
/// is skipped. Real temporary directories, no double.
/// </summary>
public sealed class FileProposalStoreTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly ProposalId One = new("proposal-1");
    private static readonly ReviewItemKey ReadPayment = Key("GET /payments/{id}");
    private static readonly ReviewItemKey CreatePayment = Key("POST /payments");
    private static readonly DateTimeOffset Monday = DateTimeOffset.Parse("2026-11-30T09:00:00Z", CultureInfo.InvariantCulture);

    private static readonly Ruling ByKarim = new(Verdict.Accepted(),
        new DecisionStamp(new Reviewer("Karim"), DateTimeOffset.Parse("2026-11-30T10:00:00Z", CultureInfo.InvariantCulture)));

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-proposals-").FullName;
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task AProposalUnderReviewKeepsEveryFieldAcrossARestart()
    {
        var proposal = Submitted("proposal-1");
        proposal.Decide(ReadPayment, ByKarim);
        proposal.EditPullRequestDescription(new PullRequestText("foundry: payments", "reviewed by Karim"));
        await Store().SaveAsync(proposal, TestContext.Current.CancellationToken);

        var restarted = (await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken))!;

        Assert.Equal(RecordOf(proposal), RecordOf(restarted));
        Assert.Equal(1, restarted.PendingCount());
    }

    [Fact]
    public async Task AnApprovedProposalComesBackWithItsSnapshot()
    {
        var proposal = Submitted("proposal-1");
        proposal.Decide(ReadPayment, ByKarim);
        proposal.Decide(CreatePayment, ByKarim);
        proposal.Approve(new KeepFiles(), new GeneratedText(), new AllPassed());
        await Store().SaveAsync(proposal, TestContext.Current.CancellationToken);

        var restarted = (await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken))!;

        Assert.Equal(RecordOf(proposal), RecordOf(restarted));
        Assert.Equal(proposal.ApprovedSnapshot(), restarted.ApprovedSnapshot());
        Assert.Throws<ProposalAlreadyApprovedException>(() => restarted.Decide(ReadPayment, ByKarim));
    }

    [Fact]
    public async Task TheFileOfAProposalIsNamedByTheDigestOfItsIdInItsTeamSpace()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);

        var file = Assert.Single(Directory.GetFiles(Path.Combine(directory, "payments-team", "proposals"), "*.json"));

        Assert.Equal(64 + ".json".Length, Path.GetFileName(file).Length);
        Assert.DoesNotContain("proposal-1", file, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ATeamSpaceSeesOnlyItsOwnProposalsInTheOrderTheyWereSubmitted()
    {
        await Store(Monday.AddSeconds(60)).SaveAsync(Submitted("proposal-late"), TestContext.Current.CancellationToken);
        await Store(Monday).SaveAsync(Submitted("proposal-early"), TestContext.Current.CancellationToken);
        await Store(Monday).SaveAsync(Submitted("proposal-1", Claims), TestContext.Current.CancellationToken);
        var store = Store();

        Assert.Equal([new ProposalId("proposal-early"), new ProposalId("proposal-late")], IdsOf(await store.AllInAsync(Payments, TestContext.Current.CancellationToken)));
        Assert.Null(await store.FindAsync(One, Payments, TestContext.Current.CancellationToken));
        Assert.NotNull(await store.FindAsync(One, Claims, TestContext.Current.CancellationToken));
        Assert.Empty(await store.AllInAsync(new TeamSpaceId("other-team"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SavingAgainReplacesTheProposalAndKeepsItsFirstSubmission()
    {
        await Store(Monday).SaveAsync(Submitted("proposal-old"), TestContext.Current.CancellationToken);
        var later = Store(Monday.AddHours(1));
        await later.SaveAsync(Submitted("proposal-new"), TestContext.Current.CancellationToken);
        var old = (await later.FindAsync(new ProposalId("proposal-old"), Payments, TestContext.Current.CancellationToken))!;
        old.Decide(ReadPayment, ByKarim);
        await later.SaveAsync(old, TestContext.Current.CancellationToken);

        Assert.Equal([new ProposalId("proposal-old"), new ProposalId("proposal-new")], IdsOf(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken)));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(directory, "payments-team", "proposals"), "*.json").Length);
        Assert.Equal(1, (await Store().FindAsync(new ProposalId("proposal-old"), Payments, TestContext.Current.CancellationToken))!.PendingCount());
    }

    [Fact]
    public async Task TwoReplicasSharingTheDirectorySeeEachOthersDecisions()
    {
        var first = Store();
        var second = Store();
        await first.SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var onSecond = (await second.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        onSecond.Decide(ReadPayment, ByKarim);
        await second.SaveAsync(onSecond, TestContext.Current.CancellationToken);

        Assert.Equal(1, (await first.FindAsync(One, Payments, TestContext.Current.CancellationToken))!.PendingCount());
    }

    [Fact]
    public async Task ADecisionSavedOnAProposalChangedMeanwhileByAnotherReplicaIsRefused()
    {
        var first = Store();
        var second = Store();
        await first.SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var onFirst = (await first.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        var onSecond = (await second.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        onFirst.Decide(ReadPayment, ByKarim);
        onFirst.Decide(CreatePayment, ByKarim);
        onFirst.Approve(new KeepFiles(), new GeneratedText(), new AllPassed());
        await first.SaveAsync(onFirst, TestContext.Current.CancellationToken);

        onSecond.Decide(ReadPayment, new Ruling(Verdict.Rejected(new DecisionReason("late")), ByKarim.Stamp));

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await second.SaveAsync(onSecond, TestContext.Current.CancellationToken));
        Assert.NotNull((await first.FindAsync(One, Payments, TestContext.Current.CancellationToken))!.Delivery());
    }

    [Fact]
    public async Task TwoRequestsOfOneReplicaCannotLoseEachOthersDecision()
    {
        var store = Store();
        await store.SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var once = (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        var twice = (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        once.Decide(ReadPayment, ByKarim);
        await store.SaveAsync(once, TestContext.Current.CancellationToken);
        twice.Decide(CreatePayment, ByKarim);

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await store.SaveAsync(twice, TestContext.Current.CancellationToken));
        Assert.Equal(1, (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!.PendingCount());
    }

    [Fact]
    public async Task AProposalSavedTwiceByTheSameRequestIsNotRefused()
    {
        var store = Store();
        var proposal = Submitted("proposal-1");
        await store.SaveAsync(proposal, TestContext.Current.CancellationToken);
        proposal.Decide(ReadPayment, ByKarim);
        await store.SaveAsync(proposal, TestContext.Current.CancellationToken);
        proposal.Decide(CreatePayment, ByKarim);
        await new RepositoryUnitOfWork(store).CommitAsync(proposal, TestContext.Current.CancellationToken);

        Assert.Equal(0, (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!.PendingCount());
    }

    [Fact]
    public async Task AProposalLoadedThenForgottenIsNotWrittenAgain()
    {
        var store = Store();
        await store.SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var loaded = (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        File.Delete(Assert.Single(Directory.GetFiles(Path.Combine(directory, "payments-team", "proposals"), "*.json")));
        loaded.Decide(ReadPayment, ByKarim);

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await store.SaveAsync(loaded, TestContext.Current.CancellationToken));
        Assert.Empty(await store.AllInAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ConcurrentMutationsOfOneProposalLoseNoDecision()
    {
        await Store().SaveAsync(Submitted("proposal-1", Payments, 12), TestContext.Current.CancellationToken);
        using var giveUp = new CancellationTokenSource(TimeSpan.FromSeconds(60));

        await Task.WhenAll(Enumerable.Range(0, 12).Select(number => Task.Run(async () =>
        {
            var store = Store();
            for (var attempt = 0; attempt < 200; attempt++)
            {
                giveUp.Token.ThrowIfCancellationRequested();
                var proposal = (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
                proposal.Decide(Key("GET /payments/" + number), ByKarim);
                try
                {
                    await store.SaveAsync(proposal, TestContext.Current.CancellationToken);
                    return;
                }
                catch (ProposalChangedMeanwhileException)
                {
                    // another request saved first: load again and decide again
                }
            }

            throw new InvalidOperationException("Request " + number + " never got its save through");
        }, giveUp.Token)));

        Assert.Equal(0, (await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken))!.PendingCount());
        Assert.Single(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task ConcurrentSavesOfNewProposalsNeitherLoseNorDuplicateOne()
    {
        await Task.WhenAll(Enumerable.Range(0, 100).Select(number => Task.Run(async () =>
        {
            var store = Store();
            await store.SaveAsync(Submitted("proposal-" + (number % 25)), TestContext.Current.CancellationToken);
            Assert.True((await store.AllInAsync(Payments, TestContext.Current.CancellationToken)).Count <= 25);
        })));

        Assert.Equal(25, (await Store().AllInAsync(Payments, TestContext.Current.CancellationToken)).Count);
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task WhatFindReturnsIsACopyOfItsOwn()
    {
        var store = Store();
        await store.SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var first = (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        var second = (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;

        first.Decide(ReadPayment, ByKarim);

        Assert.NotSame(first, second);
        Assert.Equal(2, second.PendingCount());
        Assert.Equal(2, (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!.PendingCount());
    }

    [Fact]
    public async Task AFailedWriteLeavesTheFormerDocumentAndNoPartialFile()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var folder = Path.Combine(directory, "payments-team", "proposals");
        var file = Assert.Single(Directory.GetFiles(folder, "*.json"));
        var former = File.ReadAllBytes(file);
        File.Delete(file);
        Directory.CreateDirectory(file); // a directory where the document goes: the move cannot replace it

        await Assert.ThrowsAnyAsync<Exception>(async () => await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken));

        Assert.Empty(Directory.GetFiles(folder, "*.tmp"));
        Directory.Delete(file);
        File.WriteAllBytes(file, former);
        Assert.Equal(2, (await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken))!.PendingCount());
    }

    [Fact]
    public async Task AStaleSaveIsRefusedWhicheverStoreInstanceFoundAndSaved()
    {
        var finder = Store();
        await finder.SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var loaded = (await finder.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        var file = Document(One);
        File.WriteAllText(file, File.ReadAllText(file) + " ");
        loaded.Decide(ReadPayment, ByKarim);

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await Store().SaveAsync(loaded, TestContext.Current.CancellationToken));
        Assert.Equal(2, (await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken))!.PendingCount());
    }

    [Theory]
    [InlineData("nullItem")]
    [InlineData("sameKeyTwice")]
    [InlineData("nullNote")]
    [InlineData("nullContent")]
    public async Task ADocumentThatBreaksTheDomainReadsAsAbsentWithoutThrowingAndTheOthersAreListed(string breakage)
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store().SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken);
        var file = Document(One);
        var document = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!.AsObject();
        var items = document["items"]!.AsArray();
        switch (breakage)
        {
            case "nullItem":
                items.Add(null);
                break;
            case "sameKeyTwice":
                items.Add(items[0]!.DeepClone());
                break;
            case "nullNote":
                document["notes"]!.AsArray().Add(null);
                break;
            default:
                document["delivery"]!["content"] = null;
                break;
        }

        File.WriteAllText(file, document.ToJsonString());
        var store = Store();

        Assert.Null(await store.FindAsync(One, Payments, TestContext.Current.CancellationToken));
        Assert.Equal([new ProposalId("proposal-2")], IdsOf(await store.AllInAsync(Payments, TestContext.Current.CancellationToken)));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public async Task AProposalTooLargeToBeReadBackIsRefusedBeforeAnythingIsReplaced()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var former = File.ReadAllBytes(Document(One));
        var huge = Aggregate.Submit(One, Payments,
            new ProposedContent(new ProposalSubject(ApiIdentity.Of("Payment API", "2.1"), new FileStem("payment-api-2.1")),
                new ProposedFiles([new ProposedFile("examples/a.yaml", new string('x', FileProposalStore.MaximumDocumentBytes))]),
                new CoverageReport([])),
            [ReviewItem.Pending(ReadPayment, new Provenance("nominal"))], [], []);

        var refusal = await Assert.ThrowsAsync<InvalidOperationException>(async () => await Store().SaveAsync(huge, TestContext.Current.CancellationToken));

        Assert.Contains("at most", refusal.Message, StringComparison.Ordinal);
        Assert.Equal(former, File.ReadAllBytes(Document(One)));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(Document(One))!, "*.tmp"));
    }

    [Fact]
    public async Task NonAsciiTextIsWrittenAsItIsNotEscaped()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);

        var text = File.ReadAllText(Document(One));

        Assert.Contains("# été", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\\u00", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ASaveWaitsForTheLockOfAnotherReplicaThenGivesUpWhenItIsHeldTooLong()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var lockFile = Document(One) + ".lock";
        var proposal = (await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        proposal.Decide(ReadPayment, ByKarim);

        var held = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var lockWait = new LockWait(Monday);
        var saving = Task.Run(async () => await Store(lockWait, TimeSpan.FromSeconds(20)).SaveAsync(proposal, TestContext.Current.CancellationToken),
            TestContext.Current.CancellationToken);
        await lockWait.Began.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
        Assert.False(saving.IsCompleted, "the save did not wait for the lock");
        held.Dispose();
        await saving.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
        Assert.Equal(1, (await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken))!.PendingCount());

        var other = (await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        other.Decide(CreatePayment, ByKarim);
        using var heldAgain = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var refusal = await Assert.ThrowsAsync<IOException>(async () => await Store(lockPatience: TimeSpan.FromMilliseconds(200)).SaveAsync(other, TestContext.Current.CancellationToken));
        Assert.Contains("another replica", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnAsynchronousSaveWaitsForTheLockOfAnotherReplicaThenGivesUpOrIsCancelled()
    {
        var token = TestContext.Current.CancellationToken;
        await Store().SaveAsync(Submitted("proposal-1"), token);
        var lockFile = Document(One) + ".lock";
        var proposal = (await Store().FindAsync(One, Payments, token))!;
        proposal.Decide(ReadPayment, ByKarim);

        var held = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var lockWait = new LockWait(Monday);
        var saving = Store(lockWait, TimeSpan.FromSeconds(20)).SaveAsync(proposal, token).AsTask();
        await lockWait.Began.WaitAsync(TimeSpan.FromSeconds(15), token);
        Assert.False(saving.IsCompleted, "the save did not wait for the lock");
        held.Dispose();
        await saving.WaitAsync(TimeSpan.FromSeconds(15), token);
        Assert.Equal(1, (await Store().FindAsync(One, Payments, token))!.PendingCount());

        var other = (await Store().FindAsync(One, Payments, token))!;
        other.Decide(CreatePayment, ByKarim);
        using var heldAgain = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var refusal = await Assert.ThrowsAsync<IOException>(async () => await Store(lockPatience: TimeSpan.FromMilliseconds(200)).SaveAsync(other, token));
        Assert.Contains("another replica", refusal.Message, StringComparison.Ordinal);

        var documentBeforeCancel = await File.ReadAllBytesAsync(Document(One), token);
        using var cancelled = new CancellationTokenSource();
        var waiting = Store(new LockWait(Monday), TimeSpan.FromSeconds(20)).SaveAsync(other, cancelled.Token).AsTask();
        await cancelled.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await waiting);
        Assert.Equal(documentBeforeCancel, await File.ReadAllBytesAsync(Document(One), token));

        heldAgain.Dispose();
        await Store().SaveAsync(other, token);
        Assert.Equal(0, (await Store().FindAsync(One, Payments, token))!.PendingCount());
    }

    [Fact]
    public async Task AnAsynchronousSaveRefusesAProposalChangedMeanwhileAndAnAsynchronousReadSkipsADocumentThatIsNoProposal()
    {
        var token = TestContext.Current.CancellationToken;
        await Store().SaveAsync(Submitted("proposal-1"), token);
        var first = (await Store().FindAsync(One, Payments, token))!;
        var second = (await Store().FindAsync(One, Payments, token))!;
        first.Decide(ReadPayment, ByKarim);
        await Store().SaveAsync(first, token);
        second.Decide(CreatePayment, ByKarim);

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await Store().SaveAsync(second, token));

        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Document(One))!, "garbage.json"), "not json");
        Assert.Equal([One], IdsOf(await Store().AllInAsync(Payments, token)));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public async Task ALinkedTeamFolderOrLockFileIsRefusedBeforeAnythingIsCreated()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team"), outside);

            await Assert.ThrowsAsync<IOException>(async () => await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFileSystemEntries(outside));
            Assert.Null(await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken));
            Assert.Empty(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task ALinkedLockFileIsRefused()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var outside = Path.Combine(Directory.CreateTempSubdirectory("foundry-outside-").FullName, "target");
        try
        {
            File.WriteAllText(outside, "");
            File.Delete(Document(One) + ".lock");
            File.CreateSymbolicLink(Document(One) + ".lock", outside);

            await Assert.ThrowsAsync<IOException>(async () => await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(outside)!, recursive: true);
        }
    }

    [Fact]
    public async Task ACorruptDocumentReadsAsAbsentAndIsReported()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store().SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken);
        File.WriteAllText(Document(One), "{\"id\": ");

        var store = Store();

        Assert.Null(await store.FindAsync(One, Payments, TestContext.Current.CancellationToken));
        Assert.Equal([new ProposalId("proposal-2")], IdsOf(await store.AllInAsync(Payments, TestContext.Current.CancellationToken)));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public async Task ADocumentWithAnInvalidFieldReadsAsAbsentAndIsReported()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var file = Document(One);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"severity\":\"Breaking\"", "\"severity\":\"Nonsense\"", StringComparison.Ordinal));

        Assert.Null(await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken));
        Assert.Contains(skipped, message => message.Contains("Nonsense", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ADocumentMissingARequiredFieldReadsAsAbsent()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        File.WriteAllText(Document(One), "{\"teamSpace\":\"payments-team\"}");

        Assert.Null(await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public async Task AnOversizedDocumentIsNotReadAndIsReported()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        File.WriteAllBytes(Document(One), new byte[FileProposalStore.MaximumDocumentBytes + 1]);

        Assert.Null(await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Contains(skipped, message => message.Contains("larger than", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ADocumentOfAnotherProposalPlacedUnderThisIdIsNotServed()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store().SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken);
        File.Copy(Document(new ProposalId("proposal-2")), Document(One), overwrite: true);

        Assert.Null(await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ALinkOutOfTheStoreIsNeitherReadNorWritten()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
            var proposals = Path.Combine(directory, "payments-team", "proposals");
            Directory.Delete(proposals, recursive: true);
            Directory.CreateSymbolicLink(proposals, outside);

            Assert.Empty(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<IOException>(async () => await Store().SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task TheTeamSpacesHoldingProposalsAreListedInOrderAndOnlyThose()
    {
        await Store().SaveAsync(Submitted("proposal-1", Payments), TestContext.Current.CancellationToken);
        await Store().SaveAsync(Submitted("proposal-1", Claims), TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(directory, "empty-team"));
        Directory.CreateDirectory(Path.Combine(directory, "no-proposals-team", "other"));
        Directory.CreateDirectory(Path.Combine(directory, "Not A Team", "proposals"));
        File.WriteAllText(Path.Combine(directory, "stray-file"), "");

        Assert.Equal([Claims, Payments], await Store().TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Contains(skipped, line => line.Contains("Not A Team", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ANeverUsedDirectoryHoldsNoTeamSpace()
    {
        Directory.Delete(directory, recursive: true);

        Assert.Empty(await Store().TeamSpacesAsync(TestContext.Current.CancellationToken));
        await Store().ForgetSubmittedBeforeAsync(Payments, Monday, TestContext.Current.CancellationToken);
        Directory.CreateDirectory(directory);
    }

    [Fact]
    public async Task TheDocumentOfAnExpiredProposalIsRemovedItsLockFileAndTheOthersStay()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-old"), TestContext.Current.CancellationToken);
        await Store(Monday.AddDays(-1)).SaveAsync(Submitted("proposal-recent"), TestContext.Current.CancellationToken);
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-old", Claims), TestContext.Current.CancellationToken);
        var old = Document(new ProposalId("proposal-old"));
        var recent = Document(new ProposalId("proposal-recent"));
        Assert.True(File.Exists(old + ".lock"));

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(old + ".lock"));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(recent + ".lock"));
        Assert.Equal([new ProposalId("proposal-recent")], IdsOf(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken)));
        Assert.Single(await Store().AllInAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AProposalSubmittedExactlyAtTheCutoffIsKeptAndOneBeforeItIsForgotten()
    {
        await Store(Monday).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store(Monday.AddTicks(-1)).SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken);

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday, TestContext.Current.CancellationToken);

        Assert.Equal([One], IdsOf(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task ASavedAgainProposalExpiresFromItsFirstSubmission()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var later = Store(Monday);
        await later.SaveAsync((await later.FindAsync(One, Payments, TestContext.Current.CancellationToken))!, TestContext.Current.CancellationToken);

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

        Assert.Empty(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WhatWasForgottenStaysGoneAfterARestart()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

        var restarted = Store();

        Assert.Null(await restarted.FindAsync(One, Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await restarted.AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(Directory.GetFiles(Path.Combine(directory, "payments-team", "proposals"), "*.json"));
    }

    [Fact]
    public async Task AProposalLoadedThenForgottenIsNotWrittenBackByItsLateSave()
    {
        var store = Store(Monday.AddDays(-8));
        await store.SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var loaded = (await store.FindAsync(One, Payments, TestContext.Current.CancellationToken))!;
        loaded.Decide(ReadPayment, ByKarim);

        await store.ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await store.SaveAsync(loaded, TestContext.Current.CancellationToken));
        Assert.Empty(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ADocumentThatIsNoProposalExpiresByItsLastWriteAndARecentOneIsKept()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store().SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken);
        File.WriteAllText(Document(One), "{\"id\": ");
        File.SetLastWriteTimeUtc(Document(One), Monday.AddDays(-9).UtcDateTime);
        File.WriteAllText(Document(new ProposalId("proposal-2")), "not json");
        File.SetLastWriteTimeUtc(Document(new ProposalId("proposal-2")), Monday.AddDays(-1).UtcDateTime);

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

        Assert.False(File.Exists(Document(One)));
        Assert.True(File.Exists(Document(new ProposalId("proposal-2"))));
    }

    [Fact]
    public async Task OnlyTheDocumentsOfProposalsAreForgottenNotOtherFilesOfTheFolder()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var proposals = Path.Combine(directory, "payments-team", "proposals");
        File.WriteAllText(Path.Combine(proposals, "notes.txt"), "keep me");
        Directory.CreateDirectory(Path.Combine(proposals, "sub.json"));

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

        Assert.True(File.Exists(Path.Combine(proposals, "notes.txt")));
        Assert.True(Directory.Exists(Path.Combine(proposals, "sub.json")));
        Assert.False(File.Exists(Document(One)));
    }

    [Fact]
    public async Task ALinkedDocumentIsNeitherFollowedNorRemovedAndWhatItPointsAtStays()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
            var target = Path.Combine(outside, "target.json");
            File.Copy(Document(One), target);
            File.Delete(Document(One));
            File.CreateSymbolicLink(Document(One), target);

            await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

            Assert.True(File.Exists(target));
            Assert.NotNull(new FileInfo(Document(One)).LinkTarget);
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task ALinkedProposalsFolderOrTeamFolderIsNotForgottenInto()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
            File.Copy(Document(One), Path.Combine(outside, "a.json"));
            File.Copy(Document(One), Path.Combine(directory, "payments-team", "proposals", "b.json"));
            var proposals = Path.Combine(directory, "payments-team", "proposals");
            Directory.Delete(proposals, recursive: true);
            Directory.CreateSymbolicLink(proposals, outside);

            await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

            Assert.True(File.Exists(Path.Combine(outside, "a.json")));
            Assert.Empty(await Store().TeamSpacesAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task ALinkedTeamFolderIsNotListedNorForgotten()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(outside, "proposals"));
            File.WriteAllText(Path.Combine(outside, "proposals", "x.json"), "{}");
            Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team"), outside);

            Assert.Empty(await Store().TeamSpacesAsync(TestContext.Current.CancellationToken));
            await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddYears(1), TestContext.Current.CancellationToken);

            Assert.True(File.Exists(Path.Combine(outside, "proposals", "x.json")));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task ForgettingWaitsForTheLockOfTheProposalAndThenForgetsIt()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var held = new FileStream(Document(One) + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var lockWait = new LockWait(Monday);
        var forgetting = Task.Run(async () => await Store(lockWait, TimeSpan.FromSeconds(20)).ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken),
            TestContext.Current.CancellationToken);
        await lockWait.Began.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
        Assert.False(forgetting.IsCompleted, "forgetting did not wait for the lock");
        Assert.True(File.Exists(Document(One)));
        held.Dispose();
        await forgetting.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);

        Assert.False(File.Exists(Document(One)));
    }

    [Fact]
    public async Task ASaveDuringForgettingLosesNothingFreshAndNeverWritesAForgottenProposalBack()
    {
        using var giveUp = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var fresh = new ProposalId("proposal-fresh");
        for (var round = 0; round < 15; round++)
        {
            await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
            await Store(Monday).SaveAsync(Submitted("proposal-fresh"), TestContext.Current.CancellationToken);
            var forgetting = Task.Run(async () => await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken), giveUp.Token);
            var saving = Task.Run(async () =>
            {
                var store = Store(Monday);
                var old = await store.FindAsync(One, Payments, TestContext.Current.CancellationToken);
                old?.Decide(ReadPayment, ByKarim);
                var recent = (await store.FindAsync(fresh, Payments, TestContext.Current.CancellationToken))!;
                recent.Decide(ReadPayment, ByKarim);
                await store.SaveAsync(recent, TestContext.Current.CancellationToken);
                await TrySave(store, old);
            }, giveUp.Token);

            await Task.WhenAll(forgetting, saving);

            Assert.Equal(1, (await Store().FindAsync(fresh, Payments, TestContext.Current.CancellationToken))!.PendingCount());
            Assert.Empty(skipped);
            await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);
            Assert.Equal([fresh], IdsOf(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken)));
            await Store(Monday).SaveAsync(Submitted("proposal-fresh"), TestContext.Current.CancellationToken); // start the next round from a fresh proposal
        }
    }

    private static async Task TrySave(FileProposalStore store, Aggregate? proposal)
    {
        try
        {
            if (proposal is not null)
            {
                await store.SaveAsync(proposal, TestContext.Current.CancellationToken);
            }
        }
        catch (ProposalChangedMeanwhileException)
        {
            // forgotten first: the late save is refused, never written back
        }
    }

    [Fact]
    public async Task AsynchronousForgettingRemovesTheExpiredDocumentsKeepsTheCutoffAndTheOthersAndNamesTheTeamSpaces()
    {
        var token = TestContext.Current.CancellationToken;
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-old"), TestContext.Current.CancellationToken);
        await Store(Monday).SaveAsync(Submitted("proposal-cutoff"), TestContext.Current.CancellationToken);
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-old", Claims), TestContext.Current.CancellationToken);
        var old = Document(new ProposalId("proposal-old"));

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday, token);

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(old + ".lock"));
        Assert.Equal([new ProposalId("proposal-cutoff")], IdsOf(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken)));
        Assert.Single(await Store().AllInAsync(Claims, TestContext.Current.CancellationToken));
        Assert.Equal([Claims, Payments], await Store().TeamSpacesAsync(token));
    }

    [Fact]
    public async Task AsynchronousForgettingExpiresADocumentThatIsNoProposalByItsLastWrite()
    {
        await Store().SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store().SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken);
        File.WriteAllText(Document(One), "{\"id\": ");
        File.SetLastWriteTimeUtc(Document(One), Monday.AddDays(-9).UtcDateTime);
        File.WriteAllText(Document(new ProposalId("proposal-2")), "not json");
        File.SetLastWriteTimeUtc(Document(new ProposalId("proposal-2")), Monday.AddDays(-1).UtcDateTime);

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

        Assert.False(File.Exists(Document(One)));
        Assert.True(File.Exists(Document(new ProposalId("proposal-2"))));
    }

    [Fact]
    public async Task AsynchronousForgettingOfANeverUsedDirectoryOrALinkedFolderTouchesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
            File.Copy(Document(One), Path.Combine(outside, "a.json"));
            var proposals = Path.Combine(directory, "payments-team", "proposals");
            Directory.Delete(proposals, recursive: true);
            Directory.CreateSymbolicLink(proposals, outside);

            await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), token);

            Assert.True(File.Exists(Path.Combine(outside, "a.json")));
            Directory.Delete(proposals);
            Directory.Delete(directory, recursive: true);
            await Store().ForgetSubmittedBeforeAsync(Payments, Monday, token);
            Assert.Empty(await Store().TeamSpacesAsync(token));
            Directory.CreateDirectory(directory);
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task AsynchronousForgettingSkipsAProposalWhoseLockStaysHeldAndForgetsTheOthers()
    {
        var token = TestContext.Current.CancellationToken;
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken);
        using var held = new FileStream(Document(One) + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

        await Store(lockPatience: TimeSpan.FromMilliseconds(200)).ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), token);

        Assert.True(File.Exists(Document(One)));
        Assert.False(File.Exists(Document(new ProposalId("proposal-2"))));
        Assert.Contains(skipped, line => line.Contains("another replica", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AsynchronousForgettingStopsWhenItsTokenIsCancelled()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), cancelled.Token));

        Assert.True(File.Exists(Document(One)));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task ForgettingSkipsAProposalWhoseLockStaysHeldAndForgetsTheOthers()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-2"), TestContext.Current.CancellationToken);
        using var held = new FileStream(Document(One) + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

        await Task.Run(async () => await Store(lockPatience: TimeSpan.FromMilliseconds(200)).ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken),
            TestContext.Current.CancellationToken);

        Assert.True(File.Exists(Document(One)));
        Assert.False(File.Exists(Document(new ProposalId("proposal-2"))));
        Assert.Contains(skipped, line => line.Contains("another replica", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AProposalsFolderSwappedForALinkWhileForgettingWaitsIsNeverDeletedThrough()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
            var proposals = Path.Combine(directory, "payments-team", "proposals");
            File.Copy(Document(One), Path.Combine(outside, Path.GetFileName(Document(One))));
            using var held = new FileStream(Document(One) + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            var lockWait = new LockWait(Monday, holdFirstWait: true);
            var forgetting = Task.Run(async () => await Store(lockWait, TimeSpan.FromSeconds(20)).ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken),
                TestContext.Current.CancellationToken);
            await lockWait.Began.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
            Directory.Move(proposals, proposals + ".moved");
            Directory.CreateSymbolicLink(proposals, outside);
            lockWait.Resume();
            held.Dispose();

            await forgetting.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);

            Assert.True(File.Exists(Path.Combine(outside, Path.GetFileName(Document(One)))));
            Assert.Equal([Path.GetFileName(Document(One))], Directory.GetFiles(outside).Select(Path.GetFileName));
            Assert.NotEmpty(skipped);
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task ADocumentAbsentOrLinkedIsNeverAnExpiredOneByItsWriteTime()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            var target = Path.Combine(outside, "t.json");
            File.WriteAllText(target, "not json");
            File.SetLastWriteTimeUtc(target, Monday.AddYears(-1).UtcDateTime);
            var linked = Path.Combine(Path.GetDirectoryName(Document(One))!, new string('a', 64) + ".json");
            File.CreateSymbolicLink(linked, target);

            await Store().ForgetSubmittedBeforeAsync(Payments, Monday, TestContext.Current.CancellationToken);

            Assert.True(File.Exists(target));
            Assert.NotNull(new FileInfo(linked).LinkTarget);
            Assert.False(File.Exists(Document(One)));
            Assert.False(File.Exists(linked + ".lock"));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task AProposalSubmittedAgainOnceItsDocumentWasRemovedIsAFreshOneAndIsKept()
    {
        await Store(Monday.AddDays(-8)).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);
        File.Delete(Document(One));
        await Store(Monday).SaveAsync(Submitted("proposal-1"), TestContext.Current.CancellationToken);

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), TestContext.Current.CancellationToken);

        Assert.NotNull(await Store().FindAsync(One, Payments, TestContext.Current.CancellationToken));
    }

    private FileProposalStore Store(DateTimeOffset? now = null, TimeSpan? lockPatience = null) =>
        new(directory, new FixedTime(now ?? Monday), skipped.Enqueue, lockPatience);

    private FileProposalStore Store(TimeProvider time, TimeSpan lockPatience) =>
        new(directory, time, skipped.Enqueue, lockPatience);

    private string Document(ProposalId id)
    {
        var name = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id.Value)));
        return Path.Combine(directory, "payments-team", "proposals", name + ".json");
    }

    private static Aggregate Submitted(string id, TeamSpaceId? teamSpace = null, int operations = 0)
    {
        var traced = new Provenance("boundary-values", new AlgorithmReference("bva", 2),
            new ItemValues([new ValueProvenance("request.body.amount", "0.01", "contract")],
                [new ItemNote("request.body.currency", "NoConstraint")]),
            new TraceSource(new ScenarioProvenance("payments.feature:12", "#pay"), new RepresentedCalls(3)));
        ReviewItem[] items = operations == 0
            ? [ReviewItem.Pending(ReadPayment, new Provenance("nominal")), ReviewItem.Pending(CreatePayment, traced, Severity.Breaking)]
            : [.. Enumerable.Range(0, operations).Select(number => ReviewItem.Pending(Key("GET /payments/" + number), new Provenance("nominal")))];
        return Aggregate.Submit(new ProposalId(id), teamSpace ?? Payments, Delivery(), items,
            [new Notice(new OperationKey("DELETE /payments/{id}"), "NoExample")],
            [new ProposalNote("ContractUnreadable", ["payment-api-2.1.yaml", "é \"quoted\""])]);
    }

    private static ProposedDelivery Delivery() =>
        new(new ProposedContent(
            new ProposalSubject(ApiIdentity.Of("Payment API", "2.1"), new FileStem("payment-api-2.1")),
            new ProposedFiles([new ProposedFile("examples/payment-api-2.1.examples.yaml", "kind: APIExamples\n# été")]),
            new CoverageReport([new CoverageGap(new OperationKey("POST /payments"), "request.body.currency",
                new Provenance("boundary-values"), "NoConstraint")])),
            new SourceContract("payment-api-2.1.yaml", "openapi: 3.0.3"));

    private static ReviewItemKey Key(string operation) => new(new OperationKey(operation), new ItemName("nominal"));

    private static List<ProposalId> IdsOf(IReadOnlyList<Aggregate> proposals) =>
        [.. proposals.Select(proposal => RecordOf(proposal).OfType<(ProposalId Id, TeamSpaceId Space)>().Single().Id)];

    private static List<object> RecordOf(Aggregate proposal)
    {
        var recorded = new Recorded();
        proposal.RecordTo(recorded);
        return recorded.Told;
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>
    /// A fixed date whose waits are real, and which tells when the store first waits between two tries of a lock: the test
    /// acts while the store is surely waiting, whatever the load of the machine, instead of after a fixed delay. With
    /// <c>holdFirstWait</c>, that first wait lasts until <see cref="Resume"/>, so that nothing the store does races the test.
    /// </summary>
    private sealed class LockWait(DateTimeOffset now, bool holdFirstWait = false) : TimeProvider
    {
        private readonly TaskCompletionSource began = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource resumed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Began => began.Task;

        public void Resume() => resumed.TrySetResult();

        public override DateTimeOffset GetUtcNow() => now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            if (began.TrySetResult() && holdFirstWait)
            {
                resumed.Task.Wait(TimeSpan.FromSeconds(15));
            }

            return base.CreateTimer(callback, state, dueTime, period);
        }
    }

    private sealed class KeepFiles : IRejectionFilter
    {
        public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected) => files;
    }

    private sealed class GeneratedText : IPullRequestWriter
    {
        public PullRequestText Write(Aggregate proposal) => new("generated", "body");
    }

    private sealed class AllPassed : IAsyncDeliveryChecks
    {
        public CheckReport Check(DeliveryCandidate candidate) => candidate.Report(
        [
            CheckResult.Passed(DeliveryCheck.OpenapiValid), CheckResult.Passed(DeliveryCheck.ApiExamplesValid),
            CheckResult.Passed(DeliveryCheck.OperationKeysConform), CheckResult.Passed(DeliveryCheck.BodiesConform),
            CheckResult.Passed(DeliveryCheck.ArazzoValid),
        ]);
    }

    private sealed class Recorded : IProposalRecording
    {
        public List<object> Told { get; } = [];

        public void Identity(ProposalId id, TeamSpaceId teamSpaceId) => Told.Add((id, teamSpaceId));

        public void Delivery(ProposedDelivery proposed) => Told.Add(proposed);

        public void Edited(PullRequestText text) => Told.Add(text);

        public void Approved(DeliveryContent content) => Told.Add(content);

        public void Item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision) =>
            Told.Add((key, provenance, severity, decision));

        public void Notes(IReadOnlyList<ProposalNote> notes) => Told.Add(notes);

        public void Notices(IReadOnlyList<Notice> notices) => Told.Add(notices);
    }
}
