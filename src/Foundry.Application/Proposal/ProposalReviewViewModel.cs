using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of a proposal under review (event model, slice P4): its files, its items, what the submission could not
/// cover, the notices of its producer and its notes on the proposal as a whole, and the confidence threshold of the team
/// space its items' scores are held against and whether the team allows automatic acceptance above it (E4.3).
/// </summary>
public sealed record ProposalReviewViewModel(
    ProposalId ProposalId,
    ProposalSubject Subject,
    ValueList<ProposedFile> Files,
    ValueList<ProposalReviewViewModel.Item> Items,
    ValueList<CoverageGap> Uncovered,
    int PendingCount,
    bool Approved,
    ValueList<ProposalReviewViewModel.Notice> Notices,
    ValueList<ProposalNote> Notes,
    decimal Threshold,
    bool ThresholdInvalid,
    bool AutomaticAcceptance)
{
    /// <summary>What its examples are of (E1.11).</summary>
    public ContractProtocol Protocol { get; init; }

    /// <summary>Whether its examples are of messages (AsyncAPI) instead of calls (E1.11).</summary>
    public bool Events => Protocol == ContractProtocol.Events;

    /// <summary>
    /// One review item: its key, the technique and versioned algorithm that produced it, its decision, its values with
    /// their origins and what its producer reports about them, the scenario it comes from, if any (E1.3), and the
    /// observed calls it stands for, if any (E2.16), its confidence score from the origins of its values and whether
    /// that score is below the team's threshold (E4.3, E4.6).
    /// </summary>
    public sealed record Item(
        ReviewItemKey Key,
        string Technique,
        AlgorithmReference? Algorithm,
        Decision Decision,
        ValueList<ValueProvenance> Values,
        ValueList<ItemNote> Notes,
        ScenarioProvenance? Scenario,
        RepresentedCalls? RepresentedCalls,
        ConfidenceScore Confidence,
        bool BelowThreshold);

    /// <summary>What the producer of the proposal reports about one operation, as a reason (<c>NoDeclaredErrorResponse</c>).</summary>
    public sealed record Notice(OperationKey Operation, string Reason);
}
