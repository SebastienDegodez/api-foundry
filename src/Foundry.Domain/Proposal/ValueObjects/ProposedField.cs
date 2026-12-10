namespace Foundry.Domain.Proposal;

/// <summary>One field of an operation of a proposed contract: where it is and its schema, never a value (NFR-02).</summary>
public sealed record ProposedField(FieldPlacement Placement, FieldSchema Schema);
