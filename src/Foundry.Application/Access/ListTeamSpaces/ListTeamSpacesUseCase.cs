using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the team spaces whose roles and rights the person may read, with their names (A2.2): their own; for an administrator of
/// the instance, every one Foundry knows (<see cref="KnownSpaces"/>) and the journal of their creations and names.
/// </summary>
public sealed class ListTeamSpacesUseCase(IKeptSpacesGateway kept, IExistingSpaces existing, IUserAuthorization authorization)
{
    public async Task<TeamSpacesViewModel> HandleAsync(CancellationToken cancellationToken) => authorization.AdministersTheInstance()
        ? TeamSpacesViewModel.OfTheInstance(await KnownSpaces.ReadAsync(kept, existing, authorization, cancellationToken))
        : TeamSpacesViewModel.OfAMember(authorization.TeamSpaces(), await kept.ReadAsync(cancellationToken));
}
