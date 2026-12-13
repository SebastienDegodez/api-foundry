using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Reads the scenarios of the feature files a team sends (E3.1): at most <see cref="MostFeatures"/> files of at most
/// <see cref="LongestFeature"/> characters. The others, and any the Gherkin reader cannot read, are counted unread.
/// </summary>
public sealed class ScenarioFeatureReader(IScenarioReaderGateway reader)
{
    internal const int MostFeatures = 20;
    internal const int LongestFeature = 256 * 1024;

    internal FeatureScenarios Read(IReadOnlyList<FeatureDocument> features)
    {
        var read = features.Take(MostFeatures).Select(Scenarios).ToList();
        return new FeatureScenarios(
            [.. read.OfType<IReadOnlyList<Scenario>>().SelectMany(found => found)],
            features.Count - read.Count(found => found is not null));
    }

    internal sealed record FeatureScenarios(IReadOnlyList<Scenario> Scenarios, int Unread);

    private IReadOnlyList<Scenario>? Scenarios(FeatureDocument feature)
    {
        if (feature.Content.Length > LongestFeature)
        {
            return null;
        }

        try
        {
            return reader.Read(feature);
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        {
            return null;
        }
    }
}
