using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.PipelineGeneration;

/// <summary>What a pipeline run answered, as the Cli <c>GenerationPipeline</c> reports it.</summary>
internal sealed record PipelineRunReport(OperationCoverageReportViewModel Coverage, DeliveryVerdict Verdict, ValueNotesReportViewModel Notes, DeliveryExportViewModel? Export, IReadOnlyList<UndeclaredErrorViewModel> UndeclaredErrors);

/// <summary>
/// The sequence the Cli <c>GenerationPipeline</c> follows once the proposal is generated and submitted (foundry generate, E1.6):
/// coverage per operation, check, notes on the values, export only when the delivery is deliverable, then the error
/// responses the contract does not declare. Foundry.UnitTest does not reference Foundry.Cli, so the steps call the use cases
/// through this helper, which keeps the same order.
/// </summary>
internal static class PipelineRun
{
    public static async Task<PipelineRunReport> ReportAsync(
        IProposalRepository proposals,
        IDeliverySources deliveries,
        IArchiveWriterGateway archiveWriter,
        IContractOutlines outlines,
        string proposalId,
        TeamSpaceId teamSpace,
        ContractDocument contract,
        IExampleContract read,
        CancellationToken cancellationToken)
    {
        var overview = ContractOverviewViewModel.Of(read);
        var proposal = new ProposalId(proposalId);
        var coverage = await new ReportOperationCoverageUseCase(proposals, Contributor.OfTheTeam)
            .HandleAsync(new ReportOperationCoverageQuery(proposal, teamSpace, overview.Operations), cancellationToken);
        var verdict = await new CheckDeliveryUseCase(proposals, deliveries, Contributor.OfTheTeam).HandleAsync(new CheckDeliveryQuery(proposalId, teamSpace), cancellationToken);
        var notes = await new ReportValueNotesUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new ReportValueNotesQuery(proposal, teamSpace), cancellationToken);
        var export = verdict.Deliverable
            ? await new ExportDeliveryUseCase(proposals, deliveries, archiveWriter, Contributor.OfTheTeam).HandleAsync(new ExportDeliveryQuery(proposal, teamSpace), cancellationToken)
            : null;
        return new PipelineRunReport(coverage, verdict, notes, export, new ListUndeclaredErrorsUseCase(outlines).List(contract.Content));
    }
}
