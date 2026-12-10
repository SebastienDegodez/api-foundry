using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The structure of a flow's traffic as a proposed contract keeps it: each operation with its fields and their types, and
/// the OpenAPI document written from them (names, types, <c>required</c> lists). It has no place for an example, an enum,
/// a default or any other value observed in the traffic (NFR-02).
/// </summary>
public sealed record ContractStructure(ValueList<ProposedOperation> Operations, DocumentText Document);
