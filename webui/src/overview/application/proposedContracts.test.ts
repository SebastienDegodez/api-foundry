import { describe, expect, it } from 'vitest';
import type { ProposedContract, ProposedContractEntry } from '../../shared/kernel/foundry';
import { dayAndHour, decidable, entryOf, fieldText, operationCount, proposedOn, stateText, withDecided } from './proposedContracts';

const label = (key: string, ...parameters: unknown[]) => `[${key}${parameters.map(parameter => ` ${String(parameter)}`).join('')}]`;
const pending: ProposedContractEntry = {
  id: 'b6f1d1c0', flow: 'payment-webhooks', proposedAt: '2026-12-09T10:00:00Z', operations: 3, state: 'pending', decidedBy: null, decidedAt: null
};

describe('the proposed contracts zone of the overview (FR-107)', () => {
  it('writes the day and the hour of an instant in UTC, nothing when unreadable', () => {
    expect(dayAndHour('2026-12-11T15:20:00+01:00')).toEqual(['2026-12-11', '14:20']);
    expect(dayAndHour('not a date')).toEqual(['', '']);
    expect(dayAndHour(null)).toEqual(['', '']);
  });

  it('says when the contract was proposed and how many operations it has', () => {
    expect(proposedOn(label, pending)).toBe('[ui.overview.proposedContracts.proposedOn 2026-12-09 10:00]');
    expect(operationCount(label, 1)).toBe('[ui.overview.proposedContracts.operations.one 1]');
    expect(operationCount(label, 3)).toBe('[ui.overview.proposedContracts.operations.many 3]');
  });

  it('writes the state, with who decided and when once decided', () => {
    expect(stateText(label, pending)).toBe('[ui.overview.proposedContracts.pending]');
    expect(stateText(label, { state: 'accepted', decidedBy: 'Inès', decidedAt: '2026-12-11T14:20:00Z' }))
      .toBe('[ui.overview.proposedContracts.acceptedBy Inès 2026-12-11 14:20]');
    expect(stateText(label, { state: 'rejected', decidedBy: 'Inès', decidedAt: '2026-12-11T14:25:00Z' }))
      .toBe('[ui.overview.proposedContracts.rejectedBy Inès 2026-12-11 14:25]');
  });

  it('lets a person decide only a pending contract', () => {
    expect([decidable(pending), decidable({ state: 'accepted' }), decidable({ state: 'rejected' })]).toEqual([true, false, false]);
  });

  it('writes a field with its place, its path, whether it is required and the types seen', () => {
    expect(fieldText(label, { place: 'body', path: 'amount', required: true, types: ['integer', 'string'] }))
      .toBe('body amount · [ui.overview.proposedContracts.required] · integer | string');
    expect(fieldText(label, { place: 'query', path: 'page', required: false, types: [] }))
      .toBe('query page · [ui.overview.proposedContracts.optional]');
  });

  it('replaces the row of the decided contract with the answer of the command, and only that row', () => {
    const other = { ...pending, id: 'a0', flow: 'refunds' };
    const decided: ProposedContract = {
      ...pending, state: 'accepted', decidedBy: 'Inès', decidedAt: '2026-12-11T14:20:00Z', document: 'openapi: 3.0.3',
      operations: [{ method: 'POST', path: '/webhooks/payments', calls: 12, fields: [] }]
    };
    expect(entryOf(decided)).toEqual({
      id: 'b6f1d1c0', flow: 'payment-webhooks', proposedAt: '2026-12-09T10:00:00Z', operations: 1,
      state: 'accepted', decidedBy: 'Inès', decidedAt: '2026-12-11T14:20:00Z'
    });
    expect(withDecided([other, pending], decided)).toEqual([other, entryOf(decided)]);
  });
});
