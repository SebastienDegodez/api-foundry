using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// A proposed YAML file read as JSON within its bounds (§11 Données): as deep as the reading limit and as many nodes as
/// its budget are read, one more is refused with a sentence, never an exception.
/// </summary>
public sealed class YamlDocumentTests
{
    [Fact]
    public void SequencesNestedToTheDepthLimitAreRead()
    {
        var deep = new string('[', ReadingLimits.Depth) + "1" + new string(']', ReadingLimits.Depth);

        Assert.Null(YamlDocument.Read(deep).Unreadable);
    }

    [Fact]
    public void TheNodesOfTheBudgetAreReadAndOneMoreIsRefused()
    {
        Assert.Null(YamlDocument.Read("[1, 2]", 3).Unreadable);
        Assert.Equal("the document expands to too many nodes", YamlDocument.Read("[1, 2]", 2).Unreadable);
    }
}
