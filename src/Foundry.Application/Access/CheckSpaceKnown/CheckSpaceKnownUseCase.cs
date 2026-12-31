using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="CheckSpaceKnownQuery"/> (A2.2): a team space Foundry does not know answers <see cref="SpaceUnknownException"/>, so that an
/// administrator who mistypes its identifier gives it nothing and does not take it for an empty one. Someone who has no role in it is refused
/// first (<see cref="SpaceMembers.RequireReading"/>), and so does not learn whether it exists; whoever has one is in a space that exists, told
/// without reading the others. An archived space is still consulted: what changes it is refused where it is decided.
/// </summary>
public sealed class CheckSpaceKnownUseCase(IKnownTeamSpaces spaces, ISpaceArchiveJournalGateway archives, IUserAuthorization authorization)
{
    public async Task HandleAsync(CheckSpaceKnownQuery query, CancellationToken cancellationToken)
    {
        SpaceMembers.RequireReading(authorization, query.Space);
        if (!authorization.TeamSpaces().Contains(query.Space)
            && !(await archives.ReadAsync(cancellationToken)).Now().Contain(query.Space)
            && !await spaces.KnowsAsync(query.Space, cancellationToken))
        {
            throw new SpaceUnknownException(query.Space);
        }
    }
}
