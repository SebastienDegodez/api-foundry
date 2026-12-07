import type { ArazzoCompletion, BuiltFile, GherkinWorkflowSources, ScenarioWorkflowsPreview, TrafficWorkflowSources, TrafficWorkflowsPreview } from '../../shared/kernel/foundry';

// What the Workflows screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface WorkflowsGateway {
  // The workflows Foundry builds from the contract and the feature files, from the traffic, or from an existing Arazzo
  // document (E3.1 to E3.8); nothing is written. The last creates the proposal of the new examples when there are some.
  previewScenarioWorkflows(sources: GherkinWorkflowSources): Promise<ScenarioWorkflowsPreview>;
  previewTrafficWorkflows(sources: TrafficWorkflowSources): Promise<TrafficWorkflowsPreview>;
  completeArazzo(contract: File, arazzo: File): Promise<ArazzoCompletion>;
  // The file of a workflow, or the contract with its links, as previewed (its digest): Foundry builds it again and refuses
  // one that changed.
  scenarioWorkflowFile(sources: GherkinWorkflowSources, workflowId: string, digest: string): Promise<BuiltFile>;
  contractLinksFile(sources: GherkinWorkflowSources, digest: string): Promise<BuiltFile>;
  trafficWorkflowFile(sources: TrafficWorkflowSources, workflowId: string, digest: string): Promise<BuiltFile>;
}
