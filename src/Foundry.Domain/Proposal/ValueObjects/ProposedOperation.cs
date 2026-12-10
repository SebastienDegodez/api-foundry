namespace Foundry.Domain.Proposal;

/// <summary>One operation of a proposed contract: its route and what the traffic showed of it.</summary>
public sealed record ProposedOperation(OperationRoute Route, OperationEvidence Evidence);
