namespace Foundry.Domain.Contract;

/// <summary>Domain event: a contract of a team space was audited (E1.9). The store keeps the last one per contract key.</summary>
public sealed record ContractAudited(ContractAudit Audit, DateTimeOffset AuditedAt)
{
    public string Key() => Audit.Contract.Key();

    /// <summary>The source the audited contract was read from.</summary>
    public SourceKind Source() => Audit.Contract.Origin.Source;
}
