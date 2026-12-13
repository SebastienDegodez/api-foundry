import type { ProposedApiContract } from '../../shared/kernel/foundry';

// What the page of a proposed contract asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ProposedContractGateway {
  // The proposed contract of an API without contract, by its name, as the last pass of the projection kept it; the page
  // never reads a team space nor the traffic.
  proposedApiContract(name: string): Promise<ProposedApiContract>;
}
