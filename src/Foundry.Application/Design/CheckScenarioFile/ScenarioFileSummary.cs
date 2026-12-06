namespace Foundry.Application.Design;

/// <summary>
/// Read Model of <see cref="CheckScenarioFileQuery"/>: the file's repository path, how many scenarios it holds and how many
/// operations of the contract they link to.
/// </summary>
public sealed record ScenarioFileSummary(string Path, int Scenarios, int LinkedOperations);
