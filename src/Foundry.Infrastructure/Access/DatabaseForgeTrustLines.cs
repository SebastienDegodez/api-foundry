using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>The lines of the journal of the trusted forges in the database of the state (EP-007): the table <c>trusted_forge_decisions</c>.</summary>
internal sealed class DatabaseForgeTrustLines(IStateDatabase database) : DatabaseJournalLines(database, new JournalTable(
    "SELECT line FROM trusted_forge_decisions ORDER BY position", "INSERT INTO trusted_forge_decisions (id, line) VALUES (@id, @line)", PostgresLockKinds.TrustedForges)), IForgeTrustLines;
