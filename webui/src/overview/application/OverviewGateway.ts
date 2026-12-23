import type {
  ConsumerNotices,
  ContractChange,
  Decisions,
  DeliveredExamples,
  DivergenceFollowUps,
  OpenProposals,
  ProposalCoverage,
  ProposedContract,
  ProposedContracts,
  TeamPartnerDecisions,
  TrafficCoverage
} from '../../shared/kernel/foundry';

// What the Overview asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface OverviewGateway {
  url(path: string): string;
  // The journal of the team space, or of one proposal.
  decisions(proposalId?: string): Promise<Decisions>;
  contractChanges(): Promise<{ changes: ContractChange[] }>;
  // The openings, the closings and the masks of the team space's APIs for the partner companies (FR-601, FR-602), part of its journal.
  partnerDecisions(): Promise<TeamPartnerDecisions>;
  // The notices to the consumers kept in the team space (FR-303): the proposed versions that break what its services call.
  consumerNotices(): Promise<ConsumerNotices>;
  // The delivered examples journal of the team space (FR-104).
  deliveredExamples(): Promise<DeliveredExamples>;
  // The proposed contracts of the team space (FR-107): listed, read whole, then accepted or rejected once.
  proposedContracts(): Promise<ProposedContracts>;
  proposedContract(id: string): Promise<ProposedContract>;
  acceptProposedContract(id: string): Promise<ProposedContract>;
  rejectProposedContract(id: string, reason?: string): Promise<ProposedContract>;
  // Only counted: the overview reads how many contracts Microcks holds.
  microcksApis(): Promise<unknown[]>;
  openProposals(): Promise<OpenProposals>;
  trafficCoverage(): Promise<TrafficCoverage>;
  proposalCoverage(proposalId: string): Promise<ProposalCoverage>;
  divergenceFollowUps(): Promise<DivergenceFollowUps>;
}
