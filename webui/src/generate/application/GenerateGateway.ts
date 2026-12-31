import type { Algorithms, Catalogue, CatalogueFilter, ContractOverview, ContractSource, FeatureUpload, ImportedApi, Proposal, ScenarioFileSummary, ScenarioProposal, TrafficBindings, TrafficContractPreview } from '../../shared/kernel/foundry';

// What the Generate screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface GenerateGateway {
  microcksApis(): Promise<ImportedApi[]>;
  // The catalogue of the portal (FR-101): the APIs Microcks serves, by protocol, read from every page of Microcks.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
  inspectContractFile(file: File): Promise<ContractOverview>;
  // The algorithms of the team space, each with its state: a technique whose algorithm is OFF is not offered.
  algorithms(): Promise<Algorithms>;
  inspectImportedContract(name: string, version: string): Promise<ContractOverview>;
  checkScenarioFile(contract: ContractSource, feature: FeatureUpload): Promise<ScenarioFileSummary>;
  // The examples of a contract; regenerateAi asks the AI again about every gap (E1.7, 2nd sentence).
  generate(contract: ContractSource, techniques: string[], regenerateAi: boolean): Promise<Proposal>;
  generateFromScenarios(contract: ContractSource, features: FeatureUpload[]): Promise<ScenarioProposal>;
  trafficBindings(): Promise<TrafficBindings>;
  previewTrafficContract(flow: string): Promise<TrafficContractPreview>;
  // Where the consolidated file is downloaded, as previewed (its digest).
  trafficContractFile(flow: string, digest: string): string;
}
