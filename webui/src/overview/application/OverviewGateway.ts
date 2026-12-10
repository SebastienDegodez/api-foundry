import type { ContractChange, Decisions, DeliveredExamples, DivergenceFollowUps, OpenProposals, ProposalCoverage, TrafficCoverage } from '../../shared/kernel/foundry';

// What the Overview asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface OverviewGateway {
  url(path: string): string;
  // The journal of the team space, or of one proposal.
  decisions(proposalId?: string): Promise<Decisions>;
  contractChanges(): Promise<{ changes: ContractChange[] }>;
  // The delivered examples journal of the team space (FR-104).
  deliveredExamples(): Promise<DeliveredExamples>;
  // Only counted: the overview reads how many contracts Microcks holds.
  microcksApis(): Promise<unknown[]>;
  openProposals(): Promise<OpenProposals>;
  trafficCoverage(): Promise<TrafficCoverage>;
  proposalCoverage(proposalId: string): Promise<ProposalCoverage>;
  divergenceFollowUps(): Promise<DivergenceFollowUps>;
}
