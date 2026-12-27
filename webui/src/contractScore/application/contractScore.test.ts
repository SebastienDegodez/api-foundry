import { describe, expect, it, vi } from 'vitest';
import type { ContractScore, CriterionPoints, ScoreImprovement } from '../../shared/kernel/foundry';
import { correctionsOf, criterionFamilies, readContractScore } from './contractScore';

const fieldsForAgents: CriterionPoints = { criterion: 'described-fields', family: 'understand', earned: 15, possible: 15 };
const callLimit: CriterionPoints = { criterion: 'call-limit', family: 'recover', earned: 0, possible: 5 };
const fieldsForHumans: CriterionPoints = { ...fieldsForAgents, earned: 10 };
const presentation: CriterionPoints = { criterion: 'presentation', family: 'understand', earned: 0, possible: 10 };
const score: ContractScore = {
  version: '1.0', scoredAt: '2026-12-27T09:00:00Z',
  agents: { earned: 15, possible: 20, percent: 75, status: 'ready', limits: [], criteria: [fieldsForAgents, callLimit],
    families: [{ family: 'understand', earned: 15, possible: 15 }, { family: 'recover', earned: 0, possible: 5 }] },
  humans: { earned: 10, possible: 25, percent: 40, status: 'basic', limits: [], criteria: [fieldsForHumans, presentation],
    families: [{ family: 'understand', earned: 10, possible: 25 }] },
  improvements: [], moves: []
};

describe('the points of a contract', () => {
  it('reads them through the gateway', async () => {
    const gateway = { contractScore: vi.fn(async () => score) };
    expect(await readContractScore(gateway, 'claims-api')).toBe(score);
    expect(gateway.contractScore).toHaveBeenCalledWith('claims-api');
  });

  it('reads what each family adds up to for each audience, in the order of the grid, and no criterion for who does not own the API', () => {
    const reader: ContractScore = { ...score, improvements: null, agents: { ...score.agents, criteria: null }, humans: { ...score.humans, criteria: null } };
    expect(criterionFamilies(reader)).toEqual([
      { family: 'understand', points: { agents: { earned: 15, possible: 15 }, humans: { earned: 10, possible: 25 } }, criteria: null },
      { family: 'recover', points: { agents: { earned: 0, possible: 5 }, humans: null }, criteria: null }
    ]);
    expect(correctionsOf(reader)).toBeNull();
  });

  it('lists no family when an older Foundry gives none', () => {
    const { families: _, ...older } = { ...score.agents, criteria: null };
    expect(criterionFamilies({ ...score, improvements: null, agents: older, humans: older })).toEqual([]);
  });

  it('keeps what to correct in the order Foundry gives, and tells what a status waits for', () => {
    const toDo = (criterion: string, agents: number, humans: number): ScoreImprovement => ({ criterion, agents, humans, count: 1, places: [] });
    const limited: ContractScore = { ...score, humans: { ...score.humans, limits: ['encrypted-calls'] },
      improvements: [toDo('conforming-examples', 10, 20), toDo('guide', 0, 2), toDo('encrypted-calls', 0, 0)] };
    expect(correctionsOf(limited)?.map(({ criterion, agents, humans, unlocks }) => [criterion, agents, humans, unlocks]))
      .toEqual([['conforming-examples', 10, 20, false], ['guide', 0, 2, false], ['encrypted-calls', 0, 0, true]]);
  });

  it('lists in a family what to do first, then what the bonuses make up for, then what is earned, with the points of each audience', () => {
    const fields: ScoreImprovement = { criterion: 'described-fields', agents: 0, humans: 5, count: 1, places: ['id'] };
    const operations: CriterionPoints = { criterion: 'described-operations', family: 'understand', earned: 15, possible: 15 };
    const detailed: ContractScore = { ...score, improvements: [fields], humans: { ...score.humans, criteria: [operations, presentation, fieldsForHumans] } };
    expect(criterionFamilies(detailed)[0]?.criteria).toEqual([
      { criterion: 'described-fields', state: 'partial', points: { agents: { earned: 15, possible: 15 }, humans: { earned: 10, possible: 15 } }, correction: { ...fields, unlocks: false } },
      { criterion: 'presentation', state: 'todo', points: { agents: null, humans: { earned: 0, possible: 10 } }, correction: null },
      { criterion: 'described-operations', state: 'earned', points: { agents: null, humans: { earned: 15, possible: 15 } }, correction: null }
    ]);
  });

  it('keeps to do a criterion the status waits for, even full', () => {
    const encrypted: CriterionPoints = { criterion: 'encrypted-calls', family: 'secure', earned: 5, possible: 5 };
    const waiting: ContractScore = { ...score, improvements: [{ criterion: 'encrypted-calls', agents: 0, humans: 0, count: 1, places: [] }],
      agents: { ...score.agents, limits: ['encrypted-calls'], criteria: [encrypted] } };
    expect(criterionFamilies(waiting).find(({ family }) => family === 'secure')?.criteria?.[0]).toMatchObject({ state: 'partial', points: { agents: { earned: 5, possible: 5 }, humans: null } });
  });

  it('lists the bonuses left to earn, which only what to do names, then those earned', () => {
    const contact: CriterionPoints = { criterion: 'contact', family: 'bonus', earned: 2, possible: 0 };
    const guide: ScoreImprovement = { criterion: 'guide', agents: 0, humans: 2, count: 1, places: [] };
    const extra: ContractScore = { ...score, humans: { ...score.humans, criteria: [contact] }, improvements: [guide] };
    const bonus = criterionFamilies(extra).at(-1);
    expect([bonus?.family, bonus?.points]).toEqual(['bonus', { agents: null, humans: null }]);
    expect(bonus?.criteria?.map(({ criterion, state, points }) => [criterion, state, points.agents, points.humans]))
      .toEqual([['guide', 'extra', null, null], ['contact', 'earned', null, { earned: 2, possible: 0 }]]);
  });
});
