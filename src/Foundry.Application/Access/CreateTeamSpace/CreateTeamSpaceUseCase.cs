using Foundry.Application.Shared;

namespace Foundry.Application.Access;

public sealed class CreateTeamSpaceUseCase(ISpaceJournalGateway journal, IExistingSpaces existing, TimeProvider clock, IUserAuthorization authorization)
{
    public Task HandleAsync(CreateTeamSpaceCommand command, CancellationToken cancellationToken) => Task.FromResult((journal, existing, clock, authorization));
}
