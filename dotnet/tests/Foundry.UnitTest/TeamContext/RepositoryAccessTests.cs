using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// A team space reaches a repository only when its settings name it and an administrator bound it to the team space (E1.5,
/// E5.6, §11 Isolation). Port of RepositoryAccessTest.java.
/// </summary>
public sealed class RepositoryAccessTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");

    private static RepositoryAccess Access(IReadOnlyList<RepositoryName> named, IReadOnlyList<RepositoryScope> bound) =>
        new(AdminBindings.Settings(_ => new AllowedRepositories(named)), AdminBindings.Bindings(_ => new BoundRepositories(bound)));

    [Fact]
    public void ReachesARepositoryItsSettingsNameAndTheAdministratorBound()
    {
        var access = Access(new[] { OrderApi }, new[] { new RepositoryScope(Forge.GitHub, "payments/*") });

        Assert.True(access.Allows(Payments, OrderApi));
    }

    [Fact]
    public void RefusesAnotherTeamRepositoryItsSettingsNameButNoAdministratorBound()
    {
        var access = Access(new[] { OrderApi, ClaimsApi }, new[] { new RepositoryScope(Forge.GitHub, "payments/*") });

        Assert.False(access.Allows(Payments, ClaimsApi));
    }

    [Fact]
    public void RefusesABoundRepositoryItsSettingsDoNotName()
    {
        var access = Access([], new[] { new RepositoryScope(Forge.GitHub, "payments/*") });

        Assert.False(access.Allows(Payments, OrderApi));
    }

    [Fact]
    public void RefusesEverythingWhenNothingIsBound()
    {
        var access = new RepositoryAccess(AdminBindings.Settings(_ => new AllowedRepositories(new[] { OrderApi })), AdminBindings.Bindings(_ => BoundRepositories.None()));

        Assert.False(access.Allows(Payments, OrderApi));
    }
}
