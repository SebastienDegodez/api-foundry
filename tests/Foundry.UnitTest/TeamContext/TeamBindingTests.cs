using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>A binding to one repository is narrower than one to every repository of its owner, however long their names.</summary>
public sealed class TeamBindingTests
{
    [Fact]
    public void ABindingToOneRepositoryIsNarrowerThanOneToItsOwner()
    {
        TeamBinding repository = new(new TeamSpaceId("payments-team"), new RepositoryScope(Forge.GitHub, "ab/c"));
        TeamBinding owner = new(new TeamSpaceId("orders-team"), new RepositoryScope(Forge.GitHub, "ab/*"));

        Assert.True(repository.NarrowerThan(owner));
        Assert.False(owner.NarrowerThan(repository));
    }
}
