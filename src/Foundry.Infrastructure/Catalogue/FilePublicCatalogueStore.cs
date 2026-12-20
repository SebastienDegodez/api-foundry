using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The « public » view of the catalogue in the folder the replicas share (A5.2): <c>&lt;foundry.decisions.directory&gt;/.catalogue/public.json</c>,
/// replaced whole by each projection, never through a link (<see cref="PublicCatalogueDocument"/>).
/// </summary>
internal sealed class FilePublicCatalogueStore(string directory, Action<string>? skipped = null) : IPublicCatalogueStoreGateway, IKeptPublicCatalogueGateway
{
    private readonly string file = Path.Combine(Path.GetFullPath(directory), ".catalogue", "public.json");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(PublicCatalogueView view, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(view);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        StoreFiles.RefuseLinks(file);
        await StoreFiles.ReplaceAsync(file, Encoding.UTF8.GetBytes(PublicCatalogueDocument.TextOf(view)), cancellationToken);
    }

    public async Task<PublicCatalogueView?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            return null;
        }

        StoreFiles.RefuseLinks(file);
        return PublicCatalogueDocument.Of(await File.ReadAllTextAsync(file, cancellationToken), skipped);
    }
}
