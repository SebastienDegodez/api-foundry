namespace Foundry.Domain.Catalogue;

/// <summary>The last successful audit of the contract of an API (FR-102): the print of the contract it read and its summary.</summary>
public sealed record SuccessfulAudit(AuditedPrint Print, AuditSummary Summary)
{
    internal FindingCounts Counts() => Summary.Counts;

    internal DateTimeOffset AuditedAt() => Summary.AuditedAt;
}
