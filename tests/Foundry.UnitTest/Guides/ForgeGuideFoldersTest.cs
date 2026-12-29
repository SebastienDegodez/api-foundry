using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Forges;

namespace Foundry.UnitTest.Guides;

/// <summary>The folders of the guides of an API: beside each contract it is imported from, on a forge Foundry reads.</summary>
public sealed class ForgeGuideFoldersTest
{
    private static readonly RepositoryName Contracts = new(Forge.GitHub, "acme/apis");
    private static readonly RepositoryName Unread = new(Forge.AzureDevOps, "acme/shop/apis");

    [Fact]
    public async Task An_API_imported_from_several_files_has_a_folder_beside_each_in_their_order()
    {
        var ledger = ApiIdentity.Of("acme-ledger", "2.0.0");
        var folders = new ForgeGuideFolders(
            new Imported(ledger, [new(Unread, "apis/openapi.yaml", null), new(Contracts, "apis/ledger/openapi.yaml", "main"), new(Contracts, "openapi.yaml", null)]),
            new Dictionary<Forge, IRepositoryFilesForge> { [Forge.GitHub] = null! });

        var known = await folders.FoldersAsync(TestContext.Current.CancellationToken);

        Assert.Equal([new RepositoryFolder(Contracts, "apis/ledger/guides", "main"), new RepositoryFolder(Contracts, "guides", null)], known[ledger]);
        Assert.Empty(known[ApiIdentity.Of("acme-rates", "1.0.0")]);
    }

    private sealed class Imported(ApiIdentity api, IReadOnlyList<PublishedContractFile> files) : IDesignOwnedApis
    {
        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<PublishedOwnedApi>>(
            [new PublishedOwnedApi(api, ApiOwner.Of([new TeamSpaceId("payments-team")]), [], default, null, [Contracts]) { ContractFiles = files }]);

        public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
