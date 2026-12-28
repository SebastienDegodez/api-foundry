import { describe, expect, it, vi } from 'vitest';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import type { ContractScore, CriterionPoints, ScoreImprovement } from '../../shared/kernel/foundry';
import { correctionsOf, criterionFamilies, readContractScore } from './contractScore';

const fieldsForAgents: CriterionPoints = { criterion: 'described-fields', family: 'understand', earned: 15, possible: 15 };
const callLimit: CriterionPoints = { criterion: 'call-limit', family: 'recover', earned: 0, possible: 5 };
const fieldsForHumans: CriterionPoints = { ...fieldsForAgents, earned: 10 };
const presentation: CriterionPoints = { criterion: 'presentation', family: 'understand', earned: 0, possible: 10 };
const score: ContractScore = {
  version: '1.0', scoredAt: '2026-12-27T09:00:00Z',
  agents: { earned: 15, possible: 20, percent: 75, status: 'agent-ready', limits: [], criteria: [fieldsForAgents, callLimit],
    families: [{ family: 'understand', earned: 15, possible: 15 }, { family: 'recover', earned: 0, possible: 5 }] },
  humans: { earned: 10, possible: 25, percent: 40, status: 'basic', limits: [], criteria: [fieldsForHumans, presentation],
    families: [{ family: 'understand', earned: 10, possible: 25 }] },
  improvements: [], moves: []
};

describe('the points of a contract', () => {
  it('reads them through the gateway', async () => {
    const gateway = fakeFoundryApi({ contractScore: vi.fn(async () => score) });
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

  it('lists in a family what to do first, then what is earned, with the points of each audience', () => {
    const fields: ScoreImprovement = { criterion: 'described-fields', agents: 0, humans: 5, count: 1, places: ['id'] };
    const operations: CriterionPoints = { criterion: 'described-operations', family: 'understand', earned: 15, possible: 15 };
    const detailed: ContractScore = { ...score, improvements: [fields], humans: { ...score.humans, criteria: [operations, fieldsForHumans] } };
    expect(criterionFamilies(detailed)[0]?.criteria).toEqual([
      { criterion: 'described-fields', state: 'partial', points: { agents: { earned: 15, possible: 15 }, humans: { earned: 10, possible: 15 } }, correction: { ...fields, unlocks: false } },
      { criterion: 'described-operations', state: 'earned', points: { agents: null, humans: { earned: 15, possible: 15 } }, correction: null }
    ]);
  });
});
