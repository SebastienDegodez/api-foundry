using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The generation of the examples of a contract as a proposal, shared by the <c>Propose*</c> use cases, which check the
/// ownership first (API ownership rule), and the Cli <c>GenerationPipeline</c>, which runs on the local team folder. It reads
/// the team space's generation settings (seed, E1.7; examples mode, E1.16; language; dictionaries, E1.1), reads the contract,
/// designs its examples with the selected techniques, each one taken from the algorithm catalogue, and the value resolution
/// of PRD §9, the team's dictionaries at rank 3 and its generators drawing from the seeded draws, gets the gaps of the design
/// filled by the gap filling (rank 6, E4.4, E4.5), writes them as the API's APIExamples file and submits the file, one review
/// item per example with its values and their origins (E1.8), what no technique could cover, the design notices and a note
/// for each dictionary whose field the contract lacks (<c>UnusedDictionary</c>, story #55) and for each selected technique the
/// team switched off (<c>DisabledTechnique</c>, E1.12) as a proposal.
/// </summary>
internal static class ExampleGenerations
{
    private const string DisabledTechnique = "DisabledTechnique";

    internal static ExampleDesigner DesignerOf(GenerateExamplesQuery command, IExampleContract contract, AlgorithmCatalog catalog, GenerationSettings settings) =>
        catalog.DesignerFor(contract.Selected(command.Techniques), settings.Disabled);

    internal static ValueResolution ResolutionOf(GenerationSettings settings, TeamDictionaries dictionaries, IDrawSource draws) =>
        ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
            .With(dictionaries)
            .With(TeamDictionaryDrafts.Memory(settings, draws));

    internal static ProposedExamples Submission(
        GenerateExamplesQuery command, IExampleContract contract, ApiSlug slug, ExampleDesign design, TeamDictionaries dictionaries, DisabledAlgorithms disabled,
        ValueList<SubmittedFile> files) =>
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
            [.. TeamDictionaryDrafts.UnusedIn(dictionaries, contract), .. LeftOut(contract.Selected(command.Techniques), disabled)],
            new SubmittedFile(command.Contract.Name, command.Contract.Content));

    private static IEnumerable<ProposalNoteDraft> LeftOut(IReadOnlyList<Technique> selected, DisabledAlgorithms disabled) =>
        AlgorithmCatalog.LeftOut(selected, disabled).Select(technique => new ProposalNoteDraft(DisabledTechnique, new ValueList<string>(new[] { technique.Text })));

    internal static CoverageGapDraft Draft(CoverageGap gap) =>
        new(gap.Operation(), gap.Field(), gap.Label().Technique.Text, gap.Label().Algorithm(), gap.Reason().Text());

    internal static SubmittedNotice Notice(DesignNotice notice) => new(notice.Operation, notice.Reason.Text());

    /// <summary>
    /// The examples file and the AI examples file headed by its mention, as the design separates them (E4.4): the use case
    /// hands over how it writes an example set, so that the static holds no port.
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

    /// <summary>The APIMetadata file of the dispatchers that plan writes (#626); none when it writes none.</summary>
    internal static async ValueTask<ValueList<SubmittedFile>> DispatchersAsync(
        IApiMetadataWriterGateway writer, ApiIdentity api, DispatchPlan plan, CancellationToken cancellationToken)
    {
        var dispatchers = plan.Written().Select(dispatch => new OperationDispatcher(dispatch.Operation(), dispatch.Dispatcher())).ToList();
        return dispatchers.Count == 0 ? [] : [new SubmittedFile(new MetadataFileName(ApiSlug.Of(api)).Path(), await writer.WriteAsync(api, dispatchers, cancellationToken))];
    }

    /// <summary>
    /// The same for a proposal a person reviews: the examples of a gRPC service alone, which the mock tells apart by a dispatcher only. No folder is read:
    /// the pull request says that its file replaces the one the repository may hold.
    /// </summary>
    internal static async ValueTask<ValueList<SubmittedFile>> DispatchersAsync(
        IApiMetadataWriterGateway writer, IExampleContract contract, ExampleSet examples, CancellationToken cancellationToken) =>
        contract.Kind == ContractKind.Grpc ? await DispatchersAsync(writer, contract.Api, contract.Dispatchers(examples, new ApiMetadataFolder([])), cancellationToken) : [];
}
