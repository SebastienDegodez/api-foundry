using Foundry.Application.Shared;

namespace Foundry.Application.Access;

public sealed class RenameTeamSpaceUseCase(ISpaceJournalGateway journal, IExistingSpaces existing, TimeProvider clock, IUserAuthorization authorization)
{
    public Task HandleAsync(RenameTeamSpaceCommand command, CancellationToken cancellationToken) => Task.FromResult((journal, existing, clock, authorization));
}
