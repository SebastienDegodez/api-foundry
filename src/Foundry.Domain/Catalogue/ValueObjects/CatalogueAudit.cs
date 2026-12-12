namespace Foundry.Domain.Catalogue;

/// <summary>
/// The state of the audit of an API of the catalogue (FR-102, NFR-03): its last successful audit and its last failed
/// audit, each none until there is one. A successful audit replaces the last one and clears the failure; a failed audit
/// keeps the last successful one, date included, and dates the failure; a contract unchanged keeps everything as it is.
/// </summary>
public sealed record CatalogueAudit(SuccessfulAudit? Success, AuditFailure? Failure)
{
    /// <summary>Never audited: neither counts nor date.</summary>
    public static CatalogueAudit None { get; } = new(null, null);

    /// <summary>The audit of the contract of this print, which found these counts, made at <paramref name="auditedAt"/>.</summary>
    public static CatalogueAudit Succeeded(AuditedPrint print, FindingCounts counts, DateTimeOffset auditedAt) =>
        new(new SuccessfulAudit(print, new AuditSummary(counts, auditedAt)), null);

    /// <summary>This audit after a failed one at <paramref name="failedAt"/>: the last successful audit stays.</summary>
    public CatalogueAudit Failed(DateTimeOffset failedAt) => this with { Failure = new AuditFailure(failedAt) };

    /// <summary>
    /// The print the next audit compares with: that of the last successful audit; none while never audited or after a
    /// failed audit, so that the next pass tries again.
    /// </summary>
    public AuditedPrint? PrintToCompare() => Failure is null ? Success?.Print : null;

    /// <summary>The errors and warnings of the last successful audit; none while never audited.</summary>
    public FindingCounts? Counts() => Success?.Counts();

    /// <summary>When the last successful audit was made; none while never audited.</summary>
    public DateTimeOffset? AuditedAt() => Success?.AuditedAt();

    /// <summary>When the last failed audit was tried; none since the last successful one.</summary>
    public DateTimeOffset? FailedAt() => Failure?.At;
}
