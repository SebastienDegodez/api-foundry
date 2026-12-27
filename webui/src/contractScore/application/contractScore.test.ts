import { describe, expect, it, vi } from 'vitest';
import type { ContractScore } from '../../shared/kernel/foundry';
import { criterionLines, readContractScore } from './contractScore';

const score: ContractScore = {
  version: '1.0', scoredAt: '2026-12-27T09:00:00Z',
  agents: { earned: 15, possible: 20, criteria: [{ criterion: 'described-fields', earned: 15, possible: 15 }, { criterion: 'unique-identifiers', earned: 0, possible: 5 }] },
  humans: { earned: 10, possible: 25, criteria: [{ criterion: 'described-fields', earned: 10, possible: 15 }, { criterion: 'presentation', earned: 0, possible: 10 }] }
};

describe('the points of a contract', () => {
  it('reads them through the gateway', async () => {
    const gateway = { contractScore: vi.fn(async () => score) };
    expect(await readContractScore(gateway, 'claims-api')).toBe(score);
    expect(gateway.contractScore).toHaveBeenCalledWith('claims-api');
  });

  it('lists each criterion once, with its points for the audiences the grid counts it for', () => {
    expect(criterionLines(score)).toEqual([
      { criterion: 'described-fields', agents: { criterion: 'described-fields', earned: 15, possible: 15 }, humans: { criterion: 'described-fields', earned: 10, possible: 15 } },
      { criterion: 'unique-identifiers', agents: { criterion: 'unique-identifiers', earned: 0, possible: 5 }, humans: null },
      { criterion: 'presentation', agents: null, humans: { criterion: 'presentation', earned: 0, possible: 10 } }
    ]);
  });

  it('lists no criterion for who only reads the totals', () => {
    expect(criterionLines({ ...score, agents: { ...score.agents, criteria: null }, humans: { ...score.humans, criteria: null } })).toEqual([]);
  });
});
