using Foundry.Application.Proposal;
using System.Globalization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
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
    public void AProposalUnderReviewKeepsEveryFieldAcrossARestart()
    {
        var proposal = Submitted("proposal-1");
        proposal.Decide(ReadPayment, ByKarim);
        proposal.EditPullRequestDescription(new PullRequestText("foundry: payments", "reviewed by Karim"));
        Store().Save(proposal);

        var restarted = Store().Find(One, Payments)!;

        Assert.Equal(RecordOf(proposal), RecordOf(restarted));
        Assert.Equal(1, restarted.PendingCount());
    }

    [Fact]
    public void AnApprovedProposalComesBackWithItsSnapshot()
    {
        var proposal = Submitted("proposal-1");
        proposal.Decide(ReadPayment, ByKarim);
        proposal.Decide(CreatePayment, ByKarim);
        proposal.Approve(new KeepFiles(), new GeneratedText(), new AllPassed());
        Store().Save(proposal);

        var restarted = Store().Find(One, Payments)!;

        Assert.Equal(RecordOf(proposal), RecordOf(restarted));
        Assert.Equal(proposal.ApprovedSnapshot(), restarted.ApprovedSnapshot());
        Assert.Throws<ProposalAlreadyApprovedException>(() => restarted.Decide(ReadPayment, ByKarim));
    }

    [Fact]
    public void TheFileOfAProposalIsNamedByTheDigestOfItsIdInItsTeamSpace()
    {
        Store().Save(Submitted("proposal-1"));

        var file = Assert.Single(Directory.GetFiles(Path.Combine(directory, "payments-team", "proposals"), "*.json"));

        Assert.Equal(64 + ".json".Length, Path.GetFileName(file).Length);
        Assert.DoesNotContain("proposal-1", file, StringComparison.Ordinal);
    }

    [Fact]
    public void ATeamSpaceSeesOnlyItsOwnProposalsInTheOrderTheyWereSubmitted()
    {
        Store(Monday.AddSeconds(60)).Save(Submitted("proposal-late"));
        Store(Monday).Save(Submitted("proposal-early"));
        Store(Monday).Save(Submitted("proposal-1", Claims));
        var store = Store();

        Assert.Equal([new ProposalId("proposal-early"), new ProposalId("proposal-late")], IdsOf(store.AllIn(Payments)));
        Assert.Null(store.Find(One, Payments));
        Assert.NotNull(store.Find(One, Claims));
        Assert.Empty(store.AllIn(new TeamSpaceId("other-team")));
    }

    [Fact]
    public void SavingAgainReplacesTheProposalAndKeepsItsFirstSubmission()
    {
        Store(Monday).Save(Submitted("proposal-old"));
        var later = Store(Monday.AddHours(1));
        later.Save(Submitted("proposal-new"));
        var old = later.Find(new ProposalId("proposal-old"), Payments)!;
        old.Decide(ReadPayment, ByKarim);
        later.Save(old);

        Assert.Equal([new ProposalId("proposal-old"), new ProposalId("proposal-new")], IdsOf(Store().AllIn(Payments)));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(directory, "payments-team", "proposals"), "*.json").Length);
        Assert.Equal(1, Store().Find(new ProposalId("proposal-old"), Payments)!.PendingCount());
    }

    [Fact]
    public void TwoReplicasSharingTheDirectorySeeEachOthersDecisions()
    {
        var first = Store();
        var second = Store();
        first.Save(Submitted("proposal-1"));
        var onSecond = second.Find(One, Payments)!;
        onSecond.Decide(ReadPayment, ByKarim);
        second.Save(onSecond);

        Assert.Equal(1, first.Find(One, Payments)!.PendingCount());
    }

    [Fact]
    public void ADecisionSavedOnAProposalChangedMeanwhileByAnotherReplicaIsRefused()
    {
        var first = Store();
        var second = Store();
        first.Save(Submitted("proposal-1"));
        var onFirst = first.Find(One, Payments)!;
        var onSecond = second.Find(One, Payments)!;
        onFirst.Decide(ReadPayment, ByKarim);
        onFirst.Decide(CreatePayment, ByKarim);
        onFirst.Approve(new KeepFiles(), new GeneratedText(), new AllPassed());
        first.Save(onFirst);

        onSecond.Decide(ReadPayment, new Ruling(Verdict.Rejected(new DecisionReason("late")), ByKarim.Stamp));

        Assert.Throws<ProposalChangedMeanwhileException>(() => second.Save(onSecond));
        Assert.NotNull(first.Find(One, Payments)!.Delivery());
    }

    [Fact]
    public void TwoRequestsOfOneReplicaCannotLoseEachOthersDecision()
    {
        var store = Store();
        store.Save(Submitted("proposal-1"));
        var once = store.Find(One, Payments)!;
        var twice = store.Find(One, Payments)!;
        once.Decide(ReadPayment, ByKarim);
        store.Save(once);
        twice.Decide(CreatePayment, ByKarim);

        Assert.Throws<ProposalChangedMeanwhileException>(() => store.Save(twice));
        Assert.Equal(1, store.Find(One, Payments)!.PendingCount());
    }

    [Fact]
    public void AProposalSavedTwiceByTheSameRequestIsNotRefused()
    {
        var store = Store();
        var proposal = Submitted("proposal-1");
        store.Save(proposal);
        proposal.Decide(ReadPayment, ByKarim);
        store.Save(proposal);
        proposal.Decide(CreatePayment, ByKarim);
        new RepositoryUnitOfWork(store).Commit(proposal);

        Assert.Equal(0, store.Find(One, Payments)!.PendingCount());
    }

    [Fact]
    public void AProposalLoadedThenForgottenIsNotWrittenAgain()
    {
        var store = Store();
        store.Save(Submitted("proposal-1"));
        var loaded = store.Find(One, Payments)!;
        File.Delete(Assert.Single(Directory.GetFiles(Path.Combine(directory, "payments-team", "proposals"), "*.json")));
        loaded.Decide(ReadPayment, ByKarim);

        Assert.Throws<ProposalChangedMeanwhileException>(() => store.Save(loaded));
        Assert.Empty(store.AllIn(Payments));
    }

    [Fact]
    public async Task ConcurrentMutationsOfOneProposalLoseNoDecision()
    {
        Store().Save(Submitted("proposal-1", Payments, 12));
        using var giveUp = new CancellationTokenSource(TimeSpan.FromSeconds(60));

        await Task.WhenAll(Enumerable.Range(0, 12).Select(number => Task.Run(() =>
        {
            var store = Store();
            for (var attempt = 0; attempt < 200; attempt++)
            {
                giveUp.Token.ThrowIfCancellationRequested();
                var proposal = store.Find(One, Payments)!;
                proposal.Decide(Key("GET /payments/" + number), ByKarim);
                try
                {
                    store.Save(proposal);
                    return;
                }
                catch (ProposalChangedMeanwhileException)
                {
                    // another request saved first: load again and decide again
                }
            }

            throw new InvalidOperationException("Request " + number + " never got its save through");
        }, giveUp.Token)));

        Assert.Equal(0, Store().Find(One, Payments)!.PendingCount());
        Assert.Single(Store().AllIn(Payments));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task ConcurrentSavesOfNewProposalsNeitherLoseNorDuplicateOne()
    {
        await Task.WhenAll(Enumerable.Range(0, 100).Select(number => Task.Run(() =>
        {
            var store = Store();
            store.Save(Submitted("proposal-" + (number % 25)));
            Assert.True(store.AllIn(Payments).Count <= 25);
        })));

        Assert.Equal(25, Store().AllIn(Payments).Count);
        Assert.Empty(skipped);
    }

    [Fact]
    public void WhatFindReturnsIsACopyOfItsOwn()
    {
        var store = Store();
        store.Save(Submitted("proposal-1"));
        var first = store.Find(One, Payments)!;
        var second = store.Find(One, Payments)!;

        first.Decide(ReadPayment, ByKarim);

        Assert.NotSame(first, second);
        Assert.Equal(2, second.PendingCount());
        Assert.Equal(2, store.Find(One, Payments)!.PendingCount());
    }

    [Fact]
    public void AFailedWriteLeavesTheFormerDocumentAndNoPartialFile()
    {
        Store().Save(Submitted("proposal-1"));
        var folder = Path.Combine(directory, "payments-team", "proposals");
        var file = Assert.Single(Directory.GetFiles(folder, "*.json"));
        var former = File.ReadAllBytes(file);
        File.Delete(file);
        Directory.CreateDirectory(file); // a directory where the document goes: the move cannot replace it

        Assert.ThrowsAny<Exception>(() => Store().Save(Submitted("proposal-1")));

        Assert.Empty(Directory.GetFiles(folder, "*.tmp"));
        Directory.Delete(file);
        File.WriteAllBytes(file, former);
        Assert.Equal(2, Store().Find(One, Payments)!.PendingCount());
    }

    [Fact]
    public void AStaleSaveIsRefusedWhicheverStoreInstanceFoundAndSaved()
    {
        var finder = Store();
        finder.Save(Submitted("proposal-1"));
        var loaded = finder.Find(One, Payments)!;
        var file = Document(One);
        File.WriteAllText(file, File.ReadAllText(file) + " ");
        loaded.Decide(ReadPayment, ByKarim);

        Assert.Throws<ProposalChangedMeanwhileException>(() => Store().Save(loaded));
        Assert.Equal(2, Store().Find(One, Payments)!.PendingCount());
    }

    [Theory]
    [InlineData("nullItem")]
    [InlineData("sameKeyTwice")]
    [InlineData("nullNote")]
    [InlineData("nullContent")]
    public void ADocumentThatBreaksTheDomainReadsAsAbsentWithoutThrowingAndTheOthersAreListed(string breakage)
    {
        Store().Save(Submitted("proposal-1"));
        Store().Save(Submitted("proposal-2"));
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

        Assert.Null(store.Find(One, Payments));
        Assert.Equal([new ProposalId("proposal-2")], IdsOf(store.AllIn(Payments)));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public void AProposalTooLargeToBeReadBackIsRefusedBeforeAnythingIsReplaced()
    {
        Store().Save(Submitted("proposal-1"));
        var former = File.ReadAllBytes(Document(One));
        var huge = Aggregate.Submit(One, Payments,
            new ProposedContent(new ProposalSubject(ApiIdentity.Of("Payment API", "2.1"), new FileStem("payment-api-2.1")),
                new ProposedFiles([new ProposedFile("examples/a.yaml", new string('x', FileProposalStore.MaximumDocumentBytes))]),
                new CoverageReport([])),
            [ReviewItem.Pending(ReadPayment, new Provenance("nominal"))], [], []);

        var refusal = Assert.Throws<InvalidOperationException>(() => Store().Save(huge));

        Assert.Contains("at most", refusal.Message, StringComparison.Ordinal);
        Assert.Equal(former, File.ReadAllBytes(Document(One)));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(Document(One))!, "*.tmp"));
    }

    [Fact]
    public void NonAsciiTextIsWrittenAsItIsNotEscaped()
    {
        Store().Save(Submitted("proposal-1"));

        var text = File.ReadAllText(Document(One));

        Assert.Contains("# été", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\\u00", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ASaveWaitsForTheLockOfAnotherReplicaThenGivesUpWhenItIsHeldTooLong()
    {
        Store().Save(Submitted("proposal-1"));
        var lockFile = Document(One) + ".lock";
        var proposal = Store().Find(One, Payments)!;
        proposal.Decide(ReadPayment, ByKarim);

        var held = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var lockWait = new LockWait(Monday);
        var saving = Task.Run(() => Store(lockWait, TimeSpan.FromSeconds(20)).Save(proposal),
            TestContext.Current.CancellationToken);
        await lockWait.Began.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
        Assert.False(saving.IsCompleted, "the save did not wait for the lock");
        held.Dispose();
        await saving.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
        Assert.Equal(1, Store().Find(One, Payments)!.PendingCount());

        var other = Store().Find(One, Payments)!;
        other.Decide(CreatePayment, ByKarim);
        using var heldAgain = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var refusal = Assert.Throws<IOException>(() => Store(lockPatience: TimeSpan.FromMilliseconds(200)).Save(other));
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
    public void ALinkedTeamFolderOrLockFileIsRefusedBeforeAnythingIsCreated()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team"), outside);

            Assert.Throws<IOException>(() => Store().Save(Submitted("proposal-1")));
            Assert.Empty(Directory.GetFileSystemEntries(outside));
            Assert.Null(Store().Find(One, Payments));
            Assert.Empty(Store().AllIn(Payments));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public void ALinkedLockFileIsRefused()
    {
        Store().Save(Submitted("proposal-1"));
        var outside = Path.Combine(Directory.CreateTempSubdirectory("foundry-outside-").FullName, "target");
        try
        {
            File.WriteAllText(outside, "");
            File.Delete(Document(One) + ".lock");
            File.CreateSymbolicLink(Document(One) + ".lock", outside);

            Assert.Throws<IOException>(() => Store().Save(Submitted("proposal-1")));
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(outside)!, recursive: true);
        }
    }

    [Fact]
    public void ACorruptDocumentReadsAsAbsentAndIsReported()
    {
        Store().Save(Submitted("proposal-1"));
        Store().Save(Submitted("proposal-2"));
        File.WriteAllText(Document(One), "{\"id\": ");

        var store = Store();

        Assert.Null(store.Find(One, Payments));
        Assert.Equal([new ProposalId("proposal-2")], IdsOf(store.AllIn(Payments)));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public void ADocumentWithAnInvalidFieldReadsAsAbsentAndIsReported()
    {
        Store().Save(Submitted("proposal-1"));
        var file = Document(One);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"severity\":\"Breaking\"", "\"severity\":\"Nonsense\"", StringComparison.Ordinal));

        Assert.Null(Store().Find(One, Payments));
        Assert.Contains(skipped, message => message.Contains("Nonsense", StringComparison.Ordinal));
    }

    [Fact]
    public void ADocumentMissingARequiredFieldReadsAsAbsent()
    {
        Store().Save(Submitted("proposal-1"));
        File.WriteAllText(Document(One), "{\"teamSpace\":\"payments-team\"}");

        Assert.Null(Store().Find(One, Payments));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public void AnOversizedDocumentIsNotReadAndIsReported()
    {
        Store().Save(Submitted("proposal-1"));
        File.WriteAllBytes(Document(One), new byte[FileProposalStore.MaximumDocumentBytes + 1]);

        Assert.Null(Store().Find(One, Payments));
        Assert.Empty(Store().AllIn(Payments));
        Assert.Contains(skipped, message => message.Contains("larger than", StringComparison.Ordinal));
    }

    [Fact]
    public void ADocumentOfAnotherProposalPlacedUnderThisIdIsNotServed()
    {
        Store().Save(Submitted("proposal-1"));
        Store().Save(Submitted("proposal-2"));
        File.Copy(Document(new ProposalId("proposal-2")), Document(One), overwrite: true);

        Assert.Null(Store().Find(One, Payments));
    }

    [Fact]
    public void ALinkOutOfTheStoreIsNeitherReadNorWritten()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Store().Save(Submitted("proposal-1"));
            var proposals = Path.Combine(directory, "payments-team", "proposals");
            Directory.Delete(proposals, recursive: true);
            Directory.CreateSymbolicLink(proposals, outside);

            Assert.Empty(Store().AllIn(Payments));
            Assert.Throws<IOException>(() => Store().Save(Submitted("proposal-2")));
            Assert.Empty(Directory.GetFiles(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public void TheTeamSpacesHoldingProposalsAreListedInOrderAndOnlyThose()
    {
        Store().Save(Submitted("proposal-1", Payments));
        Store().Save(Submitted("proposal-1", Claims));
        Directory.CreateDirectory(Path.Combine(directory, "empty-team"));
        Directory.CreateDirectory(Path.Combine(directory, "no-proposals-team", "other"));
        Directory.CreateDirectory(Path.Combine(directory, "Not A Team", "proposals"));
        File.WriteAllText(Path.Combine(directory, "stray-file"), "");

        Assert.Equal([Claims, Payments], Store().TeamSpaces());
        Assert.Contains(skipped, line => line.Contains("Not A Team", StringComparison.Ordinal));
    }

    [Fact]
    public void ANeverUsedDirectoryHoldsNoTeamSpace()
    {
        Directory.Delete(directory, recursive: true);

        Assert.Empty(Store().TeamSpaces());
        Store().ForgetSubmittedBefore(Payments, Monday);
        Directory.CreateDirectory(directory);
    }

    [Fact]
    public void TheDocumentOfAnExpiredProposalIsRemovedItsLockFileAndTheOthersStay()
    {
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-old"));
        Store(Monday.AddDays(-1)).Save(Submitted("proposal-recent"));
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-old", Claims));
        var old = Document(new ProposalId("proposal-old"));
        var recent = Document(new ProposalId("proposal-recent"));
        Assert.True(File.Exists(old + ".lock"));

        Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(old + ".lock"));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(recent + ".lock"));
        Assert.Equal([new ProposalId("proposal-recent")], IdsOf(Store().AllIn(Payments)));
        Assert.Single(Store().AllIn(Claims));
    }

    [Fact]
    public void AProposalSubmittedExactlyAtTheCutoffIsKeptAndOneBeforeItIsForgotten()
    {
        Store(Monday).Save(Submitted("proposal-1"));
        Store(Monday.AddTicks(-1)).Save(Submitted("proposal-2"));

        Store().ForgetSubmittedBefore(Payments, Monday);

        Assert.Equal([One], IdsOf(Store().AllIn(Payments)));
    }

    [Fact]
    public void ASavedAgainProposalExpiresFromItsFirstSubmission()
    {
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
        var later = Store(Monday);
        later.Save(later.Find(One, Payments)!);

        Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

        Assert.Empty(Store().AllIn(Payments));
    }

    [Fact]
    public void WhatWasForgottenStaysGoneAfterARestart()
    {
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
        Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

        var restarted = Store();

        Assert.Null(restarted.Find(One, Payments));
        Assert.Empty(restarted.AllIn(Payments));
        Assert.Empty(Directory.GetFiles(Path.Combine(directory, "payments-team", "proposals"), "*.json"));
    }

    [Fact]
    public void AProposalLoadedThenForgottenIsNotWrittenBackByItsLateSave()
    {
        var store = Store(Monday.AddDays(-8));
        store.Save(Submitted("proposal-1"));
        var loaded = store.Find(One, Payments)!;
        loaded.Decide(ReadPayment, ByKarim);

        store.ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

        Assert.Throws<ProposalChangedMeanwhileException>(() => store.Save(loaded));
        Assert.Empty(Store().AllIn(Payments));
    }

    [Fact]
    public void ADocumentThatIsNoProposalExpiresByItsLastWriteAndARecentOneIsKept()
    {
        Store().Save(Submitted("proposal-1"));
        Store().Save(Submitted("proposal-2"));
        File.WriteAllText(Document(One), "{\"id\": ");
        File.SetLastWriteTimeUtc(Document(One), Monday.AddDays(-9).UtcDateTime);
        File.WriteAllText(Document(new ProposalId("proposal-2")), "not json");
        File.SetLastWriteTimeUtc(Document(new ProposalId("proposal-2")), Monday.AddDays(-1).UtcDateTime);

        Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

        Assert.False(File.Exists(Document(One)));
        Assert.True(File.Exists(Document(new ProposalId("proposal-2"))));
    }

    [Fact]
    public void OnlyTheDocumentsOfProposalsAreForgottenNotOtherFilesOfTheFolder()
    {
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
        var proposals = Path.Combine(directory, "payments-team", "proposals");
        File.WriteAllText(Path.Combine(proposals, "notes.txt"), "keep me");
        Directory.CreateDirectory(Path.Combine(proposals, "sub.json"));

        Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

        Assert.True(File.Exists(Path.Combine(proposals, "notes.txt")));
        Assert.True(Directory.Exists(Path.Combine(proposals, "sub.json")));
        Assert.False(File.Exists(Document(One)));
    }

    [Fact]
    public void ALinkedDocumentIsNeitherFollowedNorRemovedAndWhatItPointsAtStays()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
            var target = Path.Combine(outside, "target.json");
            File.Copy(Document(One), target);
            File.Delete(Document(One));
            File.CreateSymbolicLink(Document(One), target);

            Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

            Assert.True(File.Exists(target));
            Assert.NotNull(new FileInfo(Document(One)).LinkTarget);
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public void ALinkedProposalsFolderOrTeamFolderIsNotForgottenInto()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
            File.Copy(Document(One), Path.Combine(outside, "a.json"));
            File.Copy(Document(One), Path.Combine(directory, "payments-team", "proposals", "b.json"));
            var proposals = Path.Combine(directory, "payments-team", "proposals");
            Directory.Delete(proposals, recursive: true);
            Directory.CreateSymbolicLink(proposals, outside);

            Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

            Assert.True(File.Exists(Path.Combine(outside, "a.json")));
            Assert.Empty(Store().TeamSpaces());
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public void ALinkedTeamFolderIsNotListedNorForgotten()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(outside, "proposals"));
            File.WriteAllText(Path.Combine(outside, "proposals", "x.json"), "{}");
            Directory.CreateSymbolicLink(Path.Combine(directory, "payments-team"), outside);

            Assert.Empty(Store().TeamSpaces());
            Store().ForgetSubmittedBefore(Payments, Monday.AddYears(1));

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
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
        var held = new FileStream(Document(One) + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var lockWait = new LockWait(Monday);
        var forgetting = Task.Run(() => Store(lockWait, TimeSpan.FromSeconds(20)).ForgetSubmittedBefore(Payments, Monday.AddDays(-7)),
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
            Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
            Store(Monday).Save(Submitted("proposal-fresh"));
            var forgetting = Task.Run(() => Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7)), giveUp.Token);
            var saving = Task.Run(() =>
            {
                var store = Store(Monday);
                var old = store.Find(One, Payments);
                old?.Decide(ReadPayment, ByKarim);
                var recent = store.Find(fresh, Payments)!;
                recent.Decide(ReadPayment, ByKarim);
                store.Save(recent);
                TrySave(store, old);
            }, giveUp.Token);

            await Task.WhenAll(forgetting, saving);

            Assert.Equal(1, Store().Find(fresh, Payments)!.PendingCount());
            Assert.Empty(skipped);
            Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));
            Assert.Equal([fresh], IdsOf(Store().AllIn(Payments)));
            Store(Monday).Save(Submitted("proposal-fresh")); // start the next round from a fresh proposal
        }
    }

    private static void TrySave(FileProposalStore store, Aggregate? proposal)
    {
        try
        {
            if (proposal is not null)
            {
                store.Save(proposal);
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
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-old"));
        Store(Monday).Save(Submitted("proposal-cutoff"));
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-old", Claims));
        var old = Document(new ProposalId("proposal-old"));

        await Store().ForgetSubmittedBeforeAsync(Payments, Monday, token);

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(old + ".lock"));
        Assert.Equal([new ProposalId("proposal-cutoff")], IdsOf(Store().AllIn(Payments)));
        Assert.Single(Store().AllIn(Claims));
        Assert.Equal([Claims, Payments], await Store().TeamSpacesAsync(token));
    }

    [Fact]
    public async Task AsynchronousForgettingExpiresADocumentThatIsNoProposalByItsLastWrite()
    {
        Store().Save(Submitted("proposal-1"));
        Store().Save(Submitted("proposal-2"));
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
            Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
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
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-2"));
        using var held = new FileStream(Document(One) + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

        await Store(lockPatience: TimeSpan.FromMilliseconds(200)).ForgetSubmittedBeforeAsync(Payments, Monday.AddDays(-7), token);

        Assert.True(File.Exists(Document(One)));
        Assert.False(File.Exists(Document(new ProposalId("proposal-2"))));
        Assert.Contains(skipped, line => line.Contains("another replica", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AsynchronousForgettingStopsWhenItsTokenIsCancelled()
    {
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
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
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-2"));
        using var held = new FileStream(Document(One) + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

        await Task.Run(() => Store(lockPatience: TimeSpan.FromMilliseconds(200)).ForgetSubmittedBefore(Payments, Monday.AddDays(-7)),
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
            Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
            var proposals = Path.Combine(directory, "payments-team", "proposals");
            File.Copy(Document(One), Path.Combine(outside, Path.GetFileName(Document(One))));
            using var held = new FileStream(Document(One) + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            var lockWait = new LockWait(Monday, holdFirstWait: true);
            var forgetting = Task.Run(() => Store(lockWait, TimeSpan.FromSeconds(20)).ForgetSubmittedBefore(Payments, Monday.AddDays(-7)),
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
    public void ADocumentAbsentOrLinkedIsNeverAnExpiredOneByItsWriteTime()
    {
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            var target = Path.Combine(outside, "t.json");
            File.WriteAllText(target, "not json");
            File.SetLastWriteTimeUtc(target, Monday.AddYears(-1).UtcDateTime);
            var linked = Path.Combine(Path.GetDirectoryName(Document(One))!, new string('a', 64) + ".json");
            File.CreateSymbolicLink(linked, target);

            Store().ForgetSubmittedBefore(Payments, Monday);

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
    public void AProposalSubmittedAgainOnceItsDocumentWasRemovedIsAFreshOneAndIsKept()
    {
        Store(Monday.AddDays(-8)).Save(Submitted("proposal-1"));
        File.Delete(Document(One));
        Store(Monday).Save(Submitted("proposal-1"));

        Store().ForgetSubmittedBefore(Payments, Monday.AddDays(-7));

        Assert.NotNull(Store().Find(One, Payments));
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
