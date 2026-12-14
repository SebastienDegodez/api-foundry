using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// Claire's feature files: each path with its <c>Background</c> steps and its scenarios, read back as the Gherkin reader
/// reads them, each scenario keeping the background steps apart from its own (in-memory double of the scenario reader; the
/// real reader is proven by the Gherkin reader tests and the walking skeleton on the reference <c>order-flow.feature</c>).
/// </summary>
internal sealed class ClaireFeatures : IScenarioReaderGateway
{

    public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => ValueTask.FromResult(Read(feature));
    private readonly OrderedDictionary<string, List<Scenario>> scenarios = [];
    private readonly OrderedDictionary<string, IReadOnlyList<string>> backgrounds = [];
    private readonly HashSet<string> unreadable = [];

    internal void Background(string path, IReadOnlyList<string> steps)
    {
        backgrounds[path] = [.. steps];
        ScenariosOf(path);
    }

    internal void Scenario(string path, string name, IReadOnlyList<string> steps)
    {
        backgrounds.TryGetValue(path, out var background);
        ScenariosOf(path).Add(Domain.Design.Scenario.Of(path, name, [], new ScenarioSteps(background ?? [], steps), ScenarioRows.None()));
    }

    /// <summary>A file the Gherkin reader refuses, as it refuses a text that is no Gherkin.</summary>
    internal void Unreadable(string path)
    {
        unreadable.Add(path);
        ScenariosOf(path);
    }

    internal IReadOnlyList<FeatureDocument> Documents() => [.. scenarios.Keys.Select(path => new FeatureDocument(path, "Feature: " + path))];

    public IReadOnlyList<Scenario> Read(FeatureDocument feature)
    {
        if (unreadable.Contains(feature.Path))
        {
            throw new InvalidDataException("no Gherkin in " + feature.Path);
        }

        return scenarios.TryGetValue(feature.Path, out var found) ? [.. found] : [];
    }

    private List<Scenario> ScenariosOf(string path)
    {
        if (!scenarios.TryGetValue(path, out var found))
        {
            found = [];
            scenarios[path] = found;
        }

        return found;
    }
}
