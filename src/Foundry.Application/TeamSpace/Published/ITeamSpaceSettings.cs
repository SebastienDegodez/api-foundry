using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's settings (E1.1, E1.7, E1.12, E1.16, E2.8, E4.5, PRD §9): what a team space's
/// generation, its path naming, its AI choice and its switched-off algorithms read, as plain records. Synchronous while the downstream ports it
/// serves are. Implemented by TeamSpaceSettings of Team context.
/// </summary>
public interface ITeamSpaceSettings
{
    /// <summary>Read without blocking.</summary>
    ValueTask<GenerationSettings> GenerationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<GenerationSettings?> GenerationIfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<AiChoice> AiChoiceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<DisabledAlgorithms> DisabledAlgorithmsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The language of the team space's pull requests, <c>fr</c> or <c>en</c>, read without blocking (E1.21).</summary>
    ValueTask<string> PullRequestLanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
