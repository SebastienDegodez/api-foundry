import { describe, expect, it } from 'vitest';
import type { ContractEvolution } from '../../shared/kernel/foundry';
import { labelOf } from '../../shared/kernel/labels';
import { evolutionRows } from './contractEvolutions';

const labels = {
  'ui.overview.contractEvolutions.by': '{0}, of {1}, with {2}',
  'ui.overview.contractEvolutions.read.one': 'Read the change', 'ui.overview.contractEvolutions.read.many': 'Read the {0} changes',
  'ui.overview.contractEvolutions.fromLine': 'From line {0}',
  'ui.overview.proposedContracts.proposedOn': 'proposed on {0} at {1}'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
const evolution: ContractEvolution = {
  id: 'e1', api: 'acme-payments', version: '2.3.0', proposedAt: '2027-01-12T09:00:00Z', teamSpace: 'checkout-team', person: 'Karim', agent: 'claude-code',
  reason: 'checkout has to refund the double debits',
  changes: [{ line: 11, lines: [
    { kind: 'UNCHANGED', text: '  type: string' }, { kind: 'REMOVED', text: '  enum: [FRAUD]' }, { kind: 'ADDED', text: '  enum: [FRAUD, DUPLICATE]' }
  ] }]
};

describe('the changes of contracts agents propose', () => {
  it('say the API, who proposes, when, why, and each line that changes', () => {
    expect(evolutionRows(label, [evolution])).toEqual([{
      key: 'e1', api: 'acme-payments 2.3.0', by: 'Karim, of checkout-team, with claude-code', proposed: 'proposed on 2027-01-12 at 09:00',
      reason: 'checkout has to refund the double debits', read: 'Read the change',
      changes: [{ key: 0, from: 'From line 11', lines: [
        { key: 0, kind: 'unchanged', text: '    type: string' }, { key: 1, kind: 'removed', text: '-   enum: [FRAUD]' }, { key: 2, kind: 'added', text: '+   enum: [FRAUD, DUPLICATE]' }
      ] }]
    }]);
  });

  it('count their passages', () => {
    const [row] = evolutionRows(label, [{ ...evolution, changes: [...evolution.changes, { line: 40, lines: [] }] }]);
    expect([row?.read, row?.changes.map(change => change.from)]).toEqual(['Read the 2 changes', ['From line 11', 'From line 40']]);
  });

  it('show the characters that would make a text read otherwise than it is', () => {
    const [row] = evolutionRows(label, [{ ...evolution, reason: 'safe\u202Eevil', changes: [{ line: 1, lines: [{ kind: 'ADDED', text: 'admin\u200B: \u2066no' }] }] }]);
    expect([row?.reason, row?.changes[0]?.lines[0]?.text]).toEqual(['safe[U+202E]evil', '+ admin[U+200B]: [U+2066]no']);
  });
});
