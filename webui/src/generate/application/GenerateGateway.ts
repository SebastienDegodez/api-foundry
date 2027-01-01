import type { Algorithms, Catalogue, CatalogueFilter, ContractOverview, ContractSource, FeatureUpload, ImportedApi, Proposal, ScenarioFileSummary, ScenarioProposal, TrafficBindings, TrafficContractPreview } from '../../shared/kernel/foundry';

// What the Generate screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface GenerateGateway {
  // The REST APIs, and those of events, of GraphQL and of gRPC too when asked (E1.11).
  microcksApis(everyProtocol: boolean): Promise<ImportedApi[]>;
  // The state the team gives each algorithm (E1.12).
  algorithms(): Promise<Algorithms>;
  // The catalogue of the portal (FR-101): the APIs Microcks serves, by protocol, read from every page of Microcks.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
  inspectContractFile(file: File): Promise<ContractOverview>;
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
