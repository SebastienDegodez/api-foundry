using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Query of the open host service: the dictionaries of this team space, whether or not it set a seed, for the naming of
/// path parameters (E2.8), from its own folder in file-name order, read again on every call (E1.1); refused with
/// <c>DictionaryNotReadable</c> when one cannot be read.
/// </summary>
public sealed class RetrieveTeamDictionariesUseCase(ITeamFolderGateway teamFolder)
{
    public IReadOnlyList<DictionaryValues> Retrieve(TeamSpaceId teamSpaceId) =>
        [.. teamFolder.ReadDictionaries(teamSpaceId)
            .Select(dictionary => new DictionaryValues(dictionary.Name.Value, dictionary.Field, [.. dictionary.Values]))];
}
