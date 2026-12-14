using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The dispatch rule of an operation, deduced from what the generation varied (#626): the first choice whose condition
/// holds names the example served, otherwise the fallback example. Each name is the exact name of a generated example.
/// </summary>
public sealed record DispatchRule(ValueList<DispatchChoice> Choices, ExampleName Otherwise);

/// <summary>When the condition holds, the example served.</summary>
public sealed record DispatchChoice(IDispatchCondition Condition, ExampleName Example);
