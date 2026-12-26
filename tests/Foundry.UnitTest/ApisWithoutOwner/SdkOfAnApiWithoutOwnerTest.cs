using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.ApisWithoutOwner;

/// <summary>
/// The SDK of an API that lost its owner (EP-007, A4.2): the CI of its repository no longer reads the contract, as no person does, and no
/// new version is imported for it; both come back with an owner.
/// </summary>
public sealed class SdkOfAnApiWithoutOwnerTest
{
    private static readonly SdkTarget Sdk = new(StockApi.Name, ClientLanguage.CSharp);
    private static readonly PipelineRun Run = new("812734", new PipelineTrigger("refs/heads/main", "schedule"));
    private static readonly SdkContractImports Imported = new([]);

    [Fact]
    public async Task The_CI_of_its_repository_is_refused_as_a_person_is()
    {
        var unowned = new Unowned();
        var identities = new SdkRepositoriesOfOwnedApis(new Known(), unowned);
        var contract = new ReadSdkContractUseCase(identities, SignedInUser.MemberOf("checkout"), null!, new Imports(), null!);
        var file = new ReadSdkContractFileUseCase(identities, SignedInUser.MemberOf("checkout"), null!, new Imports(), null!);

        await Assert.ThrowsAsync<SdkContractNotImportedException>(() => contract.HandleAsync(new ReadSdkContractQuery(Sdk, Run), Token));

        unowned.Names.Add(StockApi.Name);
        Assert.Equal(StockApi.Name, (await Assert.ThrowsAsync<SdkContractReservedException>(() => contract.HandleAsync(new ReadSdkContractQuery(Sdk, Run), Token))).Api);
        await Assert.ThrowsAsync<SdkContractReservedException>(() => file.HandleAsync(new ReadSdkContractFileQuery(Sdk, Run, new ContractReference(new RepositoryName(Forge.GitHub, "acme/checkout-api"), new ContractCommit(new string('a', 40)))), Token));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task No_version_of_it_is_in_force_for_its_SDK(bool owned)
    {
        var kept = new KeptCatalogue(InternalCatalogue.Of([new CatalogueEntry(new ServedApi(ApiIdentity.Of(StockApi.Name.Value, "1.4.0"), ApiProtocol.Rest),
            new ApiImport(owned ? ApiOwner.Of([new TeamSpaceId("checkout")]) : ApiOwner.Common(), new ImportDate(null)))], DateTimeOffset.UnixEpoch));

        Assert.Equal(owned ? new ApiVersion("1.4.0") : null, await new ContractsInForce(kept, null!, null).VersionOfAsync(StockApi.Name, Token));
        Assert.Equal(owned ? [] : [StockApi.Name], await new UnownedApis(kept).UnownedAsync(Token));
        Assert.Empty(await new UnownedApis(new KeptCatalogue()).UnownedAsync(Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class Known : ISdkRepositoryIdentitiesGateway
    {
        public Task<SdkRepositoryIdentity?> ServingAsync(SdkTarget target, CancellationToken cancellationToken) => Task.FromResult<SdkRepositoryIdentity?>(new SdkRepositoryIdentity(Run.RepositoryId, "main"));
    }

    private sealed class Imports : ISdkContractImportsGateway
    {
        public Task<SdkContractImports> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Imported);
    }
}
