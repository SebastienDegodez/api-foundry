using Foundry.UnitTest.TeamSpace;
using Foundry.Application.TeamSpace;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// What a generation reads of a team folder (E1.1, E1.7, E1.12, E1.16, E4.1, E4.2, E4.5): the settings, the AI choice and
/// the skills, each read again on every call. Their scenarios arrive with the generation.
/// </summary>
public sealed class TeamContextReadingTests
{
    private static readonly TeamSpaceId Payments = new("payments");

    [Fact]
    public void TheAiChoiceIsTheProviderTheConfigurationNamesOrNone()
    {
        var choices = new Choices(AiProvider.Named("copilot-cli"));

        Assert.Equal(new AiProvider("copilot-cli"), new TeamSpaceSettings(new InMemoryTeamFolder(), choices).AiChoiceOf(Payments).Provider);
        Assert.Null(new TeamSpaceSettings(new InMemoryTeamFolder(), new Choices(null)).AiChoiceOf(Payments).Provider);
    }

    private sealed class Folder(
        TeamConfiguration configuration,
        TeamDictionary[] dictionaries,
        TeamDictionary[] memory,
        DisabledAlgorithms disabled) : ITeamFolderGateway
    {
        public ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Configuration(teamSpaceId));

        public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => configuration;

        public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Dictionaries(teamSpaceId));

        public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => new(dictionaries.Select(dictionary => dictionary.Name));

        public ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionaries(teamSpaceId));

        public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => dictionaries;

        public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadMemory(teamSpaceId));

        public IReadOnlyList<TeamDictionary> ReadMemory(TeamSpaceId teamSpaceId) => memory;

        public ValueTask<global::Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(DisabledAlgorithms(teamSpaceId));

        public DisabledAlgorithms DisabledAlgorithms(TeamSpaceId teamSpaceId) => disabled;
    }

    /// <summary>A folder that implements only the required members: memory and switched off algorithms are the defaults.</summary>
    private sealed class BareFolder(TeamConfiguration configuration) : ITeamFolderGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(global::Foundry.Domain.SharedKernel.DisabledAlgorithms.None());

        public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<TeamDictionary>>([]);

        public ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Configuration(teamSpaceId));

        public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => configuration;

        public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Dictionaries(teamSpaceId));

        public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => DictionaryNames.None;

        public ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionaries(teamSpaceId));

        public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => [];
    }

    private sealed class Choices(AiProvider? provider) : ITeamAiChoicesGateway
    {
        public ValueTask<AiProvider?> AiProviderOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(AiProviderOf(teamSpaceId));

        public AiProvider? AiProviderOf(TeamSpaceId teamSpaceId) => provider;
    }

    private sealed class Files(SkillReading[] readings) : ITeamSkillFilesGateway
    {
        public ValueTask<IReadOnlyList<SkillReading>> SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(SkillsOf(teamSpaceId));

        public IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId) => readings;
    }
}
