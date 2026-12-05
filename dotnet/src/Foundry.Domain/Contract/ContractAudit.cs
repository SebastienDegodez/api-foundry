namespace Foundry.Domain.Contract;

/// <summary>One contract and its audit report (E1.9).</summary>
public sealed record ContractAudit(AuditedContract Contract, AuditReport Report);
