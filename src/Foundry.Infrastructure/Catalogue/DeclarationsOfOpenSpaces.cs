using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The services and the subscriptions the folders of the team spaces declare, but those of a space archived (A2.2): nobody there is told of
/// a change, nor waited for, until it is restored.
/// </summary>
internal sealed class DeclarationsOfOpenSpaces(ITeamSpaceServices services, ITeamSpaceSubscriptions subscriptions, IArchivedSpaces archives) : ITeamSpaceServices, ITeamSpaceSubscriptions
{
    async ValueTask<IReadOnlyList<DeclaredService>> ITeamSpaceServices.DeclaredAsync(CancellationToken cancellationToken)
    {
        var archived = await archives.ReadAsync(cancellationToken);
        return [.. (await services.DeclaredAsync(cancellationToken)).Where(declared => !archived.Contain(declared.TeamSpace))];
    }

    async ValueTask<IReadOnlyList<DeclaredSubscription>> ITeamSpaceSubscriptions.DeclaredAsync(CancellationToken cancellationToken)
    {
        var archived = await archives.ReadAsync(cancellationToken);
        return [.. (await subscriptions.DeclaredAsync(cancellationToken)).Where(declared => !archived.Contain(declared.TeamSpace))];
    }
}
