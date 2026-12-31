using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DisabledTechniques;

/// <summary>Which selected techniques a generation leaves out because the team switched them off, in the cases no scenario reaches.</summary>
public sealed class LeftOutTechniquesTests
{
    [Theory]
    [InlineData("boundary-values", "boundary-values")]
    [InlineData("nominal", "")]
    [InlineData("state-transitions,equivalence-partitions,boundary-values,state-transitions", "state-transitions,boundary-values")]
    public void NamesEachSelectedTechniqueTheTeamSwitchedOffOnceInSelectionOrder(string selected, string leftOut)
    {
        var techniques = AlgorithmCatalog.LeftOut(
            [.. selected.Split(',').Select(Technique.WithText)],
            DisabledAlgorithms.Of(["boundary.values", "state.transitions"]));

        Assert.Equal(leftOut, string.Join(",", techniques.Select(technique => technique.Text)));
    }
}
