using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The team spaces that have a folder under the directory of the team spaces (<see cref="TeamSpaceFolders"/>), listed again at each
/// call. A directory that is there and cannot be listed fails the call: a space must not be taken for a free one.
/// </summary>
internal sealed class FileSystemTeamSpaceFolders(string directory) : ITeamSpaceFoldersGateway
{
    private readonly TeamSpaceFolders folders = new(directory);

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(Directory.Exists(directory) ? folders.Listed() : []);
}
