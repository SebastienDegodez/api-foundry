using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The mocks of the partner companies in the database of the instance's state, SQLite or PostgreSQL (FR-604): one row of
/// <c>partner_mocks</c> per company, holding the very JSON document the file mode writes (<see cref="FilePartnerMockStore"/>),
/// replaced whole by each pass.
/// </summary>
internal sealed class DatabasePartnerMockStore(IStateDatabase database, Action<string>? skipped = null) : IPartnerMockStoreGateway
{
    private const string Upsert = "INSERT INTO partner_mocks (company, document) VALUES (@company, @document) "
        + "ON CONFLICT (company) DO UPDATE SET document = excluded.document";

    private const string Select = "SELECT document FROM partner_mocks WHERE company = @company";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(PartnerCompanyId company, PartnerMocks mocks, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(company);
        ArgumentNullException.ThrowIfNull(mocks);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Upsert, cancellationToken,
            ("@company", company.Text), ("@document", Encoding.UTF8.GetString(PartnerMockDocuments.DocumentOf(company, mocks)))).ConfigureAwait(false);
    }

    public async Task<PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(company);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var documents = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@company", company.Text)).ConfigureAwait(false);
        return documents.Count == 0 ? null : PartnerMockDocuments.MocksOf(Encoding.UTF8.GetBytes(documents[0]), company, skipped);
    }
}
