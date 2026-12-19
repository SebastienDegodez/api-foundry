using Foundry.Application.Shared;
namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="DeclareSubscriptionCommand"/> (FR-303, NFR-03): the subscription joins those of the caller's team
/// space, dated by the clock of the instance, in its <c>.foundry/subscriptions.yaml</c>; declared again, it keeps its first
/// date. Any member declares, for their own team space only.
/// </summary>
public sealed class DeclareSubscriptionUseCase(ITeamSubscriptionFilesGateway files, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DeclareSubscriptionCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(command.TeamSpaceId);
        await files.ChangeAsync(command.TeamSpaceId, subscriptions => subscriptions.Declaring(command.Subject, clock.GetUtcNow()), cancellationToken);
    }
}
