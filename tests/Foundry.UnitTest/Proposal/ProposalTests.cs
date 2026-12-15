namespace Foundry.UnitTest.Proposal;

using System.Globalization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Aggregate = Foundry.Domain.Proposal.Proposal;

public sealed class ProposalTests
{
    private static readonly Conformance Conforming = new((delivery, key, edit) => ConformanceFindings.None());
    private static readonly ProposalId ProposalIdentifier = new("proposal-1");
    private static readonly TeamSpaceId TeamSpace = new("default");
    private static readonly ReviewItemKey ReadPastry = Key("GET /pastry/{name}");
    private static readonly ReviewItemKey ListPastries = Key("GET /pastry");

    private static readonly ProposedContent Content = new(
        new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
        new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]),
        new CoverageReport([]));

    private static readonly Checks AllPassed = new(candidate => candidate.Report(
    [
        CheckResult.Passed(DeliveryCheck.OpenapiValid), CheckResult.Passed(DeliveryCheck.ApiExamplesValid),
        CheckResult.Passed(DeliveryCheck.OperationKeysConform), CheckResult.Passed(DeliveryCheck.BodiesConform),
        CheckResult.Passed(DeliveryCheck.ArazzoValid),
    ]));

    private static readonly PullRequestText Generated = new("foundry: generated", "generated body");
    private static readonly Writer PullRequestWriter = new(proposal => Generated);
    private static readonly DecisionStamp ClaireAt1042 = new(new Reviewer("Claire"), At("2026-11-16T10:42:00Z"));
    private static readonly Filter KeepFiles = new((files, rejected) => files);
    private static readonly Ruling ByClaire = new(Verdict.Accepted(), ClaireAt1042);
    private static readonly AcceptanceSafeguards Deliverable = new(() => true, decided => { });
    private static readonly Action<ProposalItemDecided> NoJournal = decided => { };

    [Fact]
    public void TellsTheContractItIsDesignedFromOnlyWhenItsProducerGaveIt()
    {
        SourceContract contract = new("payment-api-2.1.yaml", "openapi: 3.0.3");
        Aggregate withContract = Aggregate.Submit(ProposalIdentifier, TeamSpace,
            new ProposedDelivery(Content, contract), [Pending(ReadPastry)], [], []);
        Aggregate withoutContract = Aggregate.Submit(ProposalIdentifier, TeamSpace, Content, [Pending(ReadPastry)], [], []);
        Assert.Equal([contract], ContractsOf(withContract));
        Assert.Empty(ContractsOf(withoutContract));
    }

    [Fact]
    public void TellsTheNotesItsProducerReportsAboutTheWholeProposal()
    {
        List<string> parameters = ["vat-numbers.yaml", "vatNumber"];
        ProposalNote unused = new("UnusedDictionary", [.. parameters]);
        parameters.Clear();
        Aggregate proposal = Aggregate.Submit(ProposalIdentifier, TeamSpace, Content, [Pending(ReadPastry)], [], [unused]);
        List<ProposalNote> told = [];
        proposal.DescribeTo(new Description { OnNotes = notes => told.AddRange(notes) });
        Assert.Equal([new ProposalNote("UnusedDictionary", ["vat-numbers.yaml", "vatNumber"])], told);
    }

    [Fact]
    public void RefusesASubmissionWhoseItemsRepeatAKey()
    {
        DuplicateReviewItemException refusal = Assert.Throws<DuplicateReviewItemException>(
            () => Submit(Pending(ListPastries), Pending(ReadPastry), Pending(ReadPastry)));
        Assert.Equal(ReadPastry, refusal.Key);
    }

    [Fact]
    public void RefusesADecisionOnAnItemTheProposalDoesNotHold()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        ReviewItemNotFoundException refusal = Assert.Throws<ReviewItemNotFoundException>(
            () => proposal.Decide(ListPastries, ByClaire));
        Assert.Equal(ListPastries, refusal.Key);
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void RecordsTheAcceptanceOfAnItem()
    {
        Aggregate proposal = Submit(Pending(ReadPastry), Pending(ListPastries));
        proposal.Decide(ReadPastry, ByClaire);
        List<string> decisions = [];
        proposal.DescribeTo(new Description
        {
            OnItem = (key, provenance, decision) =>
                decisions.Add(key.Operation.Value + " " + provenance.Technique() + " " + decision),
        });
        Assert.Equal(["GET /pastry/{name} nominal Accepted", "GET /pastry nominal Pending"], decisions);
    }

    [Fact]
    public void ACorrectionTheExampleCannotTakeChangesNeitherTheItemNorItsFiles()
    {
        ReviewItem accepted = ReviewItem.Pending(ReadPastry, new Provenance("nominal", null,
            new ItemValues([new ValueProvenance("request.body.price", "0.01", "contract")], [])));
        Aggregate proposal = Submit(accepted);
        proposal.Decide(ReadPastry, ByClaire);
        Correction correction = new("request.body.price", "0.10");
        Corrector refusing = new((files, key, corrected) => throw new CorrectedPathNotWritableException(corrected.Path.Text));
        Assert.Throws<CorrectedPathNotWritableException>(
            () => proposal.Correct(ReadPastry, correction, ClaireAt1042, new ExampleEditing(Conforming, refusing)));
        List<string> told = [];
        List<IReadOnlyList<ValueProvenance>> values = [];
        proposal.DescribeTo(new Description
        {
            OnItem = (key, provenance, decision) =>
            {
                told.Add(decision.ToString());
                values.Add(provenance.Traced().Values);
            },
        });
        Assert.Equal(["Accepted"], told);
        Assert.Equal([[new ValueProvenance("request.body.price", "0.01", "contract")]], values);
        Assert.Equal(0, proposal.PendingCount());
    }

    [Fact]
    public void AnApprovedProposalRefusesACorrection()
    {
        Aggregate proposal = Submit(PricedAt("0.01"));
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Corrector untouched = new((files, key, corrected) => throw new InvalidOperationException("an approved proposal is never rewritten"));
        Assert.Throws<ProposalAlreadyApprovedException>(() => proposal.Correct(ReadPastry, new Correction("request.body.price", "0.10"),
            ClaireAt1042, new ExampleEditing(Conforming, untouched)));
    }

    // The item guards its own state: only an automatic acceptance is cancelled or withdrawn
    [Fact]
    public void OnlyAnItemAcceptedByTheRuleHasItsAcceptanceCancelledOrWithdrawn()
    {
        Assert.Throws<AutomaticAcceptanceNotFoundException>(() => ReviewItem.Pending(ReadPastry, new Provenance("nominal")).CancelAutomaticAcceptance());
        Assert.Throws<AutomaticAcceptanceNotFoundException>(() => ReviewItem.Pending(ReadPastry, new Provenance("nominal")).Withdraw());
    }

    [Fact]
    public void ACorrectionRewritesTheExampleAndSendsTheItemBackToPending()
    {
        ReviewItem accepted = ReviewItem.Pending(ReadPastry, new Provenance("nominal", null,
            new ItemValues([new ValueProvenance("request.body.price", "0.01", "contract")], [])));
        Aggregate proposal = Submit(accepted);
        proposal.Decide(ReadPastry, ByClaire);
        ProposalItemDecided decided = proposal.Correct(ReadPastry, new Correction("request.body.price", "0.10"),
            ClaireAt1042, new ExampleEditing(Conforming, new Corrector((files, key, corrected) => new ProposedFiles(
                [new ProposedFile("examples/api-pastry-2.0.examples.yaml", "price: 0.10")])))).Decision;
        Assert.Equal(Verdict.Corrected(new DecisionReason("request.body.price: 0.01 → 0.10")), decided.Ruling.Verdict);
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void ACorrectionTheContractRefusesChangesNeitherTheItemNorItsFilesNorAsksTheCorrector()
    {
        Aggregate proposal = Submit(PricedAt("0.01"));
        proposal.Decide(ReadPastry, ByClaire);
        ConformanceFindings outOfEnum = new([new ConformanceFinding(ConformanceReason.OutOfEnum, "S, M, L")]);
        List<ValueEdit> asked = [];
        Conformance refusing = new((delivery, key, edit) =>
        {
            asked.Add(edit);
            return outOfEnum;
        });
        Corrector untouched = new((files, key, corrected) => throw new InvalidOperationException("a value out of contract is never written"));
        CorrectedValueOutOfContractException refusal = Assert.Throws<CorrectedValueOutOfContractException>(
            () => proposal.Correct(ReadPastry, new Correction("request.body.price", "XL"), ClaireAt1042,
                new ExampleEditing(refusing, untouched)));
        Assert.Equal("request.body.price", refusal.Path);
        Assert.Same(outOfEnum, refusal.Findings);
        Assert.Equal([new ValueEdit("request.body.price", "XL")], asked);
        Assert.Equal(0, proposal.PendingCount());
    }

    [Fact]
    public void JudgesAnEditedValueOnTheContractAndFilesOfTheProposalWithoutChangingIt()
    {
        SourceContract contract = new("api-pastry-2.0.yaml", "openapi: 3.0.3");
        Aggregate proposal = Aggregate.Submit(ProposalIdentifier, TeamSpace, new ProposedDelivery(Content, contract),
            [PricedAt("0.01")], [], []);
        ConformanceFindings required = new([new ConformanceFinding(ConformanceReason.RequiredField, (string?)null)]);
        List<string> asked = [];
        ConformanceFindings found = proposal.Judge(ReadPastry, new ValueEdit("request.body.price", null!),
            new Conformance((delivery, key, edit) =>
            {
                asked.Add(delivery.Contract!.Path.Value + " " + delivery.Files().Count() + " " + key.ItemName.Value
                    + " " + edit.Value.IsEmpty());
                return required;
            }));
        Assert.Same(required, found);
        Assert.Equal(new ConformanceDetail("", ""), found.Findings[0].Detail);
        Assert.Equal(["api-pastry-2.0.yaml 1 nominal True"], asked);
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void JudgingAValueTheItemDoesNotTraceIsRefused()
    {
        Aggregate proposal = Submit(PricedAt("0.01"));
        CorrectedValueNotTracedException refusal = Assert.Throws<CorrectedValueNotTracedException>(
            () => proposal.Judge(ReadPastry, new ValueEdit("request.body.size", "XL"), Conforming));
        Assert.Equal("request.body.size", refusal.Path);
    }

    [Fact]
    public void TellsItsIdentifierContentPendingCountAndApproval()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        List<object> before = [];
        proposal.DescribeTo(Telling(before));
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        List<object> after = [];
        proposal.DescribeTo(Telling(after));
        Assert.Equal([ProposalIdentifier, Content, false, 1], before);
        Assert.Equal([ProposalIdentifier, Content, true, 0], after);
    }

    [Fact]
    public void FreezesItsContentAsTheApprovedSnapshot()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        ApprovedSnapshot snapshot = proposal.ApprovedSnapshot();
        Assert.Equal(new ArchiveName("api-pastry-2.0-examples.zip"), snapshot.ArchiveName());
        Assert.Equal(["examples/api-pastry-2.0.examples.yaml"], snapshot.Files().Paths());
        Assert.Equal([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")],
            snapshot.Files().ToList());
    }

    [Fact]
    public void TellsTheDecisionItTookWithItsAuthorReasonAndTime()
    {
        Aggregate proposal = Submit(Pending(ReadPastry), Pending(ListPastries));
        Ruling rejection = new(Verdict.Rejected(new DecisionReason("doublon")), ClaireAt1042);
        ProposalItemDecided decided = proposal.Decide(ReadPastry, rejection);
        Assert.Equal(new ProposalItemDecided(new DecidedItem(ProposalIdentifier, ReadPastry), rejection), decided);
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void DeliversTheExamplesArchiveOnceApproved()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        ArchiveName? before = proposal.Delivery();
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Assert.Null(before);
        Assert.Equal(new ArchiveName("api-pastry-2.0-examples.zip"), proposal.Delivery());
    }

    [Fact]
    public void AVerdictDecidesExceptACorrectionWhichSendsTheItemBackToPending()
    {
        Assert.Equal(new Verdict(VerdictKind.Rejected, new DecisionReason("doublon")), Verdict.Rejected(new DecisionReason("doublon")));
        Assert.Equal(new Verdict(VerdictKind.Accepted, new DecisionReason("")), Verdict.Accepted());
        Assert.Equal(Decision.Accepted, Verdict.Accepted().Decision.ItemDecision());
        Assert.Equal(Decision.Rejected, Verdict.Rejected(DecisionReason.None()).Decision.ItemDecision());
        Assert.Equal(Decision.Pending, Verdict.Corrected(DecisionReason.None()).Decision.ItemDecision());
    }

    [Fact]
    public void AReviewerHasANameAndAReasonHasAText()
    {
        Assert.Throws<ArgumentException>(() => new Reviewer(" "));
        Assert.Throws<ArgumentException>(() => new Reviewer(null!));
        Assert.Throws<ArgumentNullException>(() => new DecisionReason(null!));
    }

    [Fact]
    public void DeliversNoExampleOfARejectedItem()
    {
        Aggregate proposal = Submit(Pending(ReadPastry), Pending(ListPastries));
        proposal.Decide(ReadPastry, new Ruling(Verdict.Rejected(new DecisionReason("doublon")), ClaireAt1042));
        proposal.Decide(ListPastries, ByClaire);
        List<IReadOnlyList<ReviewItemKey>> asked = [];
        ProposedFiles filtered = new([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples, filtered")]);
        Filter filter = new((files, rejected) =>
        {
            asked.Add(rejected);
            return filtered;
        });
        DeliveryCandidate checkedCandidate = proposal.DeliveryCandidate(filter, PullRequestWriter);
        proposal.Approve(filter, PullRequestWriter, AllPassed);
        Assert.Equal([[ReadPastry], [ReadPastry]], asked);
        Assert.Equal(filtered, checkedCandidate.Files());
        Assert.Equal(filtered, proposal.ApprovedSnapshot().Files());
        Assert.Equal(new ArchiveName("api-pastry-2.0-examples.zip"), proposal.Delivery());
    }

    [Fact]
    public void RefusesADecisionOnceApproved()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Ruling rejection = new(Verdict.Rejected(new DecisionReason("doublon")), ClaireAt1042);
        Assert.Throws<ProposalAlreadyApprovedException>(() => proposal.Decide(ReadPastry, rejection));
        Assert.Empty(RejectedOf(proposal));
    }

    [Fact]
    public void IsKnownByItsIdentifierWithinItsTeamSpace()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        Assert.True(proposal.IsIdentifiedBy(ProposalIdentifier, TeamSpace));
        Assert.False(proposal.IsIdentifiedBy(new ProposalId("proposal-2"), TeamSpace));
        Assert.False(proposal.IsIdentifiedBy(ProposalIdentifier, new TeamSpaceId("other")));
    }

    [Fact]
    public void SharesItsIdentityOnlyWithTheSameProposal()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        Assert.True(proposal.SharesIdentityWith(Submit(Pending(ListPastries))));
        Assert.False(proposal.SharesIdentityWith(
            Aggregate.Submit(new ProposalId("proposal-2"), TeamSpace, Content, [Pending(ReadPastry)])));
    }

    [Fact]
    public void RefusesTheApprovalWhileACheckFailsAndChangesNothing()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        Checks blocked = Failing(DeliveryCheck.ApiExamplesValid,
            new CheckFinding(FindingReason.UnknownProperty, "examples/x.yaml", "comment"));
        DeliveryBlockedException refusal = Assert.Throws<DeliveryBlockedException>(
            () => proposal.Approve(KeepFiles, PullRequestWriter, blocked));
        Assert.Equal([DeliveryCheck.ApiExamplesValid], refusal.Failed().Select(result => result.Check).ToList());
        Assert.Throws<ArchiveUnavailableException>(proposal.ApprovedSnapshot);
    }

    [Fact]
    public void ChecksThePendingItemsBeforeTheChecks()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        Checks blocked = Failing(DeliveryCheck.NoSecret, new CheckFinding(FindingReason.SecretFound, "f", "private-key"));
        Assert.Throws<ApprovalRefusedException>(() => proposal.Approve(KeepFiles, PullRequestWriter, blocked));
    }

    [Fact]
    public void KeepsTheEditedDescriptionInTheApprovedSnapshotThenFreezesIt()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        List<PullRequestText> told = [];
        Description texts = new() { OnPullRequestText = told.Add, OnApprovedPullRequestText = told.Add };
        proposal.DescribeTo(texts);
        proposal.EditPullRequestDescription(new PullRequestText("first", "draft"));
        proposal.EditPullRequestDescription(new PullRequestText("foundry: examples", "reviewed"));
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        proposal.DescribeTo(texts);
        Assert.Equal([new PullRequestText("foundry: examples", "reviewed")], told);
        Assert.Equal(new PullRequestText("foundry: examples", "reviewed"), proposal.ApprovedSnapshot().Description());
        Assert.Throws<PullRequestDescriptionFrozenException>(
            () => proposal.EditPullRequestDescription(new PullRequestText("late", "")));
        Assert.Equal(Content, proposal.DeliveryCandidate(KeepFiles, PullRequestWriter).Proposed());
    }

    [Fact]
    public void FreezesTheGeneratedDescriptionWhenNobodyEditedIt()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Assert.Equal(Generated, proposal.ApprovedSnapshot().Description());
    }

    [Fact]
    public void WritesNoGeneratedDescriptionOnceAPersonEditedIt()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        PullRequestText edited = new("foundry: edited", "edited body");
        proposal.EditPullRequestDescription(edited);
        Writer unusable = new(unwritten => throw new InvalidOperationException("the generated description is not needed"));
        Assert.Equal(edited, proposal.DeliveryCandidate(KeepFiles, unusable).Content.Description);
        proposal.Approve(KeepFiles, unusable, AllPassed);
        Assert.Equal(edited, proposal.ApprovedSnapshot().Description());
    }

    [Fact]
    public void FreezesExactlyTheCandidateTheChecksRead()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        List<DeliveryCandidate> checkedCandidates = [];
        proposal.Approve(KeepFiles, PullRequestWriter, new Checks(candidate =>
        {
            checkedCandidates.Add(candidate);
            return AllPassed.Check(candidate);
        }));
        Assert.Equal(checkedCandidates[0].Content, proposal.ApprovedSnapshot().Content);
    }

    [Fact]
    public void RefusesAReportMadeForOtherContent()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        DeliveryCandidate other = new(new DeliveryContent(Content, Generated), null);
        Assert.Throws<ArgumentException>(
            () => proposal.Approve(KeepFiles, PullRequestWriter, new Checks(candidate => AllPassed.Check(other))));
        Assert.Throws<ArchiveUnavailableException>(proposal.ApprovedSnapshot);
    }

    [Fact]
    public void ApprovesTheNamedCandidateWithTheReportMadeForThatVeryInstance()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        DeliveryCandidate candidate = proposal.ApprovalCandidate(KeepFiles, PullRequestWriter);
        proposal.Approve(candidate, AllPassed.Check(candidate));
        Assert.True(proposal.IsApproved());
        Assert.Equal(candidate.Content, proposal.ApprovedSnapshot().Content);
    }

    [Fact]
    public void RefusesTheReportOfAnotherCandidateInstanceEvenWhenItIsEqual()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        DeliveryCandidate candidate = proposal.ApprovalCandidate(KeepFiles, PullRequestWriter);
        DeliveryCandidate equalOther = proposal.ApprovalCandidate(KeepFiles, PullRequestWriter);
        Assert.Equal(candidate, equalOther);
        Assert.Throws<ArgumentException>(() => proposal.Approve(candidate, AllPassed.Check(equalOther)));
        Assert.False(proposal.IsApproved());
    }

    [Fact]
    public void RefusesToNameAnApprovalCandidateWhileAnItemAwaitsADecision()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        Assert.Throws<ApprovalRefusedException>(() => proposal.ApprovalCandidate(KeepFiles, PullRequestWriter));
    }

    [Fact]
    public void RefusesToApproveACandidateWhenAnItemAwaitsADecisionAgainMeanwhile()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        proposal.KeepAutomaticAcceptance(Assert.Single(proposal.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true)));
        DeliveryCandidate candidate = proposal.ApprovalCandidate(KeepFiles, PullRequestWriter);
        proposal.CancelAutomaticAcceptance(ReadPastry, ClaireAt1042, new ProposalId("withdrawal"), KeepFiles, NoJournal);

        Assert.Throws<ApprovalRefusedException>(() => proposal.Approve(candidate, AllPassed.Check(candidate)));
        Assert.False(proposal.IsApproved());
    }

    [Fact]
    public void RefusesToApproveWithAReportThatBlocks()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        DeliveryCandidate candidate = proposal.ApprovalCandidate(KeepFiles, PullRequestWriter);
        CheckReport blocked = Failing(DeliveryCheck.ApiExamplesValid,
            new CheckFinding(FindingReason.UnknownProperty, "examples/x.yaml", "comment")).Check(candidate);
        Assert.Throws<DeliveryBlockedException>(() => proposal.Approve(candidate, blocked));
        Assert.False(proposal.IsApproved());
    }

    [Fact]
    public void TellsTheSeverityOfEachChange()
    {
        Aggregate proposal = Submit(ReviewItem.Pending(ReadPastry, new Provenance("nominal"), Severity.Breaking),
            Pending(ListPastries));
        List<string> changes = [];
        proposal.DescribeTo(new Description { OnChange = (key, severity) => changes.Add(key.Operation.Value + " " + severity) });
        Assert.Equal(["GET /pastry/{name} Breaking", "GET /pastry Compatible"], changes);
    }

    [Fact]
    public void ApprovesWhenNobodyApprovedYetThenDeliversTheFrozenSnapshot()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        ApprovedSnapshot snapshot = proposal.ApprovedForDelivery(KeepFiles, PullRequestWriter, AllPassed);
        Assert.Equal(proposal.ApprovedSnapshot(), snapshot);
        Assert.Equal(Generated, snapshot.Description());
        Assert.Equal(new BranchName("foundry/api-pastry-2.0-proposal"), snapshot.DeliveryBranch(ProposalIdentifier));
    }

    [Fact]
    public void DeliversAnApprovedProposalAsFrozenWithoutApprovingAgain()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        ApprovedSnapshot frozen = proposal.ApprovedSnapshot();
        Writer other = new(unused => new PullRequestText("foundry: other", "other body"));
        ApprovedSnapshot snapshot = proposal.ApprovedForDelivery(KeepFiles, other,
            Failing(DeliveryCheck.OpenapiValid, new CheckFinding(FindingReason.SecretFound, "f", "token")));
        Assert.Same(frozen, snapshot);
    }

    [Fact]
    public void RefusesTheDeliveryWhileACheckFailsAndApprovesNothing()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        Checks blocked = Failing(DeliveryCheck.ApiExamplesValid,
            new CheckFinding(FindingReason.UnknownProperty, "examples/x.yaml", "comment"));
        Assert.Throws<DeliveryBlockedException>(() => proposal.ApprovedForDelivery(KeepFiles, PullRequestWriter, blocked));
        Assert.Throws<ArchiveUnavailableException>(proposal.ApprovedSnapshot);
    }

    [Fact]
    public void OpensThePullRequestOfTheSnapshotOntoItsBase()
    {
        Aggregate proposal = Submit(Pending(ReadPastry));
        proposal.Decide(ReadPastry, ByClaire);
        ApprovedSnapshot snapshot = proposal.ApprovedForDelivery(KeepFiles, PullRequestWriter, AllPassed);
        RepositoryBranch @base = RepositoryBranch.Of(Forge.GitHub, "payments/api-pastry", "main");
        PullRequestDelivery delivery = PullRequestDelivery.Of(@base, new ProposalId("7f3a9c2e-41d0-4b8e-9c3a-0e5f"), snapshot);
        Assert.Equal(@base, delivery.Base());
        Assert.Equal(new BranchName("foundry/api-pastry-2.0-7f3a9c2e"), delivery.Branch());
        Assert.Equal(snapshot.Files(), delivery.Files());
        Assert.Empty(delivery.Expected());
        Assert.Equal(Generated, delivery.Description());
    }

    [Theory]
    [InlineData("api..pastry.2.0.", "foundry/api.pastry.2.0.-proposal")]
    [InlineData(".hidden/api pastry", "foundry/hidden-api-pastry-proposal")]
    [InlineData("...", "foundry/-proposal")]
    public void NamesTheBranchOfAnyStemAsGitAcceptsIt(string stem, string branch)
    {
        ProposedContent content = new(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem(stem)),
            new ProposedFiles([]), new CoverageReport([]));
        Assert.Equal(new BranchName(branch),
            new ApprovedSnapshot(new DeliveryContent(content, Generated)).DeliveryBranch(ProposalIdentifier));
    }

    [Fact]
    public void TheTeamRuleAcceptsOnlyThePendingItemsAtOrAboveItsThresholdWithoutAnOriginForAPersonNorANote()
    {
        ReviewItem contract = Valued(Key("GET /contract"), ["contract"], []);
        ReviewItem generated = Valued(Key("GET /generated"), ["contract", "generators.format v1"], []);
        ReviewItem byAi = Valued(Key("GET /ai"), ["contract", "contract", "contract", "ai copilot-cli gpt-4.1"], []);
        ReviewItem noted = Valued(Key("GET /noted"), ["contract"], [new ItemNote("request.body.price", "ObservedTemplate")]);
        ReviewItem untraced = Pending(Key("GET /untraced"));
        ReviewItem decided = Valued(Key("GET /decided"), ["contract"], []);
        Aggregate proposal = Submit(contract, generated, byAi, noted, untraced, decided);
        proposal.Decide(Key("GET /decided"), new Ruling(Verdict.Rejected(DecisionReason.None()), ClaireAt1042));
        DateTimeOffset at = At("2026-12-04T11:02:00Z");
        IReadOnlyList<ProposalItemDecided> accepted = proposal.AcceptAutomatically(new AcceptanceRule(0.81m), at, Deliverable);
        Assert.Equal([new ProposalItemDecided(new DecidedItem(ProposalIdentifier, Key("GET /contract")),
            new Ruling(Verdict.AutomaticallyAccepted(new DecisionReason("1.00 ≥ 0.81")),
                new DecisionStamp(Reviewer.TeamRule, at)))], accepted);
        Assert.Equal(4, proposal.PendingCount());
        Assert.Empty(proposal.AcceptAutomatically(new AcceptanceRule(0.81m), at, Deliverable));
    }

    [Fact]
    public void TheTeamRuleDecidesNothingOnceApproved()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Assert.Empty(proposal.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), Deliverable));
    }

    [Fact]
    public void ACancelledAutomaticAcceptanceBeforeApprovalAwaitsAPersonAgain()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        proposal.AcceptAutomatically(new AcceptanceRule(0.90m), At("2026-12-04T11:02:00Z"), Deliverable);
        CancelledAcceptance cancelled = proposal.CancelAutomaticAcceptance(ReadPastry, ClaireAt1042,
            new ProposalId("withdrawal"), KeepFiles, NoJournal);
        Assert.Null(cancelled.Withdrawal);
        Assert.Equal(VerdictKind.AcceptanceCancelled, cancelled.Decided.Ruling.Verdict.Decision);
        Assert.Equal("", cancelled.Decided.Ruling.Verdict.Reason.Text);
        Assert.Equal(1, proposal.PendingCount());
        Assert.Throws<AutomaticAcceptanceNotFoundException>(() => proposal.CancelAutomaticAcceptance(ReadPastry,
            ClaireAt1042, new ProposalId("withdrawal"), KeepFiles, NoJournal));
    }

    [Fact]
    public void AnItemAPersonAcceptedHasNoAutomaticAcceptanceToCancel()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        proposal.Decide(ReadPastry, ByClaire);
        AutomaticAcceptanceNotFoundException refused = Assert.Throws<AutomaticAcceptanceNotFoundException>(
            () => proposal.CancelAutomaticAcceptance(ReadPastry, ClaireAt1042, new ProposalId("withdrawal"), KeepFiles, NoJournal));
        Assert.Equal(ReadPastry, refused.Key);
        Assert.Equal("AutomaticAcceptanceNotFound", refused.Message);
    }

    [Fact]
    public void ACancelledAutomaticAcceptanceAfterApprovalProposesTheWithdrawalFromTheSameContract()
    {
        SourceContract contract = new("api-pastry-2.0.yaml", "openapi: 3.0.3");
        Aggregate proposal = Aggregate.Submit(ProposalIdentifier, TeamSpace, new ProposedDelivery(Content, contract),
            [Valued(ReadPastry, ["contract"], [])], [], []);
        proposal.AcceptAutomatically(new AcceptanceRule(0.90m), At("2026-12-04T11:02:00Z"), Deliverable);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        List<IReadOnlyList<ReviewItemKey>> filtered = [];
        CancelledAcceptance cancelled = proposal.CancelAutomaticAcceptance(ReadPastry, ClaireAt1042,
            new ProposalId("withdrawal"), new Filter((files, rejected) =>
            {
                filtered.Add(rejected);
                return new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "")]);
            }), NoJournal);
        Aggregate withdrawal = cancelled.Withdrawal!;
        Assert.Equal("withdrawal", cancelled.Decided.Ruling.Verdict.Reason.Text);
        Assert.Equal([[ReadPastry]], filtered);
        Assert.True(withdrawal.IsIdentifiedBy(new ProposalId("withdrawal"), TeamSpace));
        Assert.Equal([contract], ContractsOf(withdrawal));
        Assert.Equal(0, withdrawal.PendingCount());
        Assert.Equal([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")],
            proposal.ApprovedSnapshot().Files().ToList());
    }

    [Fact]
    public void TheTeamRuleDecidesWithoutChangingAnythingUntilItsAcceptanceIsKept()
    {
        Aggregate proposal = Submit(Valued(Key("GET /first"), ["contract"], []), Valued(Key("GET /second"), ["contract"], []),
            Pending(Key("GET /untraced")));
        DateTimeOffset at = At("2026-12-04T11:02:00Z");

        IReadOnlyList<ProposalItemDecided> decisions = proposal.AutomaticAcceptances(new AcceptanceRule(0.81m), at, true);

        Assert.Equal([Key("GET /first"), Key("GET /second")], decisions.Select(decided => decided.Item.Key).ToList());
        Assert.All(decisions, decided => Assert.Equal(new DecisionStamp(Reviewer.TeamRule, at), decided.Ruling.Stamp));
        Assert.Equal(3, proposal.PendingCount());
        proposal.KeepAutomaticAcceptance(decisions[0]);
        Assert.Equal(2, proposal.PendingCount());
        Assert.Equal([Key("GET /second")], proposal.AutomaticAcceptances(new AcceptanceRule(0.81m), at, true).Select(decided => decided.Item.Key).ToList());
    }

    [Fact]
    public void TheTeamRuleDecidesNothingWhenTheChecksFindSomethingOrOnceApproved()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        Assert.True(proposal.AwaitsApproval());
        Assert.Empty(proposal.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), false));
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Assert.False(proposal.AwaitsApproval());
        Assert.Empty(proposal.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true));
    }

    [Fact]
    public void ACancellationIsDecidedWithoutChangingAnythingUntilItIsKept()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        proposal.KeepAutomaticAcceptance(Assert.Single(proposal.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true)));

        CancelledAcceptance cancelled = proposal.CancellationOf(ReadPastry, ClaireAt1042, new ProposalId("withdrawal"), KeepFiles);

        Assert.Equal(VerdictKind.AcceptanceCancelled, cancelled.Decided.Ruling.Verdict.Decision);
        Assert.Null(cancelled.Withdrawal);
        Assert.Equal(0, proposal.PendingCount());
        proposal.CancelAutomaticAcceptance(cancelled);
        Assert.Equal(1, proposal.PendingCount());
        Assert.Throws<AutomaticAcceptanceNotFoundException>(() =>
            proposal.CancellationOf(ReadPastry, ClaireAt1042, new ProposalId("withdrawal"), KeepFiles));
    }

    [Fact]
    public void KeepsNoAutomaticAcceptanceOnceTheProposalIsApproved()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []), Valued(ListPastries, ["contract"], []));
        ProposalItemDecided decided = proposal.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true)[0];
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Decide(ListPastries, ByClaire);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);

        Assert.Throws<ProposalAlreadyApprovedException>(() => proposal.KeepAutomaticAcceptance(decided));
    }

    [Fact]
    public void KeepsNoAutomaticAcceptanceOfAnItemAPersonDecidedMeanwhile()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        ProposalItemDecided decided = Assert.Single(proposal.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true));
        proposal.Decide(ReadPastry, ByClaire);

        Assert.Throws<ProposalChangedMeanwhileException>(() => proposal.KeepAutomaticAcceptance(decided));
        Assert.Equal(0, proposal.PendingCount());
    }

    [Fact]
    public void KeepsNoAutomaticAcceptanceDecidedOnAnotherProposal()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        ProposalItemDecided other = new(new DecidedItem(new ProposalId("other"), ReadPastry),
            new Ruling(Verdict.AutomaticallyAccepted(new DecisionReason("rule")), ClaireAt1042));

        Assert.Throws<ProposalNotFoundException>(() => proposal.KeepAutomaticAcceptance(other));
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void KeepsAsAnAutomaticAcceptanceOnlyADecisionOfTheRule()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        ProposalItemDecided byAPerson = new(new DecidedItem(ProposalIdentifier, ReadPastry), ByClaire);

        Assert.Throws<ArgumentException>(() => proposal.KeepAutomaticAcceptance(byAPerson));
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void KeepsNoCancellationWithoutWithdrawalOnceTheProposalIsApprovedMeanwhile()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        proposal.KeepAutomaticAcceptance(Assert.Single(proposal.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true)));
        CancelledAcceptance cancelled = proposal.CancellationOf(ReadPastry, ClaireAt1042, new ProposalId("withdrawal"), KeepFiles);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);

        Assert.Null(cancelled.Withdrawal);
        Assert.Throws<ProposalChangedMeanwhileException>(() => proposal.CancelAutomaticAcceptance(cancelled));
    }

    [Fact]
    public void KeepsNoCancellationWithAWithdrawalWhenTheProposalIsNotApproved()
    {
        Aggregate approved = Submit(Valued(ReadPastry, ["contract"], []));
        approved.KeepAutomaticAcceptance(Assert.Single(approved.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true)));
        approved.Approve(KeepFiles, PullRequestWriter, AllPassed);
        CancelledAcceptance withdrawing = approved.CancellationOf(ReadPastry, ClaireAt1042, new ProposalId("withdrawal"), KeepFiles);
        Aggregate awaiting = Submit(Valued(ReadPastry, ["contract"], []));
        awaiting.KeepAutomaticAcceptance(Assert.Single(awaiting.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true)));

        Assert.NotNull(withdrawing.Withdrawal);
        Assert.Throws<ProposalChangedMeanwhileException>(() => awaiting.CancelAutomaticAcceptance(withdrawing));
        Assert.Equal(0, awaiting.PendingCount());
    }

    [Fact]
    public void KeepsNoCancellationDecidedOnAnotherProposal()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        proposal.KeepAutomaticAcceptance(Assert.Single(proposal.AutomaticAcceptances(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), true)));
        CancelledAcceptance other = new(new ProposalItemDecided(new DecidedItem(new ProposalId("other"), ReadPastry),
            new Ruling(Verdict.AcceptanceCancelled(new DecisionReason("")), ClaireAt1042)), null);

        Assert.Throws<ProposalNotFoundException>(() => proposal.CancelAutomaticAcceptance(other));
        Assert.Equal(0, proposal.PendingCount());
    }

    [Fact]
    public void AnAutomaticMergeIsDecidedForEveryItemInTheNameOfTheRule()
    {
        Aggregate proposal = Submit(Valued(Key("GET /a"), ["contract"], []), Valued(Key("GET /b"), ["contract"], []));
        Verdict verdict = Verdict.AutomaticallyMerged(new DecisionReason("merged"));
        DateTimeOffset at = At("2026-12-04T11:02:00Z");

        IReadOnlyList<ProposalItemDecided> decisions = proposal.AutomaticMergeDecisions(verdict, at);

        Assert.Equal([Key("GET /a"), Key("GET /b")], decisions.Select(decided => decided.Item.Key).ToList());
        Assert.All(decisions, decided => Assert.Equal(new Ruling(verdict, new DecisionStamp(Reviewer.TeamRule, at)), decided.Ruling));
        List<ProposalItemDecided> journaled = [];
        Assert.Equal(decisions, proposal.JournalAutomaticMerge(verdict, at, journaled.Add));
        Assert.Equal(decisions, journaled);
    }

    [Fact]
    public void TheTeamRuleAcceptsNothingWhileTheChecksFindSomething()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        Assert.Empty(proposal.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"),
            new AcceptanceSafeguards(() => false, NoJournal)));
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void AnAcceptanceTheJournalCouldNotKeepLeavesItsItemAndTheNextOnesPending()
    {
        Aggregate proposal = Submit(Valued(Key("GET /first"), ["contract"], []),
            Valued(Key("GET /second"), ["contract"], []), Valued(Key("GET /third"), ["contract"], []));
        List<ProposalItemDecided> journaled = [];
        AcceptanceSafeguards failingOnTheSecond = new(() => true, decided =>
        {
            if (journaled.Count > 0)
            {
                throw new InvalidOperationException("journal full");
            }

            journaled.Add(decided);
        });
        Assert.Throws<InvalidOperationException>(() => proposal.AcceptAutomatically(new AcceptanceRule(0m),
            At("2026-12-04T11:02:00Z"), failingOnTheSecond));
        Assert.Equal([new DecidedItem(ProposalIdentifier, Key("GET /first"))], journaled.Select(decided => decided.Item).ToList());
        Assert.Equal(2, proposal.PendingCount());
        proposal.CancelAutomaticAcceptance(Key("GET /first"), ClaireAt1042, new ProposalId("withdrawal"), KeepFiles, NoJournal);
        Assert.Throws<AutomaticAcceptanceNotFoundException>(() => proposal.CancelAutomaticAcceptance(Key("GET /second"),
            ClaireAt1042, new ProposalId("withdrawal"), KeepFiles, NoJournal));
    }

    [Fact]
    public void ACancellationTheJournalCouldNotKeepLeavesTheAcceptanceAsItWas()
    {
        Aggregate proposal = Submit(Valued(ReadPastry, ["contract"], []));
        proposal.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), Deliverable);
        Assert.Throws<InvalidOperationException>(() => proposal.CancelAutomaticAcceptance(ReadPastry, ClaireAt1042,
            new ProposalId("withdrawal"), KeepFiles, decided => throw new InvalidOperationException("journal full")));
        Assert.Equal(0, proposal.PendingCount());
        proposal.CancelAutomaticAcceptance(ReadPastry, ClaireAt1042, new ProposalId("withdrawal"), KeepFiles, NoJournal);
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void EachWithdrawalAfterApprovalLeavesOutEveryAcceptanceWithdrawnSoFarAndOneIsWithdrawnOnce()
    {
        Aggregate proposal = Submit(Valued(Key("GET /a"), ["contract"], []), Valued(Key("GET /b"), ["contract"], []));
        proposal.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), Deliverable);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        List<IReadOnlyList<ReviewItemKey>> filtered = [];
        Filter recording = new((files, rejected) =>
        {
            filtered.Add(rejected);
            return files;
        });
        proposal.CancelAutomaticAcceptance(Key("GET /a"), ClaireAt1042, new ProposalId("w1"), recording, NoJournal);
        proposal.CancelAutomaticAcceptance(Key("GET /b"), ClaireAt1042, new ProposalId("w2"), recording, NoJournal);
        Assert.Equal([[Key("GET /a")], [Key("GET /a"), Key("GET /b")]], filtered);
        Assert.Throws<AutomaticAcceptanceNotFoundException>(() => proposal.CancelAutomaticAcceptance(Key("GET /a"),
            ClaireAt1042, new ProposalId("w3"), recording, NoJournal));
        Assert.Equal(2, filtered.Count);
        Assert.Equal(0, proposal.PendingCount());
    }

    [Fact]
    public void OnlyAnApprovedProposalWhoseEveryItemTheRuleAcceptedQualifiesForAnAutomaticMerge()
    {
        Aggregate proposal = Submit(Valued(Key("GET /a"), ["contract"], []), Valued(Key("GET /b"), ["contract"], []));
        proposal.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), Deliverable);
        Assert.Equal(MergeStopCause.NotApproved, proposal.AutomaticMergeHold());
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Assert.Null(proposal.AutomaticMergeHold());
        proposal.CancelAutomaticAcceptance(Key("GET /b"), ClaireAt1042, new ProposalId("w1"), KeepFiles, NoJournal);
        Assert.Equal(MergeStopCause.NotAcceptedByRule, proposal.AutomaticMergeHold());
    }

    [Fact]
    public void AnItemAPersonDecidedOrAProposalWithoutItemNeverQualifiesForAnAutomaticMerge()
    {
        Aggregate byClaire = Submit(Valued(Key("GET /a"), ["contract"], []), Valued(Key("GET /b"), ["contract"], []));
        byClaire.Decide(Key("GET /a"), ByClaire);
        byClaire.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), Deliverable);
        byClaire.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Aggregate empty = Submit();
        empty.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Assert.Equal(MergeStopCause.NotAcceptedByRule, byClaire.AutomaticMergeHold());
        Assert.Equal(MergeStopCause.NotAcceptedByRule, empty.AutomaticMergeHold());
    }

    [Fact]
    public void ANoteOfTheProducerOnTheWholeProposalKeepsItFromAnAutomaticMergeButANoticeDoesNot()
    {
        ReviewItem item = Valued(ReadPastry, ["contract"], []);
        Aggregate noted = Aggregate.Submit(ProposalIdentifier, TeamSpace, Content, [item], [], [new ProposalNote("Something", [])]);
        Aggregate noticed = Aggregate.Submit(ProposalIdentifier, TeamSpace, Content,
            [Valued(ReadPastry, ["contract"], [])], [new Notice(new OperationKey("GET /pastry"), "NoDeclaredErrorResponse")]);
        foreach (Aggregate proposal in new[] { noted, noticed })
        {
            proposal.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), Deliverable);
            proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        }

        Assert.Equal(MergeStopCause.ProducerReports, noted.AutomaticMergeHold());
        Assert.Null(noticed.AutomaticMergeHold());
    }

    [Fact]
    public void JournalsTheAutomaticMergeOfEveryItemInTheNameOfTheRuleWithoutChangingThem()
    {
        Aggregate proposal = Submit(Valued(Key("GET /a"), ["contract"], []), Valued(Key("GET /b"), ["contract"], []));
        proposal.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), Deliverable);
        List<ProposalItemDecided> journaled = [];
        Verdict merged = Verdict.AutomaticallyMerged(new DecisionReason("https://github.com/o/r/pull/42 · 9f8e"));
        IReadOnlyList<ProposalItemDecided> entries = proposal.JournalAutomaticMerge(merged, At("2026-12-04T11:05:00Z"), journaled.Add);
        Ruling byTheRule = new(merged, new DecisionStamp(Reviewer.TeamRule, At("2026-12-04T11:05:00Z")));
        Assert.Equal([new ProposalItemDecided(new DecidedItem(ProposalIdentifier, Key("GET /a")), byTheRule),
            new ProposalItemDecided(new DecidedItem(ProposalIdentifier, Key("GET /b")), byTheRule)], entries);
        Assert.Equal(entries, journaled);
        Assert.Equal(Decision.AutomaticallyAccepted, VerdictKind.AutomaticallyMerged.ItemDecision());
        Assert.Equal(Decision.AutomaticallyAccepted, VerdictKind.AutomaticMergeStopped.ItemDecision());
        Assert.Equal(0, proposal.PendingCount());
    }

    [Fact]
    public void ThePullRequestDecisionsCoverEveryItemOfTheFrozenSnapshotWithoutChangingThem()
    {
        ReviewItemKey withdrawn = Key("GET /withdrawn");
        Aggregate proposal = Submit(Valued(withdrawn, ["contract"], []), Pending(ReadPastry), Pending(ListPastries));
        proposal.Decide(ReadPastry, new Ruling(Verdict.Rejected(new DecisionReason("doublon")), ClaireAt1042));
        proposal.Decide(ListPastries, ByClaire);
        proposal.AcceptAutomatically(new AcceptanceRule(0m), At("2026-12-04T11:02:00Z"), Deliverable);
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        proposal.CancelAutomaticAcceptance(withdrawn, ClaireAt1042, new ProposalId("withdrawal"), KeepFiles, NoJournal);
        Ruling opened = new(Verdict.PullRequestOpened(new DecisionReason("https://github.com/o/r/pull/42")), ClaireAt1042);
        IReadOnlyList<ProposalItemDecided> entries = proposal.JournalPullRequest(opened);
        Assert.Equal([new ProposalItemDecided(new DecidedItem(ProposalIdentifier, withdrawn), opened),
            new ProposalItemDecided(new DecidedItem(ProposalIdentifier, ListPastries), opened)], entries);
        Assert.Equal(entries, proposal.JournalPullRequest(opened));
        Assert.Equal(VerdictKind.PullRequestOpened, opened.Verdict.Decision);
        Assert.Equal(Decision.Accepted, VerdictKind.PullRequestOpened.ItemDecision());
        Assert.Equal(0, proposal.PendingCount());
    }

    [Fact]
    public void ARuleHoldsAThresholdBetweenZeroAndOne()
    {
        Assert.Throws<ArgumentException>(() => new AcceptanceRule(-0.01m));
        Assert.Throws<ArgumentException>(() => new AcceptanceRule(1.01m));
        Assert.Equal(1m, new AcceptanceRule(1m).Threshold);
    }

    private static DateTimeOffset At(string instant) => DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

    private static ReviewItem Valued(ReviewItemKey key, string[] origins, ItemNote[] notes) =>
        ReviewItem.Pending(key, new Provenance("nominal", null,
            new ItemValues(origins.Select(origin => new ValueProvenance("response.body." + origin.Length, "1", origin)).ToValueList(),
                [.. notes])));

    private static Checks Failing(DeliveryCheck failed, CheckFinding finding) =>
        new(candidate => candidate.Report([.. new[]
        {
            DeliveryCheck.OpenapiValid, DeliveryCheck.ApiExamplesValid, DeliveryCheck.OperationKeysConform,
            DeliveryCheck.BodiesConform, DeliveryCheck.ArazzoValid,
        }.Select(check => check == failed ? new CheckResult(check, [finding]) : CheckResult.Passed(check))]));

    private static ReviewItem PricedAt(string price) =>
        ReviewItem.Pending(ReadPastry, new Provenance("nominal", null,
            new ItemValues([new ValueProvenance("request.body.price", price, "contract")], [])));

    private static Aggregate Submit(params ReviewItem[] items) =>
        Aggregate.Submit(ProposalIdentifier, TeamSpace, Content, items);

    private static ReviewItem Pending(ReviewItemKey key) => ReviewItem.Pending(key, new Provenance("nominal"));

    private static ReviewItemKey Key(string operation) => new(new OperationKey(operation), new ItemName("nominal"));

    private static Description Telling(List<object> told) => new()
    {
        OnIdentifiedBy = id => told.Add(id),
        OnContent = content => told.Add(content),
        OnPending = count => told.Add(count),
        OnApproved = approved => told.Add(approved),
    };

    private static List<string> RejectedOf(Aggregate proposal)
    {
        List<string> rejected = [];
        proposal.DescribeTo(new Description
        {
            OnItem = (key, provenance, decision) =>
            {
                if (decision == Decision.Rejected)
                {
                    rejected.Add(key.Operation.Value);
                }
            },
        });
        return rejected;
    }

    private static List<SourceContract> ContractsOf(Aggregate proposal)
    {
        List<SourceContract> told = [];
        proposal.DescribeTo(new Description { OnContract = told.Add });
        return told;
    }
}
