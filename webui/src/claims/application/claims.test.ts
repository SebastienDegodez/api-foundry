import { describe, expect, it } from 'vitest';
import type { LastApiClaim } from '../../shared/kernel/foundry';
import { claimText } from './claims';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const last = (outcome: LastApiClaim['outcome'], at = '2027-01-12T12:00:00Z'): LastApiClaim => ({ id: 'c1', outcome, person: 'Claire', at });

describe('the text of a claim', () => {
  it.each([
    ['refused', 'ui.claim.refused Claire'],
    ['validated', 'ui.claim.validated Claire'],
    ['closedAsYours', 'ui.claim.closed.yours api-stock'],
    ['closedElsewhere', 'ui.claim.closed.elsewhere api-stock']
  ] as const)('tells what became of one %s, alone', (outcome, state) => {
    expect(claimText(label, 'api-stock', last(outcome))).toEqual({ state, detail: null });
  });

  it('tells who asked, and which day, while it waits', () => {
    expect(claimText(label, 'api-stock', last('waiting'))).toEqual({ state: 'ui.claim.waiting', detail: 'ui.claim.waiting.by Claire 2027-01-12' });
    expect(claimText(label, 'api-stock', last('waiting', 'one day')).detail).toBe('ui.claim.waiting.by Claire one day');
  });
});
