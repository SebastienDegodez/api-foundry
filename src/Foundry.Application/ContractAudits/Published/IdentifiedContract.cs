namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// What a contract text is (FR-301): the name of its API, its version, the print of its shape and version, and its
/// operations.
/// </summary>
public sealed record IdentifiedContract(string Name, string Version, string Print, IReadOnlyList<IdentifiedOperation> Operations);

/// <summary>An operation of a contract: its verb and path (<c>POST /refunds</c>) and its <c>operationId</c>, none when the contract gives none.</summary>
public sealed record IdentifiedOperation(string Key, string? Id);
