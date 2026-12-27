// The points of a contract as a use case and a pure function: Foundry counts them, with one grid for every API; the page
// only lays out what it answers.
import type { ContractScore, CriterionFamily, CriterionPoints } from '../../shared/kernel/foundry';
import type { ContractScoreGateway } from './ContractScoreGateway';

export function readContractScore(gateway: ContractScoreGateway, name: string): Promise<ContractScore | null> {
  return gateway.contractScore(name);
}

// A criterion with its points for each audience; none for an audience the grid does not count it for.
export type CriterionLine = { criterion: string; agents: CriterionPoints | null; humans: CriterionPoints | null };

// The criteria of a family, each once.
export type FamilyLines = { family: CriterionFamily; lines: CriterionLine[] };

const FAMILIES: CriterionFamily[] = ['understand', 'call', 'recover', 'secure', 'follow', 'bonus'];

// The families in the order of the grid, each with its criteria, those of the agents first; none for who only reads the
// totals, nor for a family without anything to judge in the contract.
export function criterionFamilies({ agents, humans }: ContractScore): FamilyLines[] {
  const forAgents = agents.criteria ?? [];
  const forHumans = humans.criteria ?? [];
  const counted = [...forAgents, ...forHumans];
  const pointsOn = (criterion: string, points: CriterionPoints[]) => points.find(one => one.criterion === criterion) ?? null;
  return FAMILIES
    .map(family => ({
      family,
      lines: [...new Set(counted.filter(points => points.family === family).map(points => points.criterion))]
        .map(criterion => ({ criterion, agents: pointsOn(criterion, forAgents), humans: pointsOn(criterion, forHumans) }))
    }))
    .filter(({ lines }) => lines.length > 0);
}
