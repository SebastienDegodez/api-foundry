using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>The lines of the journal of the trusted pipelines in the database of the state (EP-007): the table <c>trusted_pipeline_decisions</c>.</summary>
internal sealed class DatabasePipelineTrustLines(IStateDatabase database) : DatabaseJournalLines(database, new JournalTable(
    "SELECT line FROM trusted_pipeline_decisions ORDER BY position", "INSERT INTO trusted_pipeline_decisions (id, line) VALUES (@id, @line)", PostgresLockKinds.TrustedPipelines)), IPipelineTrustLines;
