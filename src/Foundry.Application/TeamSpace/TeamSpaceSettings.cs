using Foundry.Application.TeamSpace;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceSettings"/>: a team space's generation settings, dictionaries and AI choice,
/// read again on every call from its own folder (E1.1, E1.7, E1.16, E2.8, E4.5). No entry point: the downstream adapters
/// of Test design, Proposal and Traffic call it through the interface, and the Cli builds it for its generation pipeline.
/// </summary>
public sealed class TeamSpaceSettings(ITeamFolderGateway teamFolder, ITeamAiChoicesGateway choices) : ITeamSpaceSettings
{
    public GenerationSettings Generation(TeamSpaceId teamSpaceId)
    {
        var configuration = teamFolder.Configuration(teamSpaceId);
        return Settings(teamSpaceId, configuration, configuration.GenerationSeed());
    }

    public GenerationSettings? GenerationIfSeeded(TeamSpaceId teamSpaceId)
    {
        var configuration = teamFolder.Configuration(teamSpaceId);
        return configuration.Seed is { } seed ? Settings(teamSpaceId, configuration, seed) : null;
    }

    public IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId) =>
        [.. teamFolder.ReadDictionaries(teamSpaceId)
            .Select(dictionary => new DictionaryValues(dictionary.Name.Value, dictionary.Field, [.. dictionary.Values]))];

    public AiChoice AiChoiceOf(TeamSpaceId teamSpaceId) => new(choices.AiProviderOf(teamSpaceId));

    public DisabledAlgorithms DisabledAlgorithmsOf(TeamSpaceId teamSpaceId) => teamFolder.DisabledAlgorithms(teamSpaceId);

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
