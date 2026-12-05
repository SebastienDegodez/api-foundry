using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// What a generation of this team space needs from its configuration (E1.7, E1.16, PRD §9), from the team space's own
/// folder: its seed, refused with <see cref="SeedMissingException"/> when it has none, its examples mode and its
/// language, the pull request language until the space has one of its own, its dictionaries, its promoted memory files
/// and the algorithms it switched off, read again on every call (E1.1, E4.2, E1.12). The Java
/// <c>RetrieveGenerationSettings</c> query only carried the team space; the configuration is read once per call here,
/// where Java read it twice.
/// </summary>
public sealed class RetrieveGenerationSettingsUseCase(ITeamFolderGateway teamFolder)
{
    public GenerationSettings Retrieve(TeamSpaceId teamSpaceId)
    {
        var configuration = teamFolder.Configuration(teamSpaceId);
        return Settings(teamSpaceId, configuration, configuration.GenerationSeed());
    }

    /// <summary>
    /// The same settings when the team space has a seed, none otherwise: for a use case that goes on without drawing,
    /// such as keeping a masked value to complete (E2.15).
    /// </summary>
    public GenerationSettings? RetrieveIfSeeded(TeamSpaceId teamSpaceId)
    {
        var configuration = teamFolder.Configuration(teamSpaceId);
        return configuration.Seed is { } seed ? Settings(teamSpaceId, configuration, seed) : null;
    }

    private GenerationSettings Settings(TeamSpaceId teamSpaceId, TeamConfiguration configuration, Seed seed) =>
        new(
            seed,
            configuration.Examples,
            configuration.PullRequestLanguage.Code,
            Values(teamFolder.ReadDictionaries(teamSpaceId)),
            Values(teamFolder.ReadMemory(teamSpaceId)),
            teamFolder.DisabledAlgorithms(teamSpaceId));

    private static ValueList<DictionaryValues> Values(IEnumerable<TeamDictionary> files) =>
        new(files.Select(dictionary => new DictionaryValues(dictionary.Name.Value, dictionary.Field, new ValueList<string>(dictionary.Values))));
}
