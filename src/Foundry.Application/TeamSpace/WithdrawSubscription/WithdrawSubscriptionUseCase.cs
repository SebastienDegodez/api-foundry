namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="WithdrawSubscriptionCommand"/> (FR-303): the subscription of that subject leaves the caller's team
/// space; a subject not subscribed changes nothing.
/// </summary>
public sealed class WithdrawSubscriptionUseCase(ITeamSubscriptionFilesGateway files)
{
    public async Task HandleAsync(WithdrawSubscriptionCommand command, CancellationToken cancellationToken) =>
        await files.ChangeAsync(command.TeamSpaceId, subscriptions => subscriptions.Withdrawing(command.Subject), cancellationToken);
}
