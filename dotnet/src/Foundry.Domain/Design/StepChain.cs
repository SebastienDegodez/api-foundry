using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// An identifier one step gives the next: the operation of the step that produces it and that of the step that
/// consumes it.
/// </summary>
public sealed record StepChain(OperationKey Producer, OperationKey Consumer);
