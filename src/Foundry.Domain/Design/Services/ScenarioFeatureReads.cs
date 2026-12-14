using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Reads the scenarios of the feature files a team sends (E3.1): at most <see cref="MostFeatures"/> files of at most
/// <see cref="LongestFeature"/> characters. The others, and any the reader cannot read, are counted unread. Pure: the reader
/// is passed in, and its reads run in file order and stop at the bounds.
/// </summary>
public static class ScenarioFeatureReads
{
    public const int MostFeatures = 20;

    public const int LongestFeature = 256 * 1024;

    public static FeatureScenarios Read(IReadOnlyList<FeatureDocument> features, Func<FeatureDocument, IReadOnlyList<Scenario>?> read)
    {
        var found = features.Take(MostFeatures).Select(feature => ReadOne(feature, read)).ToList();
        return new FeatureScenarios(
            [.. found.OfType<IReadOnlyList<Scenario>>().SelectMany(scenarios => scenarios)],
            features.Count - found.Count(scenarios => scenarios is not null));
    }

    private static IReadOnlyList<Scenario>? ReadOne(FeatureDocument feature, Func<FeatureDocument, IReadOnlyList<Scenario>?> read)
    {
        if (feature.Content.Length > LongestFeature)
        {
            return null;
        }

        try
        {
            return read(feature);
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        {
            return null;
        }
    }

    /// <summary>The scenarios read, in file order, and the number of files that were not.</summary>
    public sealed record FeatureScenarios(ValueList<Scenario> Scenarios, int Unread);
}
