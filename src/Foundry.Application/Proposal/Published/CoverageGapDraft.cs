using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published record: what a submitting context could not cover, the field (empty for the whole operation), the
/// technique and algorithm that tried, and the reason code.
/// </summary>
public sealed record CoverageGapDraft(
    OperationKey Operation,
    string Field,
    string Technique,
    AlgorithmReference? Algorithm,
    string Reason);
