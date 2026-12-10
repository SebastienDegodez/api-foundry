using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Read model of <see cref="RunPipelineGenerationCommand"/>: the contract's overview, the coverage per operation, the verdict
/// of the delivery checks, the notes on the values of the examples that would leave (what remains to complete, E1.8) and, when
/// no check failed, the checked files (<see cref="Export"/>); none otherwise (E1.6).
/// </summary>
public sealed record PipelineGenerationViewModel(ContractOverviewViewModel Overview, OperationCoverageReportViewModel Coverage, DeliveryVerdict Verdict, ValueNotesReportViewModel Notes, DeliveryExportViewModel? Export)
{
    /// <summary>The error responses the contract is expected to declare and does not, none of them generated (E1.2, E1.9).</summary>
    public IReadOnlyList<UndeclaredErrorViewModel> UndeclaredErrors { get; init; } = [];
}
