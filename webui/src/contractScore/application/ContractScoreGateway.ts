import type { ContractScore, Scoring } from '../../shared/kernel/foundry';

// What the points of a contract ask of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ContractScoreGateway {
  // The last score of the contract of an API; none without a contract Foundry can score.
  contractScore(name: string): Promise<ContractScore | null>;
  // Whether this score is the one of the last contract; none without a contract to score, or before the catalogue saw it.
  scoring(name: string): Promise<Scoring | null>;
  // Has a scoring that failed tried again, within a minute; of the owner team alone, nothing changes otherwise.
  restartScoring(name: string): Promise<void>;
}
