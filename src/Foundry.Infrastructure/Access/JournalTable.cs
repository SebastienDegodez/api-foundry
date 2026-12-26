namespace Foundry.Infrastructure.Access;

/// <summary>The table of a journal in the database of the state: how it is read, in the order of its rows, how a row is added, and the lock that holds it (<c>PostgresLockKinds</c>).</summary>
internal sealed record JournalTable(string Select, string Insert, int Lock);
