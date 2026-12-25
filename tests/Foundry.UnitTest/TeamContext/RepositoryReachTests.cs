using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// A team space reaches a repository only when its settings name it and an administrator bound it to the team space (E1.5,
/// E5.6, §11 Isolation).
/// </summary>
public sealed class RepositoryReachTests
{
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");

    [Fact]
    public void A_repository_named_and_bound_is_reached()
    {
        var settings = new AllowedRepositories([OrderApi]);
        var bound = new BoundRepositories([new RepositoryScope(Forge.GitHub, "payments/order-api")]);

        Assert.True(settings.Reaches(OrderApi, bound));
    }

    [Fact]
    public void A_repository_named_but_not_bound_is_refused()
    {
        var settings = new AllowedRepositories([OrderApi]);

        Assert.False(settings.Reaches(OrderApi, new BoundRepositories([])));
    }

    [Fact]
    public void A_repository_bound_but_not_named_is_refused()
    {
        var settings = new AllowedRepositories([OrderApi]);
        var bound = new BoundRepositories([new RepositoryScope(Forge.GitHub, "claims/claims-api")]);

        Assert.False(settings.Reaches(ClaimsApi, bound));
    }

    [Fact]
    public void Settings_that_name_no_repository_reach_none()
    {
        var bound = new BoundRepositories([new RepositoryScope(Forge.GitHub, "payments/order-api")]);

        Assert.False(AllowedRepositories.None().Reaches(OrderApi, bound));
    }
}
