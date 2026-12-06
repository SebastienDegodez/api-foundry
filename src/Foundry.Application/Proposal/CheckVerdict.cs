using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Published record: one check, by its code (<c>api-examples-v1alpha1</c>), its outcome (<c>passed</c>, <c>flagged</c>,
/// <c>failed</c>) and its findings.
/// </summary>
public sealed record CheckVerdict(string Check, string Outcome, ValueList<CheckIssue> Findings)
{
    /// <summary>Whether the check failed, as <see cref="CheckOutcome.Failed"/> is published.</summary>
    public bool HasFailed() => string.Equals(Outcome, nameof(CheckOutcome.Failed), StringComparison.OrdinalIgnoreCase);
}
