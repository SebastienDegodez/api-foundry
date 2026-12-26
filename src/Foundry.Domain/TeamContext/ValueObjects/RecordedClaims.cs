using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>What was recorded of the claims on the APIs, in the order it was: their steps, in their own journal, and the assignments that validated one.</summary>
public sealed record RecordedClaims(ValueList<ApiClaimEntry> Entries, ValueList<ApiClaimAnswer> Answers)
{
    /// <summary>What was recorded, but about the APIs of these names.</summary>
    internal RecordedClaims Without(IReadOnlySet<ApiName> names) =>
        this with { Entries = new ValueList<ApiClaimEntry>(Entries.Where(entry => !names.Contains(entry.Change.Claim.Wanted.Api))) };

    /// <summary>The last entry of each space about each API, in the order they were recorded.</summary>
    internal IEnumerable<ApiClaimEntry> Latest() => Entries.Reverse().DistinctBy(entry => entry.Change.Claim.Wanted).Reverse();

    /// <summary>Whether this decision validated this claim.</summary>
    internal bool Validated(ApiClaimId claim, ApiAssignmentDecision decision) => Answers.Contains(new ApiClaimAnswer(claim, decision));
}
