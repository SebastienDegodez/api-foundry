import type { ContractSources, CorrectionPreview, DivergenceFollowUps, DivergenceReference, FieldDivergenceList, FollowUp, MicrocksTestProposal, TrafficBindings, TrafficCounts, TrafficCoverage } from '../../shared/kernel/foundry';

// What the Contract vs traffic screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface DivergencesGateway {
  trafficCoverage(): Promise<TrafficCoverage>;
  // The counts of the traffic every replica kept, summed, that survive a restart (FR-102, FR-103).
  trafficCounts(): Promise<TrafficCounts>;
  trafficBindings(): Promise<TrafficBindings>;
  contractSources(): Promise<ContractSources>;
  divergenceFollowUps(): Promise<DivergenceFollowUps>;
  // The field-level divergences of the contracts (E2.9, E2.11).
  fieldDivergences(): Promise<FieldDivergenceList>;
  // The person's choice about one divergence, journaled under her name: « contract-outdated », « implementation-suspect » or
  // « rule-ignored ». Answers the follow-up as it now reads.
  decideDivergence(divergence: DivergenceReference, choice: string): Promise<FollowUp>;
  // The Microcks test of an operation, proposed; nothing runs.
  divergenceTestProposal(apiName: string, apiVersion: string, operation: string): Promise<MicrocksTestProposal>;
  // The minimal update of a contract to its traffic as the pull request it would open, then that pull request opened holding
  // the patch the preview showed (its digest).
  divergenceContractUpdate(apiName: string, apiVersion: string): Promise<CorrectionPreview>;
}
