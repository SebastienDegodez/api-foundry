import type { ContractScore } from '../../shared/kernel/foundry';

// What the points of a contract ask of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ContractScoreGateway {
  // The last score of the contract of an API; none without a contract Foundry can score.
  contractScore(name: string): Promise<ContractScore | null>;
}
