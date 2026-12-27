// The points of a contract as a use case and pure functions: Foundry counts them, with one grid for every API; the page
// only lays out what it answers.
import type { ContractScore, CriterionFamily, CriterionPoints, ScoreImprovement } from '../../shared/kernel/foundry';
import type { ContractScoreGateway } from './ContractScoreGateway';

export function readContractScore(gateway: ContractScoreGateway, name: string): Promise<ContractScore | null> {
  return gateway.contractScore(name);
}

export type Points = Pick<CriterionPoints, 'earned' | 'possible'>;

// Earned in full, in part or not at all; « extra » for a bonus not earned, whose absence costs nothing.
export type CriterionState = 'earned' | 'partial' | 'todo' | 'extra';

// A criterion with its points for each audience, none for an audience the grid does not count it for, and what to do to earn
// the missing ones.
export type CriterionLine = {
  criterion: string;
  state: CriterionState;
  agents: Points | null;
  humans: Points | null;
  improvement: ScoreImprovement | null;
};

// The criteria of a family, each once, and what they add up to for each audience.
export type FamilyLines = { family: CriterionFamily; agents: Points | null; humans: Points | null; lines: CriterionLine[] };

const FAMILIES: CriterionFamily[] = ['understand', 'call', 'recover', 'secure', 'follow', 'bonus'];

// The families in the order of the grid, each with its criteria, those that miss the most points first; none for who only
// reads the totals, nor for a family without anything to judge in the contract.
export function criterionFamilies({ agents, humans, improvements }: ContractScore): FamilyLines[] {
  const forAgents = agents.criteria ?? [];
  const forHumans = humans.criteria ?? [];
  const counted = [...forAgents, ...forHumans];
  const toDo = improvements ?? [];
  const pointsOn = (criterion: string, points: CriterionPoints[]) => {
    const found = points.find(one => one.criterion === criterion);
    return found ? { earned: found.earned, possible: found.possible } : null;
  };
  const criteriaOf = (family: CriterionFamily) => [...new Set([
    ...counted.filter(points => points.family === family).map(points => points.criterion),
    // A bonus has no points until it is earned: only what to do names it.
    ...(family === 'bonus' ? toDo.filter(({ criterion }) => !counted.some(points => points.criterion === criterion)).map(({ criterion }) => criterion) : [])
  ])];
  return FAMILIES.map(family => {
    const lines = criteriaOf(family)
      .map(criterion => {
        const line = {
          agents: pointsOn(criterion, forAgents),
          humans: pointsOn(criterion, forHumans),
          improvement: toDo.find(one => one.criterion === criterion) ?? null
        };
        return { criterion, state: stateOf(family, line), ...line };
      })
      .sort((one, other) => missing(other) - missing(one));
    return { family, agents: sum(lines.map(line => line.agents)), humans: sum(lines.map(line => line.humans)), lines };
  }).filter(({ lines }) => lines.length > 0);
}

type Counted = Pick<CriterionLine, 'agents' | 'humans' | 'improvement'>;

const missing = ({ agents, humans, improvement }: Counted) => Math.max(
  [agents, humans].reduce((total, points) => total + (points ? points.possible - points.earned : 0), 0),
  improvement ? 1 : 0
);

function stateOf(family: CriterionFamily, line: Counted): CriterionState {
  const earned = (line.agents?.earned ?? 0) + (line.humans?.earned ?? 0);
  if (family === 'bonus') {
    return earned > 0 ? 'earned' : 'extra';
  }
  if (missing(line) <= 0) {
    return 'earned';
  }
  return earned > 0 ? 'partial' : 'todo';
}

function sum(points: (Points | null)[]): Points | null {
  const some = points.filter(one => one !== null);
  return some.length === 0 ? null : {
    earned: some.reduce((total, one) => total + one.earned, 0),
    possible: some.reduce((total, one) => total + one.possible, 0)
  };
}
