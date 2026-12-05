namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

/// <summary>The functional interfaces of the proposal, as the Java tests wrote them: with lambdas.</summary>
internal sealed class Conformance(Func<ProposedDelivery, ReviewItemKey, ValueEdit, ConformanceFindings> judge) : IValueConformance
{
    public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) => judge(delivery, key, edit);
}

internal sealed class Corrector(Func<ProposedFiles, ReviewItemKey, Correction, ProposedFiles> corrected) : IExampleCorrector
{
    public ProposedFiles Corrected(ProposedFiles files, ReviewItemKey key, Correction correction) => corrected(files, key, correction);
}

internal sealed class Writer(Func<Foundry.Domain.Proposal.Proposal, PullRequestText> write) : IPullRequestWriter
{
    public PullRequestText Write(Foundry.Domain.Proposal.Proposal proposal) => write(proposal);
}

internal sealed class Filter(Func<ProposedFiles, IReadOnlyList<ReviewItemKey>, ProposedFiles> without) : IRejectionFilter
{
    public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected) => without(files, rejected);
}

internal sealed class Checks(Func<DeliveryCandidate, CheckReport> check) : IDeliveryChecks
{
    public CheckReport Check(DeliveryCandidate candidate) => check(candidate);
}

/// <summary>A description that tells only what the test listens to (the Java tests used anonymous subclasses).</summary>
internal sealed class Description : IProposalDescription
{
    public Action<ProposalId>? OnIdentifiedBy { get; init; }

    public Action<ProposedContent>? OnContent { get; init; }

    public Action<SourceContract>? OnContract { get; init; }

    public Action<ReviewItemKey, Provenance, Decision>? OnItem { get; init; }

    public Action<IReadOnlyList<ProposalNote>>? OnNotes { get; init; }

    public Action<int>? OnPending { get; init; }

    public Action<bool>? OnApproved { get; init; }

    public Action<ReviewItemKey, Severity>? OnChange { get; init; }

    public Action<PullRequestText>? OnPullRequestText { get; init; }

    public Action<PullRequestText>? OnApprovedPullRequestText { get; init; }

    public void IdentifiedBy(ProposalId id) => OnIdentifiedBy?.Invoke(id);

    public void Content(ProposedContent content) => OnContent?.Invoke(content);

    public void Contract(SourceContract contract) => OnContract?.Invoke(contract);

    public void Item(ReviewItemKey key, Provenance provenance, Decision decision) => OnItem?.Invoke(key, provenance, decision);

    public void Notes(IReadOnlyList<ProposalNote> notes) => OnNotes?.Invoke(notes);

    public void Pending(int count) => OnPending?.Invoke(count);

    public void Approved(bool approved) => OnApproved?.Invoke(approved);

    public void Change(ReviewItemKey key, Severity severity) => OnChange?.Invoke(key, severity);

    public void PullRequestText(PullRequestText text) => OnPullRequestText?.Invoke(text);

    public void ApprovedPullRequestText(PullRequestText text) => OnApprovedPullRequestText?.Invoke(text);
}
