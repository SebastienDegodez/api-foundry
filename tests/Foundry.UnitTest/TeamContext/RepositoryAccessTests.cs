using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// A team space reaches a repository only when its settings name it and an administrator bound it to the team space (E1.5,
/// E5.6, §11 Isolation).
/// </summary>
public sealed class RepositoryAccessTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");

    [Fact]
    public void A_repository_named_and_bound_is_reached()
    {
        var reads = Reads([OrderApi], [new RepositoryScope(Forge.GitHub, "payments/order-api")]);

        Assert.True(Reaches(reads, OrderApi));
    }

    [Fact]
    public void A_repository_named_but_not_bound_is_refused()
    {
        var reads = Reads([OrderApi], []);

        Assert.False(Reaches(reads, OrderApi));
    }

    [Fact]
    public void A_repository_bound_but_not_named_is_refused()
    {
        var reads = Reads([], [new RepositoryScope(Forge.GitHub, "claims/claims-api")]);

        Assert.False(Reaches(reads, ClaimsApi));
    }

    private static bool Reaches(TeamRepositoryReads reads, RepositoryName repository) =>
        RepositoryReach.Allows(reads.SettingsOf(Payments), () => reads.BoundTo(Payments), repository);

    private static TeamRepositoryReads Reads(IReadOnlyList<RepositoryName> named, IReadOnlyList<RepositoryScope> bound) =>
        new TeamRepositoryReads(AdminBindings.Settings(_ => new AllowedRepositories(named)), AdminBindings.Bindings(_ => new BoundRepositories(bound)));
}
