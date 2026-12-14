using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Handles <see cref="RunPipelineGenerationCommand"/> (PRD E1.6: the command line is usable in a pipeline, its exit code
/// reflects the validity of the artefacts and its report gives the coverage per operation; E1.10: the checks before
/// delivery): chains the use cases of the web page in the order the page calls them, inspect the contract, generate and
/// submit the examples, report the coverage per operation, check the delivery, report the notes on the values (what remains
/// to complete, E1.8), and export the checked files only when no check failed; it lists the error responses the contract
/// is expected to declare and does not, as the audit finds them (E1.9). It holds no business rule and checks no ownership:
/// it runs on the local team folder of the person who runs it, which is why it, with the <c>Propose*</c> use cases, is the
/// only caller of the example generation. The export reads the gate once more, as <see cref="ExportDeliveryUseCase"/>
/// always does (P-I5); nothing is stored.
/// </summary>
public sealed class RunPipelineGenerationUseCase
{
    private readonly InspectContractUseCase inspect;
    private readonly IExampleGenerationReads reads;
    private readonly IExampleGapFilling gaps;
    private readonly IProposalSubmissions proposalSubmissions;
    private readonly ReportOperationCoverageUseCase coverage;
    private readonly ReportValueNotesUseCase notes;
    private readonly CheckDeliveryUseCase check;
    private readonly ExportDeliveryUseCase export;
    private readonly ListUndeclaredErrorsUseCase undeclaredErrors;

    /// <summary>
    /// Takes the gateways, the generation reads and the proposal submissions, and builds the use cases of the page from them,
    /// so that no entry point composes the example generation itself: the pipeline offers no AI engine, so the generation runs
    /// without AI (it has no team space to choose one for), proposals are submitted through the submissions port, the proposal store is read as
    /// the repository, and the gate decides what leaves.
    /// </summary>
    public RunPipelineGenerationUseCase(
        IContractReaderGateway contractReader,
        IExampleGenerationReads reads,
        IProposalRepository proposals,
        IProposalSubmissions proposalSubmissions,
        IDeliverySources deliveries,
        IArchiveWriterGateway archiveWriter,
        IContractOutlines outlines)
    {
        inspect = new InspectContractUseCase(contractReader);
        this.reads = reads;
        gaps = new NoExampleGapFilling();
        this.proposalSubmissions = proposalSubmissions;
        coverage = new ReportOperationCoverageUseCase(proposals);
        notes = new ReportValueNotesUseCase(proposals);
        check = new CheckDeliveryUseCase(proposals, deliveries);
        export = new ExportDeliveryUseCase(proposals, deliveries, archiveWriter);
        undeclaredErrors = new ListUndeclaredErrorsUseCase(outlines);
    }

    public PipelineGenerationViewModel Run(RunPipelineGenerationCommand command)
    {
        var overview = inspect.Inspect(new InspectContractQuery(command.Contract));
        ExampleGenerations.Generate(new GenerateExamplesCommand(command.ProposalId, command.TeamSpaceId, command.Contract, command.Techniques), reads, gaps, proposalSubmissions);
        var proposal = new ProposalId(command.ProposalId);
        var report = coverage.Handle(new ReportOperationCoverageQuery(proposal, command.TeamSpaceId, overview.Operations));
        var verdict = check.Handle(new CheckDeliveryQuery(command.ProposalId, command.TeamSpaceId));
        return new PipelineGenerationViewModel(
            overview,
            report,
            verdict,
            notes.Handle(new ReportValueNotesQuery(proposal, command.TeamSpaceId)),
            verdict.Deliverable ? export.Handle(new ExportDeliveryQuery(proposal, command.TeamSpaceId)) : null)
        {
            UndeclaredErrors = undeclaredErrors.List(command.Contract.Content),
        };
    }
}
