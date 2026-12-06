using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesCommand"/>: requires the team space's generation settings (seed, E1.7; examples
/// mode, E1.16; language; dictionaries, E1.1), reads the contract, designs its examples with the selected techniques,
/// each one taken from the algorithm catalogue, and the value resolution of PRD §9, the team's dictionaries at rank 3 and
/// its generators drawing from the <see cref="IDrawSource"/> port keyed by the seed, writes them as the API's APIExamples
/// file and submits the file, one review item per example with its values and their origins (E1.8), what no technique
/// could cover, the design notices and a note for each dictionary whose field the contract lacks
/// (<c>UnusedDictionary</c>, story #55) as a proposal. A team space that allows an AI provider gets the gaps of the design
/// filled by it at rank 6 (<see cref="AiGapFilling"/>), and the examples holding such a value in the AI examples file
/// flagged for review (E4.4, E4.5).
/// </summary>
public sealed class GenerateExamplesUseCase
{
    private readonly RetrieveGenerationSettingsUseCase retrieveSettings;
    private readonly IContractReaderGateway contractReader;
    private readonly IApiExamplesWriterGateway apiExamplesWriter;
    private readonly SubmitProposalUseCase submitProposal;
    private readonly AlgorithmCatalog catalog;
    private readonly IDrawSource draws;
    private readonly AiGapFilling aiGapFilling;

    public GenerateExamplesUseCase(
        RetrieveGenerationSettingsUseCase retrieveSettings,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        SubmitProposalUseCase submitProposal,
        AlgorithmCatalog catalog,
        IDrawSource draws)
        : this(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog, draws, new RetrieveAiChoiceUseCase(new NoTeamAiChoices()), new NoAiEngine(), new NoAiUsage())
    {
    }

    /// <summary>
    /// The same use case on an instance whose AI engines a team space may choose among those enabled for it, each call
    /// kept in its journal (E4.5, §11 Audit).
    /// </summary>
    public GenerateExamplesUseCase(
        RetrieveGenerationSettingsUseCase retrieveSettings,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        SubmitProposalUseCase submitProposal,
        AlgorithmCatalog catalog,
        IDrawSource draws,
        RetrieveAiChoiceUseCase retrieveAiChoice,
        IAiEngineGateway engine,
        IAiUsageJournalGateway journal)
        : this(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog, draws, retrieveAiChoice, engine, journal, new RetrieveTeamSkillsUseCase(ITeamSkillFilesGateway.None()))
    {
    }

    /// <summary>
    /// The same use case whose AI applies the skills and agents of the company and of the team space (E4.1), every
    /// generation asking the AI again: no output is kept.
    /// </summary>
    public GenerateExamplesUseCase(
        RetrieveGenerationSettingsUseCase retrieveSettings,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        SubmitProposalUseCase submitProposal,
        AlgorithmCatalog catalog,
        IDrawSource draws,
        RetrieveAiChoiceUseCase retrieveAiChoice,
        IAiEngineGateway engine,
        IAiUsageJournalGateway journal,
        RetrieveTeamSkillsUseCase retrieveSkills)
        : this(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog, draws, retrieveAiChoice, engine, journal, retrieveSkills, IAiOutputsGateway.None())
    {
    }

    /// <summary>
    /// The same use case whose AI outputs, once written, are taken again until a person asks for new ones or the
    /// operation changes (E1.7).
    /// </summary>
    public GenerateExamplesUseCase(
        RetrieveGenerationSettingsUseCase retrieveSettings,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        SubmitProposalUseCase submitProposal,
        AlgorithmCatalog catalog,
        IDrawSource draws,
        RetrieveAiChoiceUseCase retrieveAiChoice,
        IAiEngineGateway engine,
        IAiUsageJournalGateway journal,
        RetrieveTeamSkillsUseCase retrieveSkills,
        IAiOutputsGateway aiOutputs)
        : this(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog, draws, retrieveAiChoice, engine, journal, retrieveSkills, aiOutputs, new NoGapFillingLog())
    {
    }

    /// <summary>The same use case, the gaps it leaves out and what it could not keep told to this log.</summary>
    public GenerateExamplesUseCase(
        RetrieveGenerationSettingsUseCase retrieveSettings,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        SubmitProposalUseCase submitProposal,
        AlgorithmCatalog catalog,
        IDrawSource draws,
        RetrieveAiChoiceUseCase retrieveAiChoice,
        IAiEngineGateway engine,
        IAiUsageJournalGateway journal,
        RetrieveTeamSkillsUseCase retrieveSkills,
        IAiOutputsGateway aiOutputs,
        IGapFillingLog log)
    {
        this.retrieveSettings = retrieveSettings;
        this.contractReader = contractReader;
        this.apiExamplesWriter = apiExamplesWriter;
        this.submitProposal = submitProposal;
        this.catalog = catalog;
        this.draws = draws;
        aiGapFilling = new AiGapFilling(retrieveAiChoice, engine, journal, retrieveSkills, aiOutputs, log);
    }

    public void Generate(GenerateExamplesCommand command)
    {
        var settings = retrieveSettings.Retrieve(command.TeamSpaceId);
        var contract = contractReader.Read(command.Contract);
        var api = contract.Api;
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = aiGapFilling.Design(
            command.TeamSpaceId,
            catalog.DesignerFor(Enabled(command.Techniques, settings.Disabled)),
            contract,
            ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(dictionaries)
                .With(TeamDictionaryDrafts.Memory(settings, draws)),
            command.AiRegeneration);
        var slug = ApiSlug.Of(api);
        submitProposal.Handle(new SubmitProposalCommand(
            command.ProposalId,
            command.TeamSpaceId,
            api.Name.Value,
            api.Version.Value,
            slug.Value,
            Files(api, slug, design.Examples),
            [.. design.Examples.Stream().Select(ExampleDrafts.Draft)],
            [.. design.Gaps().Select(Draft)],
            [.. design.Notices().Select(Notice)],
            TeamDictionaryDrafts.UnusedIn(dictionaries, contract),
            new SubmittedFile(command.Contract.Name, command.Contract.Content)));
    }

    /// <summary>
    /// The techniques the team left on: one whose algorithm the team switched off is not run, and produces no example
    /// (E1.12).
    /// </summary>
    private static IReadOnlyList<Technique> Enabled(IReadOnlyList<Technique> techniques, DisabledAlgorithms disabled) =>
        [.. techniques.Where(technique => technique.Algorithm() is not { } algorithm || !disabled.Disables(algorithm))];

    private static CoverageGapDraft Draft(CoverageGap gap) =>
        new(gap.Operation(), gap.Field(), gap.Label().Technique.Text, gap.Label().Algorithm(), gap.Reason().Text());

    private static SubmittedNotice Notice(DesignNotice notice) => new(notice.Operation, notice.Reason.Text());

    /// <summary>
    /// The examples file, and apart the AI examples file headed by its mention when an example holds a value the AI
    /// proposed (E4.4); the examples file is left out only when every example went to the AI file.
    /// </summary>
    private ValueList<SubmittedFile> Files(ApiIdentity api, ApiSlug slug, ExampleSet examples)
    {
        var suggested = examples.SuggestedByAi();
        var others = examples.WithoutAi();
        var aiFile = new AiExamplesFile(slug);
        var files = new List<SubmittedFile>();
        if (!others.IsEmpty() || suggested.IsEmpty())
        {
            files.Add(new SubmittedFile(new ExamplesFileName(slug).Path(), apiExamplesWriter.Write(api, others)));
        }
        if (!suggested.IsEmpty())
        {
            files.Add(new SubmittedFile(aiFile.Path(), AiExamplesFile.Flagged(apiExamplesWriter.Write(api, suggested))));
        }
        return [.. files];
    }

    /// <summary>The AI choices of an instance that offers none: no team space allows an AI provider.</summary>
    private sealed class NoTeamAiChoices : ITeamAiChoicesGateway
    {
        public AiProvider? AiProviderOf(TeamSpaceId teamSpaceId) => null;
    }
}
