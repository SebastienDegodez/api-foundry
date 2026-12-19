using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The value resolution of PRD §9 a team space replaces the values its senders masked with (E2.15), as a generation builds
/// it: the contract, the team's dictionaries and promoted memory, <c>generators.format v1</c> drawing from its seed; none
/// when the team space has no seed. Reads only.
/// </summary>
internal static class MaskedValueResolutions
{
    internal static async ValueTask<ValueResolution?> OfAsync(IGenerationSettings generationSettings, IDrawSource draws, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await generationSettings.IfSeededAsync(teamSpaceId, cancellationToken) is { } settings
            ? ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(TeamDictionaryDrafts.Dictionaries(settings, draws))
                .With(TeamDictionaryDrafts.Memory(settings, draws))
            : null;
}
