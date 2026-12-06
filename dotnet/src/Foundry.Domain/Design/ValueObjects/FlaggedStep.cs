namespace Foundry.Domain.Design;

/// <summary>A step no workflow can hold: its flag and what the flag names (an operation, a field, a parameter), possibly empty.</summary>
public sealed record FlaggedStep(StepFlag Flag, string Detail) : IStepVerdict, IStepOutcome;
