// What the web UI asks of Foundry's HTTP resources. The adapters/ folder implements it; use cases and view models
// know nothing else of the network.
export type Messages = { messages: Record<string, string>; language: string };

export type Delivery = { archiveName: string; href: string };

export type DecisionEntry = {
  decision: string;
  reviewer?: string;
  itemName?: string;
  operation?: string;
  decidedAt?: string;
  reason?: string;
  proposalId?: string;
  delivery?: Delivery | null;
};

export type Decisions = { entries: DecisionEntry[]; automaticAcceptance?: boolean; automaticMerge?: boolean };

export type ContractChange = { change: string; file: string; address: string; openedAt: string };

export type OpenProposals = { openProposals?: number; pendingItems?: number; values?: number; aiValues?: number };

// GET /api/traffic/coverage (E2.18): the coverage of each contract by its traffic.
export type UndocumentedOperation = {
  method: string;
  pattern: string;
  status: string;
  parameters: string[];
  calls: number;
  response: string | null;
  action: string;
};
export type UndocumentedParameter = { operation: string; name: string; calls: number; of: number };
export type Omitted = { kind: string; count: number };
export type ApiCoverage = {
  apiName: string;
  apiVersion: string;
  source: string;
  calls: number;
  unobserved: { operation: string; impact: string }[];
  undocumented: UndocumentedOperation[];
  parameters: UndocumentedParameter[];
  omitted: Omitted[];
};
export type TrafficCoverage = {
  windowDays: number;
  windowHours: number;
  apis: ApiCoverage[];
  apisLeftOut?: number;
  unreached: string[];
};

// GET /api/proposals/{id}/coverage (E5.2, E3.5): the coverage of a proposal.
export type TransitionCoverage = {
  covered: number;
  possible: number;
  missing: { field: string; from: string; to: string }[];
};
export type ProposalCoverage = {
  operationCount: number;
  withNominal: number;
  withError: number;
  techniques: { technique: string; covered: number }[];
  operations: { operation: string; techniques: string[]; errorCase: boolean }[];
  scenarios: { traced: number; total: number };
  transitions?: TransitionCoverage | null;
};

// GET /api/team-space: the caller's team space and its settings.
export type TeamSettings = { teamSpace: string; seed?: string | null; prLanguage?: string; examples?: string };

// GET /api/microcks/apis (E1.1): an API Microcks imported, its owner teams, whether it is common, the caller's team's
// own, whether that team may change it (API ownership rule), and its Microcks labels.
export type ImportedApi = {
  name: string;
  version: string;
  owners: string[];
  common: boolean;
  mine: boolean;
  changeable: boolean;
  labels: string[];
};

// POST /api/contracts, GET /api/microcks/apis/{name}/{version}: a contract read, with its operation keys.
export type ContractOverview = { apiName: string; apiVersion: string; operations: string[] };

// The contract a generation reads: an API Microcks imported, else a file.
export type ContractSource = { kind: 'imported'; name: string; version: string } | { kind: 'file'; file: File };

// A feature file sent to Foundry with the path that names it.
export type FeatureUpload = { file: File; path: string };

// POST /api/proposals/scenarios/check (E1.3): what a feature file holds against the contract.
export type ScenarioFileSummary = { path: string; scenarios: number; linkedOperations: number };

// A proposal under review, as far as the Generate screen reads it (the Review screen reads the rest).
export type Proposal = {
  proposalId: string;
  approved?: boolean;
  items: { decision: string; values: { kind: string }[] }[];
};

export type ScenarioProposal = {
  proposal: Proposal;
  coverage: { links: { scenario: string; operation: string; origin: string }[]; orphanReferences: string[]; uncoveredScenarios: string[] };
};

// GET /api/traffic/bindings (E2.4): the APIs with the names that bind flows to them, and the flows no rule binds.
export type Correspondence = { rule: string; name: string };
export type TrafficBindings = {
  apis: {
    apiName: string;
    apiVersion: string;
    correspondences: Correspondence[];
    flows: { service: string; rule: string; exchanges: number }[];
    unlisted: number;
  }[];
  unmatched: { service: string; host?: string | null; exchanges: number; unknownApi?: string | null }[];
  unlisted: number;
  unreached: string[];
};

// GET /api/traffic/contracts?flow= (E2.4): the OpenAPI consolidated from the traffic of a flow, with the checks of E1.10.
export type TypeCount = { type: string; count: number };
export type InferredField = {
  place: string;
  path: string;
  required: boolean;
  present: number;
  of: number;
  types: TypeCount[];
  conflict: boolean;
};
export type ConsolidatedContract = {
  flow: string;
  algorithms: string[];
  operations: { method: string; path: string; calls: number; fields: InferredField[] }[];
  toConfirm: { method: string; pattern: string; calls: number }[];
  leftOut: number;
  unread: { kind: string; count: number }[];
  document: string;
};
export type CheckVerdict = {
  check: string;
  outcome: string;
  findings: { reason?: string; path?: string | null; detail?: string | null }[];
};
export type TrafficContractPreview = {
  contract: ConsolidatedContract;
  file: string;
  digest: string;
  checks: { deliverable: boolean; checks: CheckVerdict[] };
};

export interface FoundryApi {
  url(path: string): string;
  messages(): Promise<Messages>;
  decisions(): Promise<Decisions>;
  contractChanges(): Promise<{ changes: ContractChange[] }>;
  microcksApis(): Promise<ImportedApi[]>;
  openProposals(): Promise<OpenProposals>;
  trafficCoverage(): Promise<TrafficCoverage>;
  proposalCoverage(proposalId: string): Promise<ProposalCoverage>;
  teamSpace(): Promise<TeamSettings>;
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

// A refusal of Foundry: the message it wrote, its reason and the parameters of the reason, to write the message again
// in another language.
export class FoundryRefusal extends Error {
  readonly reason: string | undefined;
  readonly parameters: unknown[];

  constructor(message: string, reason?: string, parameters: unknown[] = []) {
    super(message);
    this.reason = reason;
    this.parameters = parameters;
  }
}
