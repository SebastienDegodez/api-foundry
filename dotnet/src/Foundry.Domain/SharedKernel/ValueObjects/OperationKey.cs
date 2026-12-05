namespace Foundry.Domain.SharedKernel;

/// <summary>A REST operation written <c>VERB /path</c>, as APIExamples v1alpha1 indexes it (PRD §5). Shared kernel.</summary>
public sealed record OperationKey(string Value);
