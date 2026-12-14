using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the path patterns of a team space are named from (E2.8, E2.12), read as data: the contracts it reads, the
/// paths its exchanges observed and its dictionaries.
/// The adapter forwards each read and owns no rule: <see cref="TeamRestContracts"/> and <see cref="PathPatternCatalog"/>
/// decide from what is read. The dictionaries throw <see cref="TeamDictionaryNotReadableException"/> when one cannot be read: the
/// callers tolerate it.
/// </summary>
public interface IPathPatternSources
{
    ValueTask<TeamContracts> ContractsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<ObservedPath>> PathsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
