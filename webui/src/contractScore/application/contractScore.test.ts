import { describe, expect, it, vi } from 'vitest';
import type { ContractScore, CriterionPoints } from '../../shared/kernel/foundry';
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

  it('lists each criterion once in its family, with its points for the audiences the grid counts it for', () => {
    expect(criterionFamilies(score)).toEqual([
      { family: 'understand', lines: [
        { criterion: 'described-fields', agents: fieldsForAgents, humans: fieldsForHumans },
        { criterion: 'presentation', agents: null, humans: presentation }
      ] },
      { family: 'recover', lines: [{ criterion: 'call-limit', agents: callLimit, humans: null }] }
    ]);
  });

  it('lists no criterion for who only reads the totals', () => {
    expect(criterionFamilies({ ...score, agents: { ...score.agents, criteria: null }, humans: { ...score.humans, criteria: null } })).toEqual([]);
  });
});
