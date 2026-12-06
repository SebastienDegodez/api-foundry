using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Proposal;

/// <summary>
/// Published record: one check, by its code (<c>api-examples-v1alpha1</c>), its outcome (<c>passed</c>, <c>flagged</c>,
/// <c>failed</c>) and its findings.
/// </summary>
public sealed record CheckVerdict(string Check, string Outcome, ValueList<CheckIssue> Findings);
