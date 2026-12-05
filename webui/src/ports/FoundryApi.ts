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

export interface FoundryApi {
  url(path: string): string;
  messages(): Promise<Messages>;
  decisions(): Promise<Decisions>;
  contractChanges(): Promise<{ changes: ContractChange[] }>;
  microcksApis(): Promise<unknown[]>;
  openProposals(): Promise<OpenProposals>;
  trafficCoverage(): Promise<TrafficCoverage>;
  proposalCoverage(proposalId: string): Promise<ProposalCoverage>;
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
