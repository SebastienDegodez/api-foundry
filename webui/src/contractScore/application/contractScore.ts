// The points of a contract as a use case and a pure function: Foundry counts them, with one grid for every API; the page
// only lays out what it answers.
import type { ContractScore, CriterionPoints } from '../../shared/kernel/foundry';
import type { ContractScoreGateway } from './ContractScoreGateway';

export function readContractScore(gateway: ContractScoreGateway, name: string): Promise<ContractScore | null> {
  return gateway.contractScore(name);
}

// A criterion with its points for each audience; none for an audience the grid does not count it for.
export type CriterionLine = { criterion: string; agents: CriterionPoints | null; humans: CriterionPoints | null };

// Each criterion once, those of the agents first, in the order of the grid; none for who only reads the totals.
export function criterionLines({ agents, humans }: ContractScore): CriterionLine[] {
  const forAgents = agents.criteria ?? [];
  const forHumans = humans.criteria ?? [];
  const criteria = new Set([...forAgents, ...forHumans].map(points => points.criterion));
  const pointsOn = (criterion: string, points: CriterionPoints[]) => points.find(one => one.criterion === criterion) ?? null;
  return [...criteria].map(criterion => ({ criterion, agents: pointsOn(criterion, forAgents), humans: pointsOn(criterion, forHumans) }));
}
