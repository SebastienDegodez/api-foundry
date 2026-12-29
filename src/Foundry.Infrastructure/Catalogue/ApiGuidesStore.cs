using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The guides of each API, one document per API (<see cref="KeptGuidesDocument"/>), where the instance keeps its state.</summary>
internal sealed class ApiGuidesStore(IApiDocuments documents, Action<string>? skipped = null) : IApiGuidesStoreGateway
{
    /// <summary>The folder of the documents, and their table.</summary>
    internal const string Folder = "guides", Table = "api_guides";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public Task WriteAsync(ApiName api, FolderGuides guides, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(guides);
        return documents.WriteAsync(api, KeptGuidesDocument.TextOf(guides), cancellationToken);
    }

    public async Task<FolderGuides> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        await documents.OfAsync(api, cancellationToken) is { } document ? KeptGuidesDocument.Read(document, skipped) ?? FolderGuides.None : FolderGuides.None;
}
