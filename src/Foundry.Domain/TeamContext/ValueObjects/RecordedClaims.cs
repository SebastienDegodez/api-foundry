using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>What was recorded of the claims on the APIs, in the order it was: their steps, in their own journal, and the assignments that validated one.</summary>
public sealed record RecordedClaims(ValueList<ApiClaimEntry> Entries, ValueList<ApiClaimAnswer> Answers)
{
    /// <summary>The last entry of each space about each API.</summary>
    internal IEnumerable<ApiClaimEntry> Latest() => Entries.GroupBy(entry => entry.Change.Claim.Wanted).Select(wanted => wanted.Last());

    /// <summary>Whether this decision validated this claim.</summary>
    internal bool Validated(ApiClaimId claim, ApiAssignmentDecision decision) => Answers.Contains(new ApiClaimAnswer(claim, decision));
}
