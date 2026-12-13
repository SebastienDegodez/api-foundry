using Foundry.UnitTest.TeamSpace;
using Foundry.Application.TeamSpace;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The one wiring of <see cref="GenerateExamplesUseCase"/> on an instance with AI engines (E4.5): the team folder, the
/// contract reader and the proposals of the scenario, the built-in catalogue and seeded draws; every AI collaborator a
/// scenario does not give is the null one of production (no team skill, no written output, no log).
/// </summary>
internal sealed class GenerateExamplesBuilder(ITeamFolderGateway teamFolder, IContractReaderGateway contractReader, IUnitOfWork proposals)
{
    private IApiExamplesWriterGateway writer = new EmptyApiExamplesWriter();
    private IAiChoices? aiChoices;
    private IAiEngineGateway engine = new NoAiEngine();
    private IAiUsageJournalGateway journal = new NoAiUsage();
    private ITeamSkills teamSkills = new TeamSkillFiles(new TeamSpaceSkills(ITeamSkillFilesGateway.None()));
    private IAiOutputsGateway outputs = IAiOutputsGateway.None();
    private IGapFillingLog log = new NoGapFillingLog();

    internal GenerateExamplesBuilder WritingWith(IApiExamplesWriterGateway written)
    {
        writer = written;
        return this;
    }

    /// <summary>The team spaces choose their provider among the engines enabled for them, each call journaled.</summary>
    internal GenerateExamplesBuilder WithAi(ITeamAiChoicesGateway choices, IAiEngineGateway enabled, IAiUsageJournalGateway usage) =>
        WithAi(new TeamAiChoices(new TeamSpaceSettings(new InMemoryTeamFolder(), choices)), enabled, usage);

    internal GenerateExamplesBuilder WithAi(IAiChoices choice, IAiEngineGateway enabled, IAiUsageJournalGateway usage)
    {
        aiChoices = choice;
        engine = enabled;
        journal = usage;
        return this;
    }

    internal GenerateExamplesBuilder WithSkills(ITeamSkillFilesGateway skills)
    {
        teamSkills = new TeamSkillFiles(new TeamSpaceSkills(skills));
        return this;
    }

    internal GenerateExamplesBuilder WithOutputs(IAiOutputsGateway written)
    {
        outputs = written;
        return this;
    }

    internal GenerateExamplesBuilder LoggingTo(IGapFillingLog gapFillingLog)
    {
        log = gapFillingLog;
        return this;
    }

    internal GenerateExamplesUseCase Build() =>
        new(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            contractReader,
            writer,
            new ProposalSubmissions(new SubmitProposalUseCase(proposals)),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource(),
            aiChoices ?? throw new InvalidOperationException("a generation with AI needs the AI choices of the team spaces"),
            engine,
            journal,
            teamSkills,
            outputs,
            log);
}
