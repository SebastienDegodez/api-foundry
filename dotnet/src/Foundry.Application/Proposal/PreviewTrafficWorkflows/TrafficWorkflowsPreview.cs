using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read Model: the workflows of the journeys the traffic correlates and, for each built one, its file, the SHA-256 of its
/// document and the verdict of the checks of E1.10 (E3.1, E3.3).
/// </summary>
public sealed record TrafficWorkflowsPreview(TrafficWorkflows Workflows, ValueList<ScenarioWorkflowsPreview.WorkflowDeliveryView> Deliveries);
