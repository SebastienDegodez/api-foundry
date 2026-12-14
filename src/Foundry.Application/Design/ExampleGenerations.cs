using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The generation of the examples of a contract as a proposal, shared by the <c>Propose*</c> use cases, which check the
/// ownership first (API ownership rule), and <c>RunPipelineGeneration</c>, which runs on the local team folder. It reads
/// the team space's generation settings (seed, E1.7; examples mode, E1.16; language; dictionaries, E1.1), reads the contract,
/// designs its examples with the selected techniques, each one taken from the algorithm catalogue, and the value resolution
/// of PRD §9, the team's dictionaries at rank 3 and its generators drawing from the seeded draws, gets the gaps of the design
/// filled by the gap filling (rank 6, E4.4, E4.5), writes them as the API's APIExamples file and submits the file, one review
/// item per example with its values and their origins (E1.8), what no technique could cover, the design notices and a note
/// for each dictionary whose field the contract lacks (<c>UnusedDictionary</c>, story #55) as a proposal.
/// </summary>
internal static class ExampleGenerations
{
    internal static void Generate(GenerateExamplesCommand command, IExampleGenerationReads reads, IExampleGapFilling gaps, IProposalSubmissions submissions)
    {
        var settings = reads.Settings(command.TeamSpaceId);
        var contract = reads.Read(command.Contract);
        var draws = reads.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = gaps.Design(command.TeamSpaceId, DesignerOf(command, reads.Catalog(), settings), contract, ResolutionOf(settings, dictionaries, draws), command.AiRegeneration);
        var slug = ApiSlug.Of(contract.Api);
        submissions.Submit(Submission(command, contract, slug, design, dictionaries, Files(reads.Writer(), contract.Api, slug, design.Examples)));
    }

    internal static ExampleDesigner DesignerOf(GenerateExamplesCommand command, AlgorithmCatalog catalog, GenerationSettings settings) =>
        catalog.DesignerFor(command.Techniques, settings.Disabled);

    internal static ValueResolution ResolutionOf(GenerationSettings settings, TeamDictionaries dictionaries, IDrawSource draws) =>
        ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
            .With(dictionaries)
            .With(TeamDictionaryDrafts.Memory(settings, draws));

    internal static SubmitProposalCommand Submission(
        GenerateExamplesCommand command, RestContract contract, ApiSlug slug, ExampleDesign design, TeamDictionaries dictionaries, ValueList<SubmittedFile> files) =>
        new(
            command.ProposalId,
            command.TeamSpaceId,
            contract.Api.Name.Value,
            contract.Api.Version.Value,
            slug.Value,
            files,
            [.. design.Examples.Stream().Select(ExampleDrafts.Draft)],
            [.. design.Gaps().Select(Draft)],
            [.. design.Notices().Select(Notice)],
            TeamDictionaryDrafts.UnusedIn(dictionaries, contract),
            new SubmittedFile(command.Contract.Name, command.Contract.Content));

    private static CoverageGapDraft Draft(CoverageGap gap) =>
        new(gap.Operation(), gap.Field(), gap.Label().Technique.Text, gap.Label().Algorithm(), gap.Reason().Text());

    private static SubmittedNotice Notice(DesignNotice notice) => new(notice.Operation, notice.Reason.Text());

    /// <summary>The examples file and the AI examples file headed by its mention, as the design separates them (E4.4).</summary>
    private static ValueList<SubmittedFile> Files(IApiExamplesWriterGateway writer, ApiIdentity api, ApiSlug slug, ExampleSet examples)
    {
        var separated = SeparatedExamples.Of(examples);
        var files = new List<SubmittedFile>();
        if (separated.WritesExamplesFile())
        {
            files.Add(new SubmittedFile(new ExamplesFileName(slug).Path(), writer.Write(api, separated.Plain)));
        }
        if (separated.WritesAiFile())
        {
            files.Add(new SubmittedFile(new AiExamplesFile(slug).Path(), AiExamplesFile.Flagged(writer.Write(api, separated.SuggestedByAi))));
        }
        return [.. files];
    }

    /// <summary>
    /// The asynchronous form of <see cref="Files"/>: the use case hands over how it writes an example set, so that the static
    /// holds no port.
    /// </summary>
    internal static async ValueTask<ValueList<SubmittedFile>> FilesAsync(
        Func<ExampleSet, CancellationToken, ValueTask<string>> write, ApiSlug slug, ExampleSet examples, CancellationToken cancellationToken)
    {
        var separated = SeparatedExamples.Of(examples);
        var files = new List<SubmittedFile>();
        if (separated.WritesExamplesFile())
        {
            files.Add(new SubmittedFile(new ExamplesFileName(slug).Path(), await write(separated.Plain, cancellationToken)));
        }
        if (separated.WritesAiFile())
        {
            files.Add(new SubmittedFile(new AiExamplesFile(slug).Path(), AiExamplesFile.Flagged(await write(separated.SuggestedByAi, cancellationToken))));
        }
        return [.. files];
    }
}
