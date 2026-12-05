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

export interface FoundryApi {
  url(path: string): string;
  messages(): Promise<Messages>;
  decisions(): Promise<Decisions>;
  contractChanges(): Promise<{ changes: ContractChange[] }>;
  microcksApis(): Promise<unknown[]>;
  openProposals(): Promise<OpenProposals>;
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
