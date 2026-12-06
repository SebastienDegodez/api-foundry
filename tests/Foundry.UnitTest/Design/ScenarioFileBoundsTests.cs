using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The bounds of the feature files a person sends (design: docs/architecture/design.md, Bounded feature files): 20 files,
/// 256 Ki characters each, the limits themselves allowed. Port of ScenarioFileBoundsTest.java.
/// </summary>
public sealed class ScenarioFileBoundsTests
{
    [Fact]
    public void TwentyFilesOfTheLongestLengthAreAllowed()
    {
        var features = Files(20, ScenarioFileBounds.LongestFile);

        Assert.Equal(features, ScenarioFileBounds.Bounded(features));
    }

    [Fact]
    public void ATwentyFirstFileIsRefusedNamingTheBound()
    {
        var refusal = Assert.Throws<TooManyScenarioFilesException>(() => ScenarioFileBounds.Bounded(Files(21, 10)));

        Assert.Equal(20, refusal.Most);
    }

    [Fact]
    public void AFileOneCharacterTooLongIsRefusedNamingIt()
    {
        var refusal = Assert.Throws<ScenarioFileTooLongException>(() => ScenarioFileBounds.Bounded(Files(2, ScenarioFileBounds.LongestFile + 1)));

        Assert.Equal("features/1.feature", refusal.Path);
        Assert.Equal(262144, refusal.Longest);
    }

    private static List<FeatureDocument> Files(int count, int length) =>
        [.. Enumerable.Range(1, count).Select(rank => new FeatureDocument("features/" + rank + ".feature", new string('F', length)))];
}
