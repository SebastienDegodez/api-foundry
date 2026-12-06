namespace Foundry.Domain.Design;

/// <summary>One step of an existing workflow: its <c>stepId</c> and what it calls.</summary>
public sealed record WrittenStep(string StepId, WrittenCall Call);
