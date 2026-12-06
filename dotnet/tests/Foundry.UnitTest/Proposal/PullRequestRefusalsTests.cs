namespace Foundry.UnitTest.Proposal;

using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

/// <summary>What the entry points answer of a pull request refused by the forge or of a team folder changed meanwhile.</summary>
public sealed class PullRequestRefusalsTests
{
    [Fact]
    public void ARefusedPullRequestNamesItsForgeAndItsBranch()
    {
        PullRequestRefusedException refused = new(Forge.GitHub, new BranchName("foundry/order-api-1.3"));

        Assert.Equal((Forge.GitHub, new BranchName("foundry/order-api-1.3")), (refused.Forge, refused.Branch));
    }

    [Fact]
    public void AnOutdatedTeamFolderNamesItsBaseAndItsFile()
    {
        RepositoryBranch @base = RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main");
        TeamFolderOutdatedException outdated = new(@base, ".foundry/config.yaml");

        Assert.Equal((@base, ".foundry/config.yaml"), (outdated.Base, outdated.Path));
    }
}
