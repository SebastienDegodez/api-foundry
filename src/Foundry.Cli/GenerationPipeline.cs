using Foundry.Infrastructure.Security;
using Foundry.Application.Design;
using Foundry.Application.PipelineGeneration;
using Foundry.Application.TeamSpace;
using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Rejections;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Cli;

/// <summary>
/// The composition root of one pipeline run: the adapters of the infrastructure wired with constructors to the use cases the
/// page calls: it asks <see cref="GeneratePipelineExamplesUseCase"/> for the draft of the proposal, submits it with
/// <see cref="SubmitProposalUseCase"/>, then reports on it itself (E1.6): the coverage per operation, the delivery checks, the notes on
/// the values, the export when no check failed, and the error responses the contract does not declare (E1.9); on demand,
/// <see cref="PlanExamplesMergeUseCase"/> answers what merging the checked examples into the API's examples file adds (#624).
/// The proposal lives in memory for the run; it holds no business rule and checks no ownership. The report also tells what the
/// generation did with the dispatchers of the API, whose APIMetadata files it reads in the API's folder (#626), with the examples
/// that folder delivers when the run is merged into it.
/// </summary>
internal sealed class GenerationPipeline
{
    private readonly TeamSpaceFolder folder;
    private readonly GeneratePipelineExamplesUseCase generate;
    private readonly SubmitProposalUseCase submit;
    private readonly ReportOperationCoverageUseCase coverage;
    private readonly ReportValueNotesUseCase notes;
    private readonly CheckDeliveryUseCase check;
    private readonly ExportDeliveryUseCase export;
    private readonly ListUndeclaredErrorsUseCase undeclaredErrors;
    private readonly PlanExamplesMergeUseCase merge;
    private readonly PlanMetadataMergeUseCase metadataMerge;

    public GenerationPipeline(TeamSpaceFolder folder, ReviewPage reviewPage, IApiMetadataFolderGateway apiFolder)
    {
        this.folder = folder;
        var settings = TeamSpaceModule.SettingsOf(folder.Directory);
        var (proposals, unitOfWork) = ProposalModule.InMemoryProposals();
        var deliveries = ProposalModule.DeliverySourcesOf(settings, new MessagesPullRequestWording(), reviewPage);
        var generation = DesignModule.ExampleGenerationReadsOf(settings);
        var person = UserAuthorizationModule.ContributorOf(folder.TeamSpace);
        generate = new GeneratePipelineExamplesUseCase(generation, DesignModule.ApiMetadataWriter(), apiFolder, person);
        submit = new SubmitProposalUseCase(unitOfWork, person);
        coverage = new ReportOperationCoverageUseCase(proposals, person);
        notes = new ReportValueNotesUseCase(proposals, person);
        check = new CheckDeliveryUseCase(proposals, deliveries, person);
        export = new ExportDeliveryUseCase(proposals, deliveries, ProposalModule.ArchiveWriter(), person);
        undeclaredErrors = new ListUndeclaredErrorsUseCase(ContractAuditsModule.Outlines());
        merge = new PlanExamplesMergeUseCase(ProposalModule.ApiExamplesFolder(), ProposalModule.ApiExamplesText());
        metadataMerge = new PlanMetadataMergeUseCase(ProposalModule.ApiExamplesFolder(), ProposalModule.ApiMetadataText());
    }

    public async Task<GenerationRun> RunAsync(ContractDocument contract, IReadOnlyList<Technique> techniques, CancellationToken cancellationToken)
    {
        var proposalId = Guid.NewGuid().ToString();
        var generated = await generate.GenerateAsync(new GenerateExamplesQuery(proposalId, folder.TeamSpace, contract, techniques), cancellationToken);
        await submit.HandleAsync(generated.Draft.ToSubmission(), cancellationToken);
        var overview = ContractOverviewViewModel.Of(generated.Contract);
        var proposal = new ProposalId(proposalId);
        var report = await coverage.HandleAsync(new ReportOperationCoverageQuery(proposal, folder.TeamSpace, overview.Operations), cancellationToken);
        var verdict = await check.HandleAsync(new CheckDeliveryQuery(proposalId, folder.TeamSpace), cancellationToken);
        return new GenerationRun(new PipelineGenerationReport(
            overview,
            report,
            verdict,
            await notes.HandleAsync(new ReportValueNotesQuery(proposal, folder.TeamSpace), cancellationToken),
            verdict.Deliverable ? await export.HandleAsync(new ExportDeliveryQuery(proposal, folder.TeamSpace), cancellationToken) : null)
        {
            UndeclaredErrors = undeclaredErrors.List(contract.Content),
            LeftOut = [.. generated.Draft.Uncovered.Where(gap => overview.Kind == ContractKind.Rest ? gap.Reason == GapReason.TooManyExamples.Text() || gap.Reason == GapReason.TextTooLong.Text() : gap.Reason != GapReason.NoConstraint.Text())],
            FirstExampleAlways = [.. generated.Draft.Notices.Where(notice => notice.Reason == DesignNoticeReason.MockAnswersFirstExample.Text()).Select(notice => notice.Operation.Value)],
            Dispatchers = generated.Dispatchers,
        }, generated.Contract);
    }

    /// <summary>What merging the checked examples file of the run into the API's examples file adds; with none, every example is new.</summary>
    public Task<ExamplesMergeViewModel> PlanMergeAsync(GenerationRun generation, ProposedFile examples, string? mergeInto, CancellationToken cancellationToken) =>
        merge.HandleAsync(new PlanExamplesMergeQuery(generation.Contract, examples, mergeInto), cancellationToken);

    /// <summary>What merging the checked APIMetadata file of the run into the API's APIMetadata file adds (#626).</summary>
    public Task<MetadataMergeViewModel> PlanMetadataMergeAsync(GenerationRun generation, ProposedFile metadata, string into, CancellationToken cancellationToken) =>
        metadataMerge.HandleAsync(new PlanMetadataMergeQuery(generation.Contract.Api, metadata, into), cancellationToken);
}

/// <summary>What a pipeline run answered, and the contract it read.</summary>
internal sealed record GenerationRun(PipelineGenerationReport Result, IExampleContract Contract)
{
    /// <summary>The APIExamples file of the checked files; none when a check failed.</summary>
    public ProposedFile? ExamplesFile() =>
        Result.Export?.Files.FirstOrDefault(file => file.Path.EndsWith(".examples.yaml", StringComparison.Ordinal));

    /// <summary>The APIMetadata file of the checked files, with the dispatchers no file of the API fixes yet; none when there is none, or a check failed (#626).</summary>
    public ProposedFile? MetadataFile() =>
        Result.Export?.Files.FirstOrDefault(file => file.Path.EndsWith(".metadata.yaml", StringComparison.Ordinal));
}
