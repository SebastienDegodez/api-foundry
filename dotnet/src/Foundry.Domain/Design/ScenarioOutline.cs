namespace Foundry.Domain.Design;

/// <summary>
/// What a scenario runs (E1.3): its step texts, its background's apart, and the rows of its <c>Examples</c> tables.
/// </summary>
public sealed record ScenarioOutline(ScenarioSteps Steps, ScenarioRows Rows);
