import { describe, expect, it } from 'vitest';
import { joinableRows, someWaiting } from './joining';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const spaces = [
  { space: 'checkout', displayName: null, request: null },
  { space: 'livraison', displayName: null, request: { id: 'r1', standing: 'refused' as const } },
  { space: 'paiements', displayName: 'Équipe Paiements', request: { id: 'r2', standing: 'waiting' as const } }
];

describe('the spaces to join', () => {
  it('offers to ask, to ask again once refused, and only to take back while a request waits', () => {
    expect(joinableRows(label, { address: 'claire@acme.example', spaces }).map(row => [row.text, row.standingText, row.waiting, row.actionName])).toEqual([
      ['checkout', null, null, 'ui.join.askFor checkout'],
      ['livraison', 'ui.join.refused', null, 'ui.join.againFor livraison'],
      ['Équipe Paiements · paiements', 'ui.join.waiting', 'r2', 'ui.join.withdrawFor Équipe Paiements · paiements']
    ]);
  });

  it('says whether an answer is awaited', () => {
    expect(someWaiting({ address: 'a@b', spaces })).toBe(true);
    expect(someWaiting({ address: 'a@b', spaces: spaces.slice(0, 2) })).toBe(false);
  });
});
