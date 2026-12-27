import { describe, expect, it, vi } from 'vitest';
import type { ContractScore, CriterionPoints, ScoreImprovement } from '../../shared/kernel/foundry';
import { criterionFamilies, readContractScore } from './contractScore';

const fieldsForAgents: CriterionPoints = { criterion: 'described-fields', family: 'understand', earned: 15, possible: 15 };
const callLimit: CriterionPoints = { criterion: 'call-limit', family: 'recover', earned: 0, possible: 5 };
const fieldsForHumans: CriterionPoints = { ...fieldsForAgents, earned: 10 };
const presentation: CriterionPoints = { criterion: 'presentation', family: 'understand', earned: 0, possible: 10 };
const score: ContractScore = {
  version: '1.0', scoredAt: '2026-12-27T09:00:00Z',
  agents: { earned: 15, possible: 20, percent: 75, status: 'ready', limits: [], criteria: [fieldsForAgents, callLimit] },
  humans: { earned: 10, possible: 25, percent: 40, status: 'basic', limits: [], criteria: [fieldsForHumans, presentation] },
  improvements: null, moves: []
};

describe('the points of a contract', () => {
  it('reads them through the gateway', async () => {
    const gateway = { contractScore: vi.fn(async () => score) };
    expect(await readContractScore(gateway, 'claims-api')).toBe(score);
    expect(gateway.contractScore).toHaveBeenCalledWith('claims-api');
  });

  it('lists each criterion once in its family, with what the family adds up to for the audiences the grid counts it for', () => {
    expect(criterionFamilies(score)).toEqual([
      { family: 'understand', agents: { earned: 15, possible: 15 }, humans: { earned: 10, possible: 25 }, lines: [
        { criterion: 'presentation', state: 'todo', agents: null, humans: { earned: 0, possible: 10 }, improvement: null },
        { criterion: 'described-fields', state: 'partial', agents: { earned: 15, possible: 15 }, humans: { earned: 10, possible: 15 }, improvement: null }
      ] },
      { family: 'recover', agents: { earned: 0, possible: 5 }, humans: null, lines: [
        { criterion: 'call-limit', state: 'todo', agents: { earned: 0, possible: 5 }, humans: null, improvement: null }
      ] }
    ]);
  });

  it('lists what misses the most points first, what is earned last, each with what to do', () => {
    const toDo: ScoreImprovement = { criterion: 'described-fields', agents: 0, humans: 5, count: 1, places: ['id'] };
    const earned: CriterionPoints = { criterion: 'described-operations', family: 'understand', earned: 10, possible: 10 };
    const [understand] = criterionFamilies({ ...score, agents: { ...score.agents, criteria: [earned, fieldsForAgents] }, improvements: [toDo] });
    expect(understand?.lines.map(({ criterion, state, improvement }) => [criterion, state, improvement])).toEqual([
      ['presentation', 'todo', null], ['described-fields', 'partial', toDo], ['described-operations', 'earned', null]
    ]);
  });

  it('keeps a criterion to do while a limit waits for it, even without a point to gain', () => {
    const encrypted: CriterionPoints = { criterion: 'encrypted-calls', family: 'secure', earned: 5, possible: 5 };
    const toDo: ScoreImprovement = { criterion: 'encrypted-calls', agents: 0, humans: 0, count: 1, places: [] };
    const families = criterionFamilies({ ...score, agents: { ...score.agents, criteria: [encrypted] }, improvements: [toDo] });
    expect(families.find(({ family }) => family === 'secure')?.lines[0]?.state).toBe('partial');
  });

  it('lists the bonuses earned, and those only what to do names, whose absence costs nothing', () => {
    const contact: CriterionPoints = { criterion: 'contact', family: 'bonus', earned: 2, possible: 0 };
    const guide: ScoreImprovement = { criterion: 'guide', agents: 0, humans: 2, count: 1, places: [] };
    expect(criterionFamilies({ ...score, humans: { ...score.humans, criteria: [contact] }, improvements: [guide] }).at(-1)).toEqual({
      family: 'bonus', agents: null, humans: { earned: 2, possible: 0 }, lines: [
        { criterion: 'guide', state: 'extra', agents: null, humans: null, improvement: guide },
        { criterion: 'contact', state: 'earned', agents: null, humans: { earned: 2, possible: 0 }, improvement: null }
      ]
    });
  });

  it('lists no criterion for who only reads the totals', () => {
    expect(criterionFamilies({ ...score, agents: { ...score.agents, criteria: null }, humans: { ...score.humans, criteria: null } })).toEqual([]);
  });
});
