import { describe, expect, it } from 'vitest';
import type { ProposedApiContract } from '../../shared/kernel/foundry';
import { contractFacts, operationBlocks } from './proposedContract';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');
// Instants written in the time of the machine that runs the tests, as the person's browser reads them.
const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

const loyaltyPoints: ProposedApiContract = {
  name: 'loyalty-points',
  version: '0.1.0',
  owner: { kind: 'team', teams: ['loyalty-team'] },
  proposedContract: { state: 'inReview', at: local(2026, 12, 4, 9, 30) },
  operations: [
    { method: 'POST', path: '/points', fields: [
      { place: 'request', path: 'customerId', required: true, types: ['string'] },
      { place: 'response 201', path: 'balance', required: false, types: ['integer', 'null'] }] },
    { method: 'GET', path: '/points/{customerId}', fields: [] }]
};

const none: ProposedApiContract = { name: null, version: null, owner: null, proposedContract: null, operations: [] };

describe('proposedContract', () => {
  it.each([
    [loyaltyPoints, { version: 'v0.1.0', owner: 'loyalty-team', review: 'ui.catalogue.proposal.inReview|2026-12-04', rejected: false }],
    [{ ...loyaltyPoints, proposedContract: { state: 'accepted' as const, at: local(2026, 12, 5, 11, 0) } },
      { version: 'v0.1.0', owner: 'loyalty-team', review: 'ui.catalogue.proposal.accepted|2026-12-05', rejected: false }],
    [{ ...loyaltyPoints, proposedContract: { state: 'rejected' as const, at: local(2026, 12, 6, 16, 45) } },
      { version: 'v0.1.0', owner: 'loyalty-team', review: 'ui.catalogue.proposal.rejected|2026-12-06', rejected: true }],
    [{ ...loyaltyPoints, proposedContract: { state: 'rejected' as const, at: 'not a date' } },
      { version: 'v0.1.0', owner: 'loyalty-team', review: 'ui.catalogue.proposal.rejected|', rejected: true }]
  ])('writes the version, the team and the dated review of %j', (contract, facts) => {
    expect(contractFacts(label, contract)).toEqual(facts);
  });

  it.each([
    [none],
    [{ ...loyaltyPoints, version: null }],
    [{ ...loyaltyPoints, owner: null }],
    [{ ...loyaltyPoints, proposedContract: null }],
    [{ name: null, version: null, operations: [] }]
  ])('writes nothing of a name the catalogue does not hold without contract %j', contract => {
    expect(contractFacts(label, contract)).toBeNull();
  });

  it('writes its shape, one block per operation in Foundry\'s order, each field with its place, whether it is required and its types', () => {
    expect(operationBlocks(label, loyaltyPoints.operations)).toEqual([
      { key: 'POST /points', operation: 'POST /points', fields: [
        { key: 'request customerId', path: 'customerId', place: 'request', required: 'ui.proposedContract.required.yes', types: 'string' },
        { key: 'response 201 balance', path: 'balance', place: 'response 201', required: 'ui.proposedContract.required.no', types: 'integer, null' }] },
      { key: 'GET /points/{customerId}', operation: 'GET /points/{customerId}', fields: [] }]);
    expect(operationBlocks(label, [])).toEqual([]);
  });
});
