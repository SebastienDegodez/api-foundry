import { describe, expect, it } from 'vitest';
import { answeredSince, joinableRows, someWaiting } from './joining';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const spaces = [
  { space: 'checkout', displayName: null, request: null },
  { space: 'livraison', displayName: null, request: { id: 'r1', standing: 'refused' as const } },
  { space: 'logistique', displayName: null, request: { id: 'r3', standing: 'closed' as const } },
  { space: 'paiements', displayName: 'Équipe Paiements', request: { id: 'r2', standing: 'waiting' as const } }
];

describe('the spaces to join', () => {
  it('offers to ask, to ask again once refused, and only to take back while a request waits, and nothing once it closed with its space', () => {
    expect(joinableRows(label, { address: 'claire@acme.example', spaces }).map(row => [row.text, row.standingText, row.waiting, row.actionName])).toEqual([
      ['checkout', null, null, 'ui.join.askFor checkout'],
      ['livraison', 'ui.join.refused', null, 'ui.join.againFor livraison'],
      ['logistique', 'ui.join.closed', null, null],
      ['Équipe Paiements · paiements', 'ui.join.waiting', 'r2', 'ui.join.withdrawFor Équipe Paiements · paiements']
    ]);
  });

  it('says that an answer came once one request no longer waits, whatever the others do', () => {
    const asked = (...standings: ('waiting' | 'refused' | null)[]) => ({
      address: 'a@b', spaces: standings.map((standing, at) => ({ space: `s${at}`, displayName: null, request: standing && { id: `r${at}`, standing } }))
    });
    expect(answeredSince(asked('waiting', 'waiting'), asked('waiting', 'waiting'))).toBe(false);
    expect(answeredSince(asked('waiting', 'waiting'), asked('refused', 'waiting'))).toBe(true);
    expect(answeredSince(asked('waiting', 'waiting'), asked('waiting'))).toBe(true);
    expect(answeredSince(asked('refused', 'waiting'), asked('refused', 'waiting'))).toBe(false);
  });

  it('says whether an answer is awaited', () => {
    expect(someWaiting({ address: 'a@b', spaces })).toBe(true);
    expect(someWaiting({ address: 'a@b', spaces: spaces.slice(0, 3) })).toBe(false);
  });
});
