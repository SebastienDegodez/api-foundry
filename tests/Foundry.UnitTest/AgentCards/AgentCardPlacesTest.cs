using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Forges;

namespace Foundry.UnitTest.AgentCards;

/// <summary>Where the card of each API is looked for, from the contracts the importers of Microcks read: the folder of the contract, and whether other APIs share it.</summary>
public sealed class AgentCardPlacesTest
{
    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/claims");

    [Fact]
    public async Task The_card_is_beside_the_contract_at_the_root_too()
    {
        var places = await PlacesAsync(Served("claims", "1.0.0", "apis/claims/openapi.yaml"), Served("rates", "1.0.0", "rates.yaml"));

        Assert.Equal(new AgentCardPlace(new RepositoryFolder(Repository, "apis/claims", "main"), new AgentCardName("openapi.yaml", false)), places[ApiIdentity.Of("claims", "1.0.0")]);
        var root = places[ApiIdentity.Of("rates", "1.0.0")];
        Assert.Equal(new AgentCardPlace(new RepositoryFolder(Repository, string.Empty, "main"), new AgentCardName("rates.yaml", false)), root);
        Assert.Equal("agent-card.json", root.Folder.PathOf(new RepositoryFile("agent-card.json", new RepositoryContent(new BlobId("aa"), 1))));
    }

    [Fact]
    public async Task Two_APIs_share_a_folder_two_versions_of_one_do_not()
    {
        var places = await PlacesAsync(
            Served("claims", "1.0.0", "apis/claims.yaml"), Served("orders", "1.0.0", "apis/orders.yaml"),
            Served("rates", "1.0.0", "rates/v1.yaml"), Served("rates", "2.0.0", "rates/v2.yaml"));

        Assert.Equal([true, true, false, false], places.OrderBy(place => place.Key.Name.Value, StringComparer.Ordinal).Select(place => place.Value.Name.FolderShared));
    }

    [Fact]
    public async Task Two_APIs_share_a_folder_whatever_the_branch_each_is_read_on()
    {
        var orders = Served("orders", "1.0.0") with { ContractFiles = [new PublishedContractFile(Repository, "apis/orders.yaml", null)] };

        Assert.All((await PlacesAsync(Served("claims", "1.0.0", "apis/claims.yaml"), orders)).Values, place => Assert.True(place.Name.FolderShared));
    }

    [Fact]
    public async Task An_API_without_contract_on_a_forge_Foundry_reads_has_no_place() =>
        Assert.Empty(await PlacesAsync(
            Served("claims", "1.0.0"),
            new PublishedOwnedApi(ApiIdentity.Of("rates", "1.0.0"), ApiOwner.Common(), [], PublishedApiProtocol.Rest, null, []) { ContractFiles = [new PublishedContractFile(new RepositoryName(Forge.AzureDevOps, "contoso/rates/rates"), "rates.yaml", null)] }));

    [Fact]
    public Task Microcks_out_of_reach_is_told_in_the_words_of_the_catalogue() =>
        Assert.ThrowsAsync<CatalogueMicrocksUnavailableException>(() => new ForgeAgentCardFiles(new Owned(null), Forges).PlacesAsync(TestContext.Current.CancellationToken));

    private static IReadOnlyDictionary<Forge, IRepositoryFilesForge> Forges => new Dictionary<Forge, IRepositoryFilesForge> { [Forge.GitHub] = null! };

    private static Task<IReadOnlyDictionary<ApiIdentity, AgentCardPlace>> PlacesAsync(params PublishedOwnedApi[] served) =>
        new ForgeAgentCardFiles(new Owned(served), Forges).PlacesAsync(TestContext.Current.CancellationToken);

    private static PublishedOwnedApi Served(string api, string version, params string[] files) =>
        new(ApiIdentity.Of(api, version), ApiOwner.Common(), [], PublishedApiProtocol.Rest, null, [Repository]) { ContractFiles = [.. files.Select(file => new PublishedContractFile(Repository, file, "main"))] };

    /// <summary>The APIs Microcks serves; none when it does not answer.</summary>
    private sealed class Owned(IReadOnlyList<PublishedOwnedApi>? served) : IDesignOwnedApis
    {
        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(served ?? throw new MicrocksUnavailableException(new InvalidOperationException("down")));

        public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
