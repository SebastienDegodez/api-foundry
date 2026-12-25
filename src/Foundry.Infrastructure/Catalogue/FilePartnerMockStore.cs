using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The mocks of the partner companies kept as files in the directory shared by the replicas (FR-604), beside their views:
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/partner-mocks/&lt;company&gt;.json</c>, one document per company
/// (<see cref="PartnerMockDocuments"/>), replaced whole; never through a link.
/// </summary>
internal sealed class FilePartnerMockStore(string directory, Action<string>? skipped = null) : IPartnerMockStoreGateway
{
    private readonly string folder = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, "partner-mocks");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(PartnerCompanyId company, PartnerMocks mocks, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(company);
        ArgumentNullException.ThrowIfNull(mocks);
        Directory.CreateDirectory(folder);
        var file = FileOf(company);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await StoreFiles.ReplaceAsync(file, PartnerMockDocuments.DocumentOf(company, mocks), cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(company);
        var file = FileOf(company);
        if (!File.Exists(file))
        {
            return null;
        }

        StoreFiles.RefuseLinks(file);
        return PartnerMockDocuments.MocksOf(await File.ReadAllBytesAsync(file, cancellationToken), company, skipped);
    }

    /// <summary>The file of the mocks of this company: the text of its partnership names it, which holds neither a separator nor a dot.</summary>
    private string FileOf(PartnerCompanyId company) => Path.Combine(folder, company.Text + ".json");
}
