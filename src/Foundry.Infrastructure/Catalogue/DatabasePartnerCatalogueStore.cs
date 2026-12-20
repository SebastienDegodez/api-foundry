using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The views of the partner companies in the database of the instance's state, SQLite or PostgreSQL (FR-601): one row of
/// <c>partner_catalogues</c> per company, holding the very JSON document the file mode writes
/// (<see cref="FilePartnerCatalogueStore"/>), replaced whole by each pass.
/// </summary>
internal sealed class DatabasePartnerCatalogueStore(IStateDatabase database, Action<string>? skipped = null) : IPartnerCatalogueStoreGateway
{
    private const string Upsert = "INSERT INTO partner_catalogues (company, document) VALUES (@company, @document) "
        + "ON CONFLICT (company) DO UPDATE SET document = excluded.document";

    private const string Select = "SELECT document FROM partner_catalogues WHERE company = @company";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(PartnerCatalogue catalogue, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Upsert, cancellationToken,
            ("@company", catalogue.Company.Value), ("@document", Encoding.UTF8.GetString(PartnerCatalogueDocuments.DocumentOf(catalogue)))).ConfigureAwait(false);
    }

    public async Task<PartnerCatalogue?> ReadAsync(PartnerCompanyId company, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(company);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var documents = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@company", company.Value)).ConfigureAwait(false);
        return documents.Count == 0 ? null : PartnerCatalogueDocuments.CatalogueOf(Encoding.UTF8.GetBytes(documents[0]), company, skipped);
    }
}
