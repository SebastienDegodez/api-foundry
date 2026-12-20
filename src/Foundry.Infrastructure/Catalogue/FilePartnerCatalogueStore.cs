using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The views of the partner companies kept as files in the directory shared by the replicas (FR-601), beside the internal
/// view: <c>&lt;foundry.decisions.directory&gt;/.catalogue/partners/&lt;company&gt;.json</c>, one document per company
/// (<see cref="PartnerCatalogueDocuments"/>), written beside then moved in place, so that a reader sees the former or the next
/// document whole; never through a link.
/// </summary>
internal sealed class FilePartnerCatalogueStore(string directory, Action<string>? skipped = null) : IPartnerCatalogueStoreGateway
{
    private readonly string folder = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, "partners");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(PartnerCatalogue catalogue, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        Directory.CreateDirectory(folder);
        var file = FileOf(catalogue.Company);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await StoreFiles.ReplaceAsync(file, PartnerCatalogueDocuments.DocumentOf(catalogue), cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<PartnerCatalogue?> ReadAsync(PartnerCompanyId company, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(company);
        var file = FileOf(company);
        if (!File.Exists(file))
        {
            return null;
        }

        StoreFiles.RefuseLinks(file);
        return PartnerCatalogueDocuments.CatalogueOf(await File.ReadAllBytesAsync(file, cancellationToken), company, skipped);
    }

    /// <summary>The file of the view of this company: its slug names it, which holds neither a separator nor a dot.</summary>
    private string FileOf(PartnerCompanyId company) => Path.Combine(folder, company.Value + ".json");
}
