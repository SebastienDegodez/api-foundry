namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The kinds of rows a transaction of the PostgreSQL database locks per team space (<see cref="PostgresStateDatabase.LockAsync"/>,
/// design D4 of #618), and the pass of the projection a replica locks for the instance (design D5): the first key of the
/// advisory lock, one per table whose rows a transaction reads then rewrites. Kept in one place so that no two kinds share a
/// key.
/// </summary>
internal static class PostgresLockKinds
{
    /// <summary>The proposals of a team space (<c>proposals</c>).</summary>
    internal const int Proposals = 1;

    /// <summary>The contracts proposed from the traffic of a team space (<c>proposed_contracts</c>).</summary>
    internal const int ProposedContracts = 2;

    /// <summary>The last audits of a team space (<c>contract_audits</c>).</summary>
    internal const int ContractAudits = 3;

    /// <summary>The divergence decisions of a team space (<c>divergence_decisions</c>).</summary>
    internal const int DivergenceDecisions = 4;

    /// <summary>The pass of the catalogue projection of the instance, held for the whole pass by one replica (design D5).</summary>
    internal const int CatalogueProjection = 5;
}
