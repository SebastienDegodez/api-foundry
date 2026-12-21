using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// How a client is generated again once Kiota locked it (FR-401, FR-405, EP-004-S04): the operations asked with
/// <c>--ops</c>, none for the ones the lock keeps, and whether <c>--update</c> moves to the contract in force.
/// </summary>
public sealed record GenerationRequest(OperationSelection? Selection, bool Update)
{
    /// <summary>
    /// The version of the contract to generate from (Q1): the one the lock fixes, unless there is no lock or
    /// <c>--update</c> asks for the contract in force (none). <c>--ops</c> alone keeps the version of the lock (Q2).
    /// </summary>
    public ApiVersion? VersionFrom(ClientLock? locked, ClientName client) =>
        locked is null || Update ? null : locked.VersionOf(client);

    /// <summary>
    /// The filters of the generation: those of the operations asked, which replace the ones of the lock (Q2), else the
    /// lock's own, passed to Kiota again as they are (Q4), else none, the whole client.
    /// </summary>
    public GenerationFilters FiltersFrom(ClientOperations operations, ClientLock? locked)
    {
        ArgumentNullException.ThrowIfNull(operations);
        return Selection is null ? locked?.Filters ?? GenerationFilters.None : operations.FiltersOf(Selection);
    }
}
