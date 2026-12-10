namespace Foundry.Domain.Proposal;

/// <summary>What the traffic showed of an operation: how many calls, and the fields of their bodies.</summary>
public sealed record OperationEvidence(CallsSeen Calls, ProposedFields Fields);
