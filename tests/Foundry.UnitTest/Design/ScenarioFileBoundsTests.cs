using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The bounds of the feature files a person sends (design: docs/architecture/design.md, Bounded feature files): 20 files,
/// 256 Ki characters each, the limits themselves allowed.
/// </summary>
public sealed class ScenarioFileBoundsTests
{
    [Fact]
    public void TwentyFilesOfTheLongestLengthAreAllowed()
    {
        var features = Files(20, ScenarioFileBounds.LongestFile);

        Assert.Equal(features, ScenarioFileBounds.Bounded(features));
    }

    private static List<FeatureDocument> Files(int count, int length) =>
        [.. Enumerable.Range(1, count).Select(rank => new FeatureDocument("features/" + rank + ".feature", new string('F', length)))];
}
