import { describe, expect, it } from 'vitest';
import type { ContractEvolution } from '../../shared/kernel/foundry';
import { aContractEvolution } from '../../testing/fakeFoundryApi';
import { labelOf } from '../../shared/kernel/labels';
import { evolutionRows, inReview, sentEvolutionRows, withDecidedEvolution } from './contractEvolutions';

const labels = {
  'ui.overview.contractEvolutions.by': '{0}, of {1}, with {2}',
  'ui.overview.contractEvolutions.read.one': 'Read the change', 'ui.overview.contractEvolutions.read.many': 'Read the {0} changes',
  'ui.overview.contractEvolutions.fromLine': 'From line {0}',
  'ui.overview.proposedContracts.proposedOn': 'proposed on {0} at {1}',
  'ui.overview.contractEvolutions.acceptedBy': 'Accepted by {0}, of {1}, on {2} at {3}',
  'ui.overview.contractEvolutions.rejectedBy': 'Rejected by {0}, of {1}, on {2} at {3}',
  'ui.overview.contractEvolutions.rejection': 'Reason: {0}',
  'ui.overview.sentEvolutions.by': '{0}, with {1}', 'ui.overview.sentEvolutions.inReview': 'In review',
  'ui.overview.sentEvolutions.pullRequestOpened': 'Accepted', 'ui.overview.sentEvolutions.rejected': 'Rejected'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
const evolution: ContractEvolution = {
  ...aContractEvolution(),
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
      ] }],
      decided: null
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

  const decision = { decidedBy: 'Inès', decidedByTeamSpace: 'payments-team', decidedAt: '2027-01-12T14:20:00Z' };
  const accepted: ContractEvolution = { ...evolution, ...decision, state: 'pullRequestOpened', pullRequest: 'https://github.com/payments/apis/pull/42' };
  const rejected: ContractEvolution = { ...evolution, ...decision, id: 'e2', state: 'rejected', rejectionReason: 'another API does it' };

  it('say who accepted one, for which team, when, and its pull request (#551 AC-01)', () => {
    expect(evolutionRows(label, [accepted])[0]?.decided).toEqual({
      text: 'Accepted by Inès, of payments-team, on 2027-01-12 at 14:20', rejection: null, pullRequest: 'https://github.com/payments/apis/pull/42'
    });
  });

  it('say who rejected one, and why when a reason was given (#551 AC-02)', () => {
    const rows = evolutionRows(label, [rejected, { ...rejected, rejectionReason: null }]);
    expect(rows.map(row => row.decided)).toEqual([
      { text: 'Rejected by Inès, of payments-team, on 2027-01-12 at 14:20', rejection: 'Reason: another API does it', pullRequest: null },
      { text: 'Rejected by Inès, of payments-team, on 2027-01-12 at 14:20', rejection: null, pullRequest: null }
    ]);
  });

  it('link no pull request outside https', () => {
    const unsafe = { ...accepted, pullRequest: 'javascript:alert(1)' };
    expect(evolutionRows(label, [unsafe])[0]?.decided?.pullRequest).toBeNull();
    expect(sentEvolutionRows(label, [unsafe])[0]?.pullRequest).toBeNull();
  });

  it('wait for the team only while in review', () => {
    expect([evolution, accepted, rejected].map(inReview)).toEqual([true, false, false]);
  });

  it('take the decision Foundry answered in place of the one it decides, the others untouched', () => {
    const other = { ...evolution, id: 'e3' };
    expect(withDecidedEvolution([other, evolution], accepted)).toEqual([other, accepted]);
  });

  it('tell the team whose agent proposed them what became of each, without the reason of a rejection (#551 AC-04)', () => {
    const rows = sentEvolutionRows(label, [evolution, accepted, rejected]);
    expect(rows[0]).toEqual({
      key: 'e1', api: 'acme-payments 2.3.0', by: 'Karim, with claude-code', proposed: 'proposed on 2027-01-12 at 09:00',
      reason: 'checkout has to refund the double debits', state: 'In review', pullRequest: null
    });
    expect(rows.slice(1).map(row => [row.state, row.pullRequest])).toEqual([['Accepted', 'https://github.com/payments/apis/pull/42'], ['Rejected', null]]);
    expect(JSON.stringify(rows)).not.toContain('another API does it');
  });
});
