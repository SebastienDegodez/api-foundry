using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>What the traffic showed of an operation: how many calls, and the fields of their bodies.</summary>
public sealed record OperationEvidence(int Calls, ValueList<ProposedField> Fields);
