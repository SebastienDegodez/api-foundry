using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: which AI provider a team space chose in its <c>.foundry/config.yaml</c> (key <c>ai</c>, E4.5); none when it
/// allows no AI.
/// </summary>
public interface ITeamAiChoicesGateway
{
    /// <summary>The provider, read without blocking.</summary>
    ValueTask<AiProvider?> AiProviderOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>No AI choice anywhere: an instance that allows no AI.</summary>
    static ITeamAiChoicesGateway None() => new NoAiChoice();

    private sealed class NoAiChoice : ITeamAiChoicesGateway
    {
        public ValueTask<AiProvider?> AiProviderOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult<AiProvider?>(null);
    }
}
