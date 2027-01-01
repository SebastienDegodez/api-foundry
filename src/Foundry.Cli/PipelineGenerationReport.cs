using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.ContractAudits;

namespace Foundry.Cli;

/// <summary>
/// What a pipeline run answers: the contract's overview, the coverage per operation, the verdict
/// of the delivery checks, the notes on the values of the examples that would leave (what remains to complete, E1.8) and, when
/// no check failed, the checked files (<see cref="Export"/>); none otherwise (E1.6).
/// </summary>
internal sealed record PipelineGenerationReport(ContractOverviewViewModel Overview, OperationCoverageReportViewModel Coverage, DeliveryVerdict Verdict, ValueNotesReportViewModel Notes, DeliveryExportViewModel? Export)
{
    /// <summary>The error responses the contract is expected to declare and does not, none of them generated (E1.2, E1.9).</summary>
    public IReadOnlyList<UndeclaredErrorViewModel> UndeclaredErrors { get; init; } = [];

    /// <summary>Why a message of an API of events, an operation of a GraphQL one or a method of a gRPC service, has no example, or not every one asked for (E1.11); for a REST API, the examples left out past the bound of a generation, the rest told by its review.</summary>
    public IReadOnlyList<CoverageGapDraft> LeftOut { get; init; } = [];

    /// <summary>The operations of a GraphQL API whose mock always gives the first example, whatever the arguments (E1.11).</summary>
    public IReadOnlyList<string> FirstExampleAlways { get; init; } = [];

    /// <summary>What the generation did with the dispatchers of the API (#626): the entry point takes it from the generation.</summary>
    public DispatchersViewModel Dispatchers { get; init; } = DispatchersViewModel.None;
}
