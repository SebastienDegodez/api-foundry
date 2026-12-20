using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The operation the traffic showed a divergence on, and what the divergence is (EP-001-S21).</summary>
public sealed record DivergenceSighting(OperationKey Operation, DivergenceFinding Finding);
