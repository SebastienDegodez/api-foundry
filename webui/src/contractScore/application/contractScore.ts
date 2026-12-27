// The points of a contract as a use case and pure functions: Foundry counts them, with one grid for every API; the page
// only lays out what it answers.
import type { ContractScore, CriterionFamily, CriterionPoints, ScoreImprovement } from '../../shared/kernel/foundry';
import type { ContractScoreGateway } from './ContractScoreGateway';

export function readContractScore(gateway: ContractScoreGateway, name: string): Promise<ContractScore | null> {
  return gateway.contractScore(name);
}

export type Points = Pick<CriterionPoints, 'earned' | 'possible'>;

// Who the points are for; both are read together.
export const AUDIENCES = ['agents', 'humans'] as const;
export type Audience = (typeof AUDIENCES)[number];
export type ByAudience<T> = Record<Audience, T>;

export function byAudience<T>(read: (audience: Audience) => T): ByAudience<T> {
  return { agents: read('agents'), humans: read('humans') };
}

// What to do on a criterion, with the points it brings to each audience, and whether a status waits for it (« unlocks »).
export type Correction = ScoreImprovement & { unlocks: boolean };

// What to correct, what brings the most to both audiences together first, as Foundry orders it; none for who does not own the API.
export function correctionsOf(score: ContractScore): Correction[] | null {
  return score.improvements && score.improvements.map(improvement =>
    ({ ...improvement, unlocks: AUDIENCES.some(audience => score[audience].limits.includes(improvement.criterion)) }));
}

// How a criterion stands for both audiences: earned in full, in part or not at all.
export type CriterionState = 'earned' | 'partial' | 'todo';

// A criterion: its points for each audience, none while the grid does not count it for that one; and what to do on it,
// none when nothing is left to gain there.
export type CriterionLine = { criterion: string; state: CriterionState; points: ByAudience<Points | null>; correction: Correction | null };

// A family of criteria: what it adds up to for each audience, none without anything to judge for that one; and, for the owner
// team alone, its criteria: what brings the most first, then those earned.
export type FamilyLines = { family: CriterionFamily; points: ByAudience<Points | null>; criteria: CriterionLine[] | null };

const FAMILIES: CriterionFamily[] = ['understand', 'call', 'recover', 'secure', 'follow'];

// The families in the order of the grid; none without anything to judge nor to do.
export function criterionFamilies(score: ContractScore): FamilyLines[] {
  return FAMILIES
    .map(family => ({ family, points: byAudience(audience => pointsOf(score, audience, family)), criteria: linesOf(score, family) }))
    .filter(({ points, criteria }) => AUDIENCES.some(audience => points[audience] !== null) || (criteria !== null && criteria.length > 0));
}

const only = ({ earned, possible }: Points): Points => ({ earned, possible });

// An older Foundry gives no family: its totals are then not told, and only the owner team reads the criteria of each.
function pointsOf(score: ContractScore, audience: Audience, family: CriterionFamily): Points | null {
  const found = score[audience].families?.find(points => points.family === family);
  return found ? only(found) : null;
}

function linesOf(score: ContractScore, family: CriterionFamily): CriterionLine[] | null {
  const corrections = correctionsOf(score);
  if (corrections === null) {
    return null;
  }
  const counted = AUDIENCES.flatMap(audience => score[audience].criteria ?? []);
  const familyOf = (criterion: string) => counted.find(points => points.criterion === criterion)?.family;
  const lines = [...new Set([...corrections, ...counted].map(({ criterion }) => criterion))]
    .filter(criterion => familyOf(criterion) === family)
    .map(criterion => lineOf(score, criterion, corrections.find(correction => correction.criterion === criterion) ?? null));
  return [...lines.filter(({ correction }) => correction !== null), ...lines.filter(({ correction }) => correction === null)];
}

function lineOf(score: ContractScore, criterion: string, correction: Correction | null): CriterionLine {
  const points = byAudience(audience => {
    const found = score[audience].criteria?.find(one => one.criterion === criterion);
    return found ? only(found) : null;
  });
  return { criterion, state: stateOf(points, correction), points, correction };
}

function stateOf(points: ByAudience<Points | null>, correction: Correction | null): CriterionState {
  const counted = AUDIENCES.map(audience => points[audience]).filter(one => one !== null);
  if (!correction && counted.every(({ earned, possible }) => earned >= possible)) {
    return 'earned';
  }
  return counted.some(({ earned }) => earned > 0) ? 'partial' : 'todo';
}
