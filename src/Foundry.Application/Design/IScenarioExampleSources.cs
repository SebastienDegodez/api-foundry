namespace Foundry.Application.Design;

/// <summary>
/// The one read-only sources port of the scenario proposals (<c>ProposeScenarioExamples</c>): the example generation's
/// reads and ownership reads of <see cref="IExampleGenerationSources"/>, and the scenario link reads of
/// <see cref="IScenarioLinkSources"/> (the mappings and the scenarios of a feature file). Served by one forwarding adapter
/// of Infrastructure.
/// </summary>
public interface IScenarioExampleSources : IExampleGenerationSources, IScenarioLinkSources;
