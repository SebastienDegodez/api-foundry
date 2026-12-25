using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>Port of <see cref="TeamSpaceNames"/> (FR-607): the names the folders of the team spaces hold.</summary>
public interface ITeamNameFilesGateway
{
    /// <summary>
    /// The name of every team space, whether it declares anything or not, those of the services it declares and the repositories its
    /// settings allow; none when the team spaces cannot be listed or a file that is there does not read, which the adapter tells
    /// the operator. A file without content names nothing.
    /// </summary>
    ValueTask<KnownTeamNames?> ReadAsync(CancellationToken cancellationToken);
}
