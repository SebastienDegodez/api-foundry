using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's settings (E1.1, E1.7, E1.12, E1.16, E2.8, E4.5, PRD §9): what a team space's
/// generation, its path naming, its AI choice and its switched-off algorithms read, as plain records. Synchronous while the downstream ports it
/// serves are. Implemented by TeamSpaceSettings of Team context.
/// </summary>
public interface ITeamSpaceSettings
{
    /// <summary>What a generation of the team space needs from its configuration (E1.7, E1.16).</summary>
    GenerationSettings Generation(TeamSpaceId teamSpaceId);

    /// <summary>The same settings when the team space has a seed, none otherwise (E2.15).</summary>
    GenerationSettings? GenerationIfSeeded(TeamSpaceId teamSpaceId);

    /// <summary>The dictionaries of the team space, in file-name order (E1.1, E2.8).</summary>
    IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId);

    /// <summary>The AI provider the team space chose, none when it allows no AI (E4.5).</summary>
    AiChoice AiChoiceOf(TeamSpaceId teamSpaceId);

    /// <summary>The algorithms the team space switched off in its <c>config.yaml</c> (E1.12, §11 Isolation).</summary>
    DisabledAlgorithms DisabledAlgorithmsOf(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Generation"/>.</summary>
    ValueTask<GenerationSettings> GenerationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="GenerationIfSeeded"/>.</summary>
    ValueTask<GenerationSettings?> GenerationIfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Dictionaries"/>.</summary>
    ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="AiChoiceOf"/>.</summary>
    ValueTask<AiChoice> AiChoiceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="DisabledAlgorithmsOf"/>.</summary>
    ValueTask<DisabledAlgorithms> DisabledAlgorithmsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
