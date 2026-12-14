using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Rejections;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Cli;

/// <summary>
/// The composition root of one pipeline run: the adapters of the infrastructure wired with constructors to the use cases the
/// page calls: it asks <see cref="GeneratePipelineExamplesUseCase"/> for the draft of the proposal, submits it with
/// <see cref="SubmitProposalUseCase"/>, then reports on it itself (E1.6): the coverage per operation, the delivery checks, the notes on
/// the values, the export when no check failed, and the error responses the contract does not declare (E1.9). The proposal
/// lives in memory for the run; it holds no business rule and checks no ownership. The report also tells what the generation did
/// with the dispatchers of the API, whose APIMetadata files it reads in the API's folder (#626).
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

    public GenerationPipeline(TeamSpaceFolder folder, ReviewPage reviewPage, string apiFolder)
    {
        this.folder = folder;
        var contractReader = new OpenApiContractReader();
        var teamFolder = new FileSystemTeamFolder(folder.Directory);
        var proposals = new InMemoryProposalStore();
        var deliveries = new DeliverySources(new YamlRejectionFilter(), new ParsedDeliveryChecks(),
            new TeamFolderPullRequestLanguages(teamFolder), new MessagesPullRequestWording(), reviewPage);
        var generation = new ExampleGenerationReads(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, teamFolder)), contractReader,
            new YamlApiExamplesWriter(), new DigestDrawSource(), AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()));
        generate = new GeneratePipelineExamplesUseCase(generation, new YamlApiMetadataWriter(), new YamlApiMetadataFolder(apiFolder));
        submit = new SubmitProposalUseCase(proposals);
        coverage = new ReportOperationCoverageUseCase(proposals);
        notes = new ReportValueNotesUseCase(proposals);
        check = new CheckDeliveryUseCase(proposals, deliveries);
        export = new ExportDeliveryUseCase(proposals, deliveries, new ZipArchiveWriter());
        undeclaredErrors = new ListUndeclaredErrorsUseCase(new YamlContractOutlines());
    }

    public async Task<PipelineGenerationReport> RunAsync(ContractDocument contract, IReadOnlyList<Technique> techniques, CancellationToken cancellationToken)
    {
        var proposalId = Guid.NewGuid().ToString();
        var generated = await generate.GenerateAsync(new GenerateExamplesQuery(proposalId, folder.TeamSpace, contract, techniques), cancellationToken);
        await submit.HandleAsync(generated.Draft.ToSubmission(), cancellationToken);
        var overview = ContractOverviewViewModel.Of(generated.Contract);
        var proposal = new ProposalId(proposalId);
        var report = await coverage.HandleAsync(new ReportOperationCoverageQuery(proposal, folder.TeamSpace, overview.Operations), cancellationToken);
        var verdict = await check.HandleAsync(new CheckDeliveryQuery(proposalId, folder.TeamSpace), cancellationToken);
        return new PipelineGenerationReport(
            overview,
            report,
            verdict,
            await notes.HandleAsync(new ReportValueNotesQuery(proposal, folder.TeamSpace), cancellationToken),
            verdict.Deliverable ? await export.HandleAsync(new ExportDeliveryQuery(proposal, folder.TeamSpace), cancellationToken) : null)
        {
            UndeclaredErrors = undeclaredErrors.List(contract.Content),
            Dispatchers = generated.Dispatchers,
        };
    }
}
