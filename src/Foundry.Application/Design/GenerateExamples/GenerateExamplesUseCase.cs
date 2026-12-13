using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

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
    private readonly IGenerationSettings generationSettings;
    private readonly IContractReaderGateway contractReader;
    private readonly IApiExamplesWriterGateway apiExamplesWriter;
    private readonly IProposalSubmissions submitProposal;
    private readonly AlgorithmCatalog catalog;
    private readonly IDrawSource draws;
    private readonly AiGapFilling aiGapFilling;

    public GenerateExamplesUseCase(
        IGenerationSettings generationSettings,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        IProposalSubmissions submitProposal,
        AlgorithmCatalog catalog,
        IDrawSource draws)
        : this(
            generationSettings,
            contractReader,
            apiExamplesWriter,
            submitProposal,
            catalog,
            draws,
            new NoAiChoices(),
            new NoAiEngine(),
            new NoAiUsage(),
            new NoTeamSkills(),
            IAiOutputsGateway.None(),
            new NoGapFillingLog())
    {
    }

    /// <summary>
    /// The same use case on an instance whose AI engines a team space may choose among those enabled for it (E4.5), each
    /// call kept in its journal (§11 Audit), the AI applying the skills and agents of the company and of the team space
    /// (E4.1), its outputs, once written, taken again until a person asks for new ones or the operation changes (E1.7),
    /// and the skills it leaves out and what it could not keep told to <paramref name="log"/>.
    /// </summary>
    public GenerateExamplesUseCase(
        IGenerationSettings generationSettings,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        IProposalSubmissions submitProposal,
        AlgorithmCatalog catalog,
        IDrawSource draws,
        IAiChoices aiChoices,
        IAiEngineGateway engine,
        IAiUsageJournalGateway journal,
        ITeamSkills teamSkills,
        IAiOutputsGateway aiOutputs,
        IGapFillingLog log)
    {
        this.generationSettings = generationSettings;
        this.contractReader = contractReader;
        this.apiExamplesWriter = apiExamplesWriter;
        this.submitProposal = submitProposal;
        this.catalog = catalog;
        this.draws = draws;
        aiGapFilling = new AiGapFilling(aiChoices, engine, journal, teamSkills, aiOutputs, log);
    }

    public void Generate(GenerateExamplesCommand command)
    {
        var settings = generationSettings.Of(command.TeamSpaceId);
        var contract = contractReader.Read(command.Contract);
        var api = contract.Api;
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = aiGapFilling.Design(
            command.TeamSpaceId,
            catalog.DesignerFor(command.Techniques, settings.Disabled),
            contract,
            ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(dictionaries)
                .With(TeamDictionaryDrafts.Memory(settings, draws)),
            command.AiRegeneration);
        var slug = ApiSlug.Of(api);
        submitProposal.Submit(new SubmitProposalCommand(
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

    private static CoverageGapDraft Draft(CoverageGap gap) =>
        new(gap.Operation(), gap.Field(), gap.Label().Technique.Text, gap.Label().Algorithm(), gap.Reason().Text());

    private static SubmittedNotice Notice(DesignNotice notice) => new(notice.Operation, notice.Reason.Text());

    /// <summary>The examples file and the AI examples file headed by its mention, as the design separates them (E4.4).</summary>
    private ValueList<SubmittedFile> Files(ApiIdentity api, ApiSlug slug, ExampleSet examples)
    {
        var separated = SeparatedExamples.Of(examples);
        var files = new List<SubmittedFile>();
        if (separated.WritesExamplesFile())
        {
            files.Add(new SubmittedFile(new ExamplesFileName(slug).Path(), apiExamplesWriter.Write(api, separated.Plain)));
        }
        if (separated.WritesAiFile())
        {
            files.Add(new SubmittedFile(new AiExamplesFile(slug).Path(), AiExamplesFile.Flagged(apiExamplesWriter.Write(api, separated.SuggestedByAi))));
        }
        return [.. files];
    }

    /// <summary>The AI choices of an instance that offers none: no team space allows an AI provider.</summary>
    private sealed class NoAiChoices : IAiChoices
    {
        public AiChoice Of(TeamSpaceId teamSpaceId) => new(null);
    }

    /// <summary>The skills of an instance that offers none: no team space has a skill file.</summary>
    private sealed class NoTeamSkills : ITeamSkills
    {
        public TeamSkills Of(TeamSpaceId teamSpaceId) => TeamSkills.None();
    }
}
