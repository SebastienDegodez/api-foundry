using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.GherkinTraceability;

/// <summary>
/// In-memory double of the scenario reader: answers the scenarios a step prepared for a feature path. The real
/// io.cucumber:gherkin reader is proven by the integration tests on the reference feature files.
/// </summary>
internal sealed class InMemoryScenarioReader : IScenarioReaderGateway
{

    public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => ValueTask.FromResult(Read(feature));
    private readonly Dictionary<string, List<Scenario>> scenarios = [];

    public void Prepare(string featurePath, Scenario scenario)
    {
        if (!scenarios.TryGetValue(featurePath, out var prepared))
        {
            prepared = [];
            scenarios[featurePath] = prepared;
        }
        prepared.Add(scenario);
    }

    public IReadOnlyList<Scenario> Read(FeatureDocument feature) =>
        [.. scenarios.GetValueOrDefault(feature.Path) ?? []];
}
