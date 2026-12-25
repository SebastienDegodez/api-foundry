using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The port <see cref="IStateSpaces"/> in <c>file</c> mode: the folders of <c>foundry.decisions.directory</c>, one per team space.
/// The folders Foundry keeps for itself there start with a dot, which names no team space.
/// </summary>
internal sealed class FileStateSpaces(string directory) : IStateSpaces
{
    public Task<IReadOnlyList<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<TeamSpaceId>>(Directory.Exists(directory)
            ? [.. new DirectoryInfo(directory).EnumerateDirectories().Select(folder => folder.Name).Where(TeamSpaceId.IsTeamSpace).Select(name => new TeamSpaceId(name))]
            : []);
    }
}
