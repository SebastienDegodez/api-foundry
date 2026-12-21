using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The partner companies an administrator declared in the database of the instance's state, SQLite or PostgreSQL (FR-603): one
/// row of <c>partner_companies</c> per company, holding the very JSON line the file mode appends
/// (<see cref="FilePartnerCompanyJournal"/>), never rewritten. The constraints of the table keep one row per company and per
/// issuer: a row they refuse is decided again on what the table holds, the same declaration keeping nothing, another refused;
/// one that only a row that cannot be read keeps out is an error, never a declaration made.
/// </summary>
internal sealed class DatabasePartnerCompanyJournal(IStateDatabase database, Action<string>? skipped = null) : IPartnerCompanyJournalGateway
{
    private const string Insert = "INSERT INTO partner_companies (id, company, issuer, line) VALUES (@id, @company, @issuer, @line) ON CONFLICT DO NOTHING";
    private const string Select = "SELECT line FROM partner_companies ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return PartnerCompanyLines.CompaniesOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false), skipped);
    }

    public async Task RecordAsync(PartnerDeclarationId id, PartnerDeclaration declaration, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(declaration);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var inserted = await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@id", id.Text), ("@company", declaration.Declared.Id.Value), ("@issuer", declaration.Declared.Issuer.Value),
            ("@line", PartnerCompanyLines.LineOf(id, declaration))).ConfigureAwait(false);
        if (inserted == 0
            && PartnerCompanyLines.Admits(await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false), id, declaration, skipped))
        {
            // Stryker disable once String : exception message, read by no behaviour
            throw new InvalidOperationException($"The partner company {declaration.Declared.Id.Value} is not kept: a row that cannot be read holds its slug or its issuer");
        }
    }
}
