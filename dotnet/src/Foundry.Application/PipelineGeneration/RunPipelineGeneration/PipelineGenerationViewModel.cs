using Foundry.Application.Design;
using Foundry.Application.Proposal;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Read model of <see cref="RunPipelineGenerationCommand"/>: the contract's overview, the coverage per operation, the verdict
/// of the delivery checks and, when no check failed, the checked files (<see cref="Export"/>); none otherwise (E1.6).
/// </summary>
public sealed record PipelineGenerationViewModel(ContractOverviewViewModel Overview, OperationCoverageReportViewModel Coverage, DeliveryVerdict Verdict, DeliveryExportViewModel? Export);
