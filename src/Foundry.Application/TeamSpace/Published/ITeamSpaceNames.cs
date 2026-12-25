using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the names Team context knows (FR-607, §11 Isolation), so that no text written for people outside
/// the company holds one: the team spaces, the services they declare, and the repositories bound to them or named in their settings. Implemented by
/// TeamSpaceNames of Team context.
/// </summary>
public interface ITeamSpaceNames
{
    /// <summary>Those names, read without blocking; none when the folder of the team spaces or a file of one of them cannot be read, which is not the same as no name.</summary>
    ValueTask<KnownTeamNames?> KnownAsync(CancellationToken cancellationToken);
}

/// <summary>The names of the team spaces and of the services they declare, and the repositories bound to one of them by name or named in its settings.</summary>
public sealed record KnownTeamNames(IReadOnlyList<string> Names, IReadOnlyList<RepositoryName> Repositories);
