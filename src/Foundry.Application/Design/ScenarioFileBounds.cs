using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The bounds of the feature files a person sends (§11 Innocuité, E1.3): at most <see cref="MostFiles"/> files of at most
/// <see cref="LongestFile"/> characters each, the bounds of the workflows from Gherkin, checked before any file is parsed.
/// </summary>
public static class ScenarioFileBounds
{
    public const int MostFiles = ScenarioFeatureReads.MostFeatures;

    public const int LongestFile = ScenarioFeatureReads.LongestFeature;

    /// <summary>The files, when there are not too many and none is too long.</summary>
    public static IReadOnlyList<FeatureDocument> Bounded(IReadOnlyList<FeatureDocument> features)
    {
        if (features.Count > MostFiles)
        {
            throw new TooManyScenarioFilesException(MostFiles);
        }
        foreach (var feature in features)
        {
            Bounded(feature);
        }
        return features;
    }

    /// <summary>The file, when it is not too long.</summary>
    public static FeatureDocument Bounded(FeatureDocument feature) =>
        feature.Content.Length > LongestFile ? throw new ScenarioFileTooLongException(feature.Path, LongestFile) : feature;
}
