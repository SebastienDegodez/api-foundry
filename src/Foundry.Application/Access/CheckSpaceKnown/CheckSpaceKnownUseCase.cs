using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Stub.</summary>
public sealed class CheckSpaceKnownUseCase(IKnownTeamSpaces spaces, IUserAuthorization authorization)
{
    public Task HandleAsync(CheckSpaceKnownQuery query, CancellationToken cancellationToken)
    {
        _ = (spaces, authorization, query);
        return Task.CompletedTask;
    }
}
