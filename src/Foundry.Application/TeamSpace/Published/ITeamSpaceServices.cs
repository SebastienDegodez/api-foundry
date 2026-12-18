namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's declared services (FR-303, Q1, §11 Isolation): the services every team
/// space declares as its own, names only, so that a service seen calling an operation tells which team consumes it.
/// Implemented by TeamSpaceServices of Team context.
/// </summary>
public interface ITeamSpaceServices
{
    /// <summary>Every service declared by a team space, read without blocking; none when no team space declares one.</summary>
    ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken);
}
