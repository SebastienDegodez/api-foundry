using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
namespace Foundry.UnitTest.Design;

using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Authorization;

/// <summary>
/// The API ownership rule on an imported API a generation from scenarios names (§11 Isolation): its owner decides before
/// its contract is read.
/// </summary>
public sealed class RetrieveChangeableImportedContractTests
{
    private static readonly ApiIdentity Shop = ApiIdentity.Of("Shop API", "1.0");
    private static readonly RepositoryName ShopRepository = new(Forge.GitHub, "shop/shop-api");

    private readonly FakeMicrocks microcks = new();

    [Fact]
    public async Task AnotherTeamIsRefusedBeforeTheContractIsRead()
    {
        await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(async () => await UseCase().RetrieveAsync(new TeamSpaceId("payments-team"), Shop, TestContext.Current.CancellationToken));
        Assert.Empty(microcks.Read);
    }

    private RetrieveChangeableImportedContractUseCase UseCase() =>
        new(new OwnedApis(microcks, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(new ShopBindings())), new InMemoryContractReader()), microcks, new NoHiddenApis(), Contributor.OfTheTeam);

    private sealed class ShopBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) =>
            new(new RepositoryOwners([new TeamBinding(new TeamSpaceId("shop-team"), new RepositoryScope(Forge.GitHub, "shop/*"))]));
    }

    private sealed class FakeMicrocks : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public List<ApiIdentity> Read { get; } = [];

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

        public static IReadOnlyList<ImportedApi> ImportedApis() => [new ImportedApi(Shop, [ShopRepository], [])];

        public ContractDocument? ContractOf(ApiIdentity api)
        {
            Read.Add(api);
            return new ContractDocument("shop.yaml", "title: Shop API");
        }
    }
}
