using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's memory (E4.2): the memory files of a team space's <c>.foundry/memory/</c> and
/// the entries of its memory journal, as plain records, for the pull request that promotes a learned value. Implemented by
/// TeamSpaceMemory of Team context.
/// </summary>
public interface ITeamSpaceMemory
{
    /// <summary>The memory files, in name order, read without blocking.</summary>
    ValueTask<IReadOnlyList<DictionaryValues>> FilesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The entries of the memory journal, in journal order, read without blocking.</summary>
    ValueTask<IReadOnlyList<RememberedValue>> RememberedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
