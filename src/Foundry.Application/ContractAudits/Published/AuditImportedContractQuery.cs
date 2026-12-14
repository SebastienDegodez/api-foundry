using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Query: the audit of the contract Microcks holds for an imported API (EP-001-S03, FR-102), published by Contract
/// governance for the catalogue: the API, its owner, which chooses the ruleset, and the print of the last contract audited
/// with success, none when the API was never audited or its last attempt failed.
/// </summary>
public sealed record AuditImportedContractQuery(ApiIdentity Api, ApiOwner Owner, string? AuditedPrint);
