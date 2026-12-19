using Foundry.Application.Shared;
namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="WithdrawSubscriptionCommand"/> (FR-303): the subscription of that subject leaves the caller's team
/// space; a subject not subscribed changes nothing.
/// </summary>
public sealed class WithdrawSubscriptionUseCase(ITeamSubscriptionFilesGateway files, IUserAuthorization authorization)
{
    public async Task HandleAsync(WithdrawSubscriptionCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(command.TeamSpaceId);
        await files.ChangeAsync(command.TeamSpaceId, subscriptions => subscriptions.Withdrawing(command.Subject), cancellationToken);
    }
}
