using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The decisions about the partner companies in the database of the instance's state, SQLite or PostgreSQL (FR-603): one row of
/// <c>partner_companies</c> per decision, holding the very JSON line the file mode appends
/// (<see cref="FilePartnerCompanyJournal"/>), never rewritten. One decision at a time for the instance: a transaction holds the
/// journal (<see cref="IStateDatabase.HoldAsync"/>), reads it, decides again on what it holds, then appends.
/// </summary>
internal sealed class DatabasePartnerCompanyJournal(IStateDatabase database, Action<string>? skipped = null) : IPartnerCompanyJournalGateway
{
    private const string Insert = "INSERT INTO partner_companies (id, company, issuer, line) VALUES (@id, @company, @issuer, @line)";
    private const string Select = "SELECT line FROM partner_companies ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return PartnerCompanyLines.CompaniesOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false), skipped);
    }

    public async Task RecordAsync(PartnerCompanyDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(decision);
        var change = decision.Change;
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.PartnerCompanies, string.Empty, cancellationToken).ConfigureAwait(false);
        if (!PartnerCompanyLines.Admits(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false), decision, skipped))
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken,
            ("@id", decision.By.Id.Text), ("@company", change.Id.Value), ("@issuer", (change.To ?? change.Known).Issuer.Value),
            ("@line", PartnerCompanyLines.LineOf(decision))).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
