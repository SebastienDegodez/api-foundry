namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of <see cref="ReportScenarioTracesQuery"/>: the scenarios traced to an example that would leave, on the
/// scenarios read (E1.3, E5.2).
/// </summary>
public sealed record ScenarioTraceReportViewModel(int Traced, int Scenarios);
