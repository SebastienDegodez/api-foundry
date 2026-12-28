using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Microcks;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.MicrocksAsThePerson;

/// <summary>
/// The owner of an API read in Microcks as the person who asks (PRD-access A1.5, §11 Isolation): told from every version Microcks holds, the
/// person seeing only theirs. claims imported Claims 1.0, payments took the name over with Claims 2.0, which Claire may not read.
/// </summary>
public sealed class OwnerOfAPartlySeenApiTest
{
    private static readonly RepositoryName OfClaims = new(Forge.GitHub, "acme/claims");
    private static readonly RepositoryName OfPayments = new(Forge.GitHub, "acme/payments");
    private static readonly ImportedApi First = new(ApiIdentity.Of("Claims", "1.0"), [OfClaims], []);
    private static readonly ImportedApi Second = new(ApiIdentity.Of("Claims", "2.0"), [OfPayments], []);

    private readonly OwnedApis apis = new(
        new ContractsWithoutDeleted(new Holding(First, Second), new Holding(First), new NothingDeleted()), new Teams(), new InMemoryContractReader());

    [Fact]
    public async Task Claire_is_shown_the_version_she_may_read_with_its_real_owner()
    {
        var shown = Assert.Single(await apis.ServedAsync(TestContext.Current.CancellationToken));

        Assert.Equal((First.Api, ApiOwner.Of([new TeamSpaceId("payments")])), (shown.Api, shown.Owner));
    }

    [Fact]
    public async Task A_team_does_not_become_the_owner_because_the_person_sees_less() =>
        Assert.Equal(ApiOwner.Of([new TeamSpaceId("payments")]), await apis.OfImportedAsync(First.Api, TestContext.Current.CancellationToken));

    private sealed class Holding(params ImportedApi[] apis) : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ContractDocument?>(null);

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) => ServedApisAsync(cancellationToken);

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<ImportedApi>>(apis);
    }

    private sealed class Teams : ITeamHoldings
    {
        public async ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
            (await OwnersOfAsync([repository], cancellationToken))[repository];

        public ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyDictionary<RepositoryName, ApiOwner>>(repositories.Distinct().ToDictionary(
                repository => repository, repository => ApiOwner.Of([new TeamSpaceId(repository == OfClaims ? "claims" : "payments")])));

        public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(AssignedApis.None);
    }

    private sealed class NothingDeleted : IDeletedApis
    {
        public Task<IReadOnlySet<ApiName>> DeletedAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlySet<ApiName>>(new HashSet<ApiName>());
    }
}
