using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the contract coverage of a team space is measured from (E2.18, E2.10), read as data: the contracts and the
/// paths and dictionaries of its path patterns (<see cref="IPathPatternSources"/>), the mapping lines and the Microcks
/// labels its flows are bound by, its exchanges, its path decisions, its observation window and the query parameters each
/// contract declares as API keys. Synchronous while its callers are: an adapter never blocks on a Task. The adapter
/// forwards each read and owns no rule: <see cref="ContractCoverage"/> decides from what is read.
/// </summary>
public interface IContractCoverageSources : IPathPatternSources
{
    /// <summary>The APIs Microcks imported, each with its labels.</summary>
    IReadOnlyList<ImportedApi> ImportedApis();

    /// <summary>The mapping lines of the team space's <c>.foundry/mappings.yaml</c>.</summary>
    MappedFlows Mappings(TeamSpaceId teamSpaceId);

    /// <summary>The exchanges the team space keeps, in arrival order.</summary>
    IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId);

    /// <summary>The path decisions the team space's journal holds, in the order they were kept.</summary>
    IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId);

    /// <summary>The window the traffic of the team space covers.</summary>
    ObservationWindow Window(TeamSpaceId teamSpaceId);

    /// <summary>The query parameters the contract declares as API keys; they carry a credential.</summary>
    IReadOnlyList<string> QueryKeysOf(ContractDocument document);
}
