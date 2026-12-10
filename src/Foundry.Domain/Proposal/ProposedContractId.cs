namespace Foundry.Domain.Proposal;

/// <summary>
/// Typed identifier of a proposed contract: the SHA-256 of its OpenAPI document, in hexadecimal (FR-107). Two flows never
/// share one, the document naming its flow; a flow whose traffic changes gets another one (a new proposal).
/// </summary>
public sealed record ProposedContractId(string Value);
