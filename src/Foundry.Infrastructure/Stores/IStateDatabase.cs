using System.Data.Common;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// A database of the instance's state, SQLite (one replica writes) or PostgreSQL (every replica shares it), as the stores
/// that read and write the same rows in both see it (PRD of the portal §12, #617, #618): a connection, the lock a
/// transaction takes before it reads what it then writes, and the bytes of a text column, the only parts of SQL the two
/// dialects write differently.
/// </summary>
internal interface IStateDatabase
{
    /// <summary>A connection open on the database: the token stops the wait.</summary>
    Task<DbConnection> OpenConnectionAsync(CancellationToken token);

    /// <summary>
    /// A connection open on the database, for a caller that cannot wait asynchronously (the key ring of the browser session
    /// reads and writes its keys synchronously). The version of the schema was read at start.
    /// </summary>
    DbConnection OpenConnection();

    /// <summary>
    /// Holds, until the transaction ends, the rows of that kind of that team space (<see cref="PostgresLockKinds"/>): a
    /// reading that decides a writing in the same transaction never sees a row another replica is changing meanwhile.
    /// </summary>
    Task HoldAsync(DbTransaction transaction, int lockKind, string teamSpace, CancellationToken token);

    /// <summary>The SQL expression of the bytes of that text column, in UTF-8.</summary>
    string BytesOf(string column);
}
