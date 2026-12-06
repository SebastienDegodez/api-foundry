using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The repositories a team space may reach (E1.1, E1.5, §11 Isolation): only those its settings name, none by default.
/// Port of AllowedRepositoriesTest.java.
/// </summary>
public sealed class AllowedRepositoriesTests
{
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");

    [Fact]
    public void AllowsNoneByDefault()
    {
        Assert.False(AllowedRepositories.None().Allows(OrderApi));
    }
}
