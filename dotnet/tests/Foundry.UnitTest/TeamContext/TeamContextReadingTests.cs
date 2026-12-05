using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// What a generation reads of a team folder (E1.1, E1.7, E1.12, E1.16, E4.1, E4.2, E4.5): the settings, the AI choice and
/// the skills, each read again on every call. The Java handlers had no unit test of their own: their scenarios arrive
/// with the generation.
/// </summary>
public sealed class TeamContextReadingTests
{
    private static readonly TeamSpaceId Payments = new("payments");

    [Fact]
    public void TheSettingsOfAGenerationAreTheSeedTheExamplesModeTheLanguageTheDictionariesTheMemoryAndTheSwitchedOffAlgorithms()
    {
        var folder = new Folder(
            new TeamConfiguration(new Seed("4211"), new PullRequestLanguage("fr"), ExamplesMode.RequiredOnly),
            [new TeamDictionary(new DictionaryName("cities.yaml"), "city", ["Paris", "Lyon"])],
            [new TeamDictionary(new DictionaryName("learned.yaml"), "iban", ["FR76"])],
            DisabledAlgorithms.Of(["boundary-values"]));

        var settings = new RetrieveGenerationSettingsUseCase(folder).Retrieve(Payments);

        Assert.Equal(new Seed("4211"), settings.Seed);
        Assert.Equal(ExamplesMode.RequiredOnly, settings.Examples);
        Assert.Equal("fr", settings.Language);
        Assert.Equal([new DictionaryValues("cities.yaml", "city", ["Paris", "Lyon"])], settings.Dictionaries);
        Assert.Equal([new DictionaryValues("learned.yaml", "iban", ["FR76"])], settings.Memory);
        Assert.Equal(["boundary-values"], settings.Disabled.Names.Select(name => name.Value));
    }

    [Fact]
    public void ATeamSpaceWithoutMemoryNorSwitchedOffAlgorithmReadsNoneOfThem()
    {
        var folder = new BareFolder(new TeamConfiguration(new Seed("1"), PullRequestLanguage.Configured(null)));

        var settings = new RetrieveGenerationSettingsUseCase(folder).Retrieve(Payments);

        Assert.Equal(["en", "complete"], [settings.Language, settings.Examples.Text]);
        Assert.Empty(settings.Memory);
        Assert.Empty(settings.Disabled.Names);
    }

    [Fact]
    public void AGenerationWithoutSeedIsRefusedButAUseCaseThatDrawsNothingGoesOn()
    {
        var folder = new BareFolder(new TeamConfiguration((Seed?)null, PullRequestLanguage.Configured("en")));
        var useCase = new RetrieveGenerationSettingsUseCase(folder);

        Assert.Throws<SeedMissingException>(() => useCase.Retrieve(Payments));
        Assert.Null(useCase.RetrieveIfSeeded(Payments));
    }

    [Fact]
    public void TheSettingsAreReadWhenTheTeamSpaceHasASeedForAUseCaseThatDrawsNothing()
    {
        var folder = new BareFolder(new TeamConfiguration(new Seed("7"), PullRequestLanguage.Configured("fr")));

        Assert.Equal(new Seed("7"), new RetrieveGenerationSettingsUseCase(folder).RetrieveIfSeeded(Payments)!.Seed);
    }

    [Fact]
    public void TheAiChoiceIsTheProviderTheConfigurationNamesOrNone()
    {
        var choices = new Choices(AiProvider.Named("copilot-cli"));

        Assert.Equal(new AiProvider("copilot-cli"), new RetrieveAiChoiceUseCase(choices).Retrieve(Payments).Provider);
        Assert.Null(new RetrieveAiChoiceUseCase(new Choices(null)).Retrieve(Payments).Provider);
    }

    [Fact]
    public void TheSkillsAreLoadedFromTheFilesAndAMalformedOneIsRefusedNeverFailingTheQuery()
    {
        var place = new SkillPlace(SkillScope.Team, ".foundry/skills/payments-iban-rules/SKILL.md");
        var good = new SkillReading(
            new SkillSource(place, SkillVersion.None()),
            new SkillContent(new SkillHeading("payments-iban-rules", "Payment references"), "Rules"));
        var broken = SkillReading.Unreadable(new SkillSource(new SkillPlace(SkillScope.Team, ".foundry/skills/linked"), SkillVersion.None()));

        var skills = new RetrieveTeamSkillsUseCase(new Files([good, broken])).Retrieve(Payments);

        Assert.Equal(["payments-iban-rules"], skills.Skills.Select(skill => skill.Name.Value));
        Assert.Equal([SkillDefect.FileNotReadable], skills.Refusals.Select(refusal => refusal.Defect));
    }

    [Fact]
    public void AnInstanceThatReadsNoSkillFileLoadsNoSkill()
    {
        var skills = new RetrieveTeamSkillsUseCase(ITeamSkillFilesGateway.None()).Retrieve(Payments);

        Assert.Empty(skills.Skills);
        Assert.Empty(skills.Refusals);
    }

    private sealed class Folder(
        TeamConfiguration configuration,
        TeamDictionary[] dictionaries,
        TeamDictionary[] memory,
        DisabledAlgorithms disabled) : ITeamFolderGateway
    {
        public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => configuration;

        public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => new(dictionaries.Select(dictionary => dictionary.Name));

        public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => dictionaries;

        public IReadOnlyList<TeamDictionary> ReadMemory(TeamSpaceId teamSpaceId) => memory;

        public DisabledAlgorithms DisabledAlgorithms(TeamSpaceId teamSpaceId) => disabled;
    }

    /// <summary>A folder that implements only what Java's <c>TeamFolder</c> requires: memory and switched off algorithms are the defaults.</summary>
    private sealed class BareFolder(TeamConfiguration configuration) : ITeamFolderGateway
    {
        public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => configuration;

        public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => DictionaryNames.None;

        public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => [];
    }

    private sealed class Choices(AiProvider? provider) : ITeamAiChoicesGateway
    {
        public AiProvider? AiProviderOf(TeamSpaceId teamSpaceId) => provider;
    }

    private sealed class Files(SkillReading[] readings) : ITeamSkillFilesGateway
    {
        public IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId) => readings;
    }
}
