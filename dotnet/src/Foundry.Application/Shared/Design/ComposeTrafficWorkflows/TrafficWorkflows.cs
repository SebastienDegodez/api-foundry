using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Published read model: the workflow of each journey the traffic correlates, built or not, and what was not read (E3.1,
/// §14 H9). Only operations, names, runtime expressions and counts: no value of the traffic (§11 Données). Evolution rule:
/// additions only.
/// </summary>
public sealed record TrafficWorkflows(ValueList<TrafficWorkflows.TrafficWorkflowView> Workflows, ValueList<ScenarioWorkflows.UnreadView> Unread)
{
    /// <summary>The workflow of one journey and how the traffic gives it.</summary>
    public sealed record TrafficWorkflowView(ScenarioWorkflows.ScenarioWorkflowView Workflow, JourneyView Journey);

    /// <summary>
    /// How a journey was observed: the header that correlates it, or <c>trace_id</c>, whether it needs review (no session of
    /// its workflow carries the header), the sessions that follow its workflow, those of them only <c>trace_id</c>
    /// correlates, and its other sequences.
    /// </summary>
    public sealed record JourneyView(string Correlation, bool Review, int Sessions, int TraceSessions, ValueList<VariantView> Variants);

    /// <summary>Another sequence of a journey: its operations, the sessions that follow it and those only <c>trace_id</c> correlates.</summary>
    public sealed record VariantView(ValueList<string> Operations, int Sessions, int TraceSessions);
}
