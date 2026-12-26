using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.ApisWithoutOwner;

/// <summary>
/// One owner per API name, that of the version the catalogue lists (API ownership rule, A4.2): Test design answers it for every version
/// Microcks holds, whatever its protocol, and for a version it does not hold yet, so that a new number opens nothing.
/// </summary>
public sealed class OneOwnerPerApiNameTest
{
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly TeamSpaceId Payments = new("paiements");
    private static readonly RepositoryName Attached = new(Forge.GitHub, "acme/checkout-api");
    private static readonly DateTimeOffset Imported = new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

    private readonly Microcks microcks = new();
    private readonly InMemoryContractReader contracts = new();

    [Theory]
    [InlineData("1.4.0", "1.3.0", false)]
    [InlineData("1.3.0", "1.4.0", true)]
    public async Task Every_version_has_the_owner_of_the_most_recent_one(string uploaded, string attached, bool owned)
    {
        Hold(uploaded);
        Hold(attached, Attached);
        var expected = owned ? ApiOwner.Of([Checkout]) : ApiOwner.Common();

        Assert.Equal([expected, expected], (await Owned().ImportedAsync(Token)).Select(api => api.Owner));
        Assert.Equal(expected, CatalogueOwner(await Owned().ServedAsync(Token)));
        foreach (var version in new[] { uploaded, attached })
        {
            Assert.Equal(expected, await Owned().OfImportedAsync(Stock(version), Token));
        }
    }

    [Fact]
    public async Task The_most_recent_version_tells_the_owner_whatever_its_protocol()
    {
        Hold("1.3.0", Attached);
        Hold("1.4.0", protocol: ImportedApiProtocol.Events);

        Assert.Equal([Stock("1.3.0")], (await Owned().ImportedAsync(Token)).Select(api => api.Api));
        Assert.Equal(ApiOwner.Common(), await Owned().OfImportedAsync(Stock("1.3.0"), Token));
    }

    [Fact]
    public async Task Without_numbers_to_compare_the_last_import_tells_the_owner()
    {
        Hold("printemps", Attached, Imported.AddDays(1));
        Hold("automne", importedAt: Imported);

        Assert.Equal(ApiOwner.Of([Checkout]), await Owned().OfImportedAsync(Stock("automne"), Token));
    }

    [Fact]
    public async Task A_version_Microcks_does_not_hold_yet_is_no_way_round_the_owner_of_its_API()
    {
        Hold("1.4.0");

        await Assert.ThrowsAsync<ApiWithoutOwnerException>(() => BringAsync(Checkout, "api-stock 1.4.1"));

        Hold("1.4.0", Attached);
        await BringAsync(Checkout, "api-stock 1.4.1");
        await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(() => BringAsync(Payments, "api-stock 1.4.1"));
    }

    [Fact]
    public async Task An_API_of_a_new_name_is_still_brought_by_any_team()
    {
        Hold("1.4.0");

        Assert.Null(await Record.ExceptionAsync(() => BringAsync(Checkout, "api-stocks 1.4.0")));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ApiIdentity Stock(string version) => ApiIdentity.Of("api-stock", version);

    /// <summary>The owner the catalogue shows on the one card of the name.</summary>
    private static ApiOwner CatalogueOwner(IReadOnlyList<OwnedApi> served) => Assert.Single(CatalogueEntries.MostRecentOf(served.Select(api =>
        new CatalogueEntry(new ServedApi(api.Api, ApiProtocol.Rest), new ApiImport(api.Owner, new ImportDate(api.ImportedAt)))))).Import.Owner;

    private OwnedApis Owned() => new(microcks, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(new Bindings())), contracts);

    private async Task BringAsync(TeamSpaceId team, string nameAndVersion)
    {
        contracts.Prepare("stock.yaml", ContractMother.RestContract(nameAndVersion, [new Foundry.Domain.SharedKernel.OperationKey("GET /stock")]));
        await Owned().RequireChangeOfAsync(team, new ContractDocument("stock.yaml", "openapi: 3.0.3"), Token);
    }

    private void Hold(string version, RepositoryName? repository = null, DateTimeOffset? importedAt = null, ImportedApiProtocol protocol = ImportedApiProtocol.Rest) =>
        microcks.Served[Stock(version)] = new ImportedApi(Stock(version), repository is null ? [] : [repository], []) { ImportedAt = importedAt ?? Imported, Protocol = protocol };

    private sealed class Bindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => new(new RepositoryOwners([new TeamBinding(Checkout, new RepositoryScope(Forge.GitHub, Attached.Value))]));
    }

    private sealed class Microcks : IMicrocksContractsGateway
    {
        public Dictionary<ApiIdentity, ImportedApi> Served { get; } = [];

        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) => new([.. Served.Values.Where(api => api.Protocol == ImportedApiProtocol.Rest)]);

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) => new([.. Served.Values]);
    }
}
