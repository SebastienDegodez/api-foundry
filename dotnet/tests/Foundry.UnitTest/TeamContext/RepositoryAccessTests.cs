using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// A team space reaches a repository only when its settings name it and an administrator bound it to the team space
/// (E1.5, E5.6, §11 Isolation). Port of the Java RepositoryAccessTest.
/// </summary>
public sealed class RepositoryAccessTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");

    private static RepositoryAccess Access(IEnumerable<RepositoryName> named, BoundRepositories bound) =>
        new(new Named(new AllowedRepositories(named)), new Bound(bound));

    private static BoundRepositories PaymentsBound() => new([new RepositoryScope(Forge.GitHub, "payments/*")]);

    [Fact]
    public void Reaches_a_repository_its_settings_name_and_the_administrator_bound() =>
        Assert.True(Access([OrderApi], PaymentsBound()).Allows(Payments, OrderApi));

    [Fact]
    public void Refuses_another_team_repository_its_settings_name_but_no_administrator_bound() =>
        Assert.False(Access([OrderApi, ClaimsApi], PaymentsBound()).Allows(Payments, ClaimsApi));

    [Fact]
    public void Refuses_a_bound_repository_its_settings_do_not_name() =>
        Assert.False(Access([], PaymentsBound()).Allows(Payments, OrderApi));

    [Fact]
    public void Refuses_everything_when_nothing_is_bound() =>
        Assert.False(Access([OrderApi], BoundRepositories.None()).Allows(Payments, OrderApi));

    private sealed class Named(AllowedRepositories repositories) : ITeamRepositoriesGateway
    {
        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => repositories;
    }

    private sealed class Bound(BoundRepositories repositories) : ITeamBindings
    {
        public BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId) => repositories;
    }
}
