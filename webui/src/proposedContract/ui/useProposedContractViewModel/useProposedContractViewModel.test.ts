import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ProposedApiContract } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useProposedContractViewModel, type ProposedContractViewModelInput } from './useProposedContractViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.catalogue.proposal.inReview': 'contrat proposé : en revue depuis le {0}',
  'ui.catalogue.proposal.rejected': 'contrat proposé : rejeté le {0}',
  'ui.proposedContract.none': 'Le catalogue ne tient aucun contrat proposé pour cette API.',
  'ui.proposedContract.required.yes': 'oui',
  'ui.proposedContract.required.no': 'non'
};

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

const loyaltyPoints: ProposedApiContract = {
  name: 'loyalty-points',
  version: '0.1.0',
  owner: { kind: 'team', teams: ['loyalty-team'] },
  proposedContract: { state: 'inReview', at: local(2026, 12, 4, 9, 30) },
  operations: [{ method: 'POST', path: '/points', fields: [
    { place: 'request', path: 'customerId', required: true, types: ['string'] },
    { place: 'request', path: 'points', required: true, types: ['integer'] },
    { place: 'response 201', path: 'balance', required: true, types: ['integer'] }] }]
};

const none: ProposedApiContract = { name: null, version: null, owner: null, proposedContract: null, operations: [] };

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const onBack = vi.fn();
  const api = fakeFoundryApi({ proposedApiContract: async () => loyaltyPoints, ...overrides });
  const hook = renderHook((props: Partial<ProposedContractViewModelInput>) =>
    useProposedContractViewModel({ api, name: 'loyalty-points', labels, onRefusal, onBack, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal, onBack };
}

describe('useProposedContractViewModel', () => {
  it('shows only the name until Foundry answers', () => {
    const hook = setup({ proposedApiContract: () => new Promise(() => {}) });
    expect([hook.result.current.name, hook.result.current.facts, hook.result.current.operations, hook.result.current.empty])
      .toEqual(['loyalty-points', null, null, null]);
    hook.unmount();
  });

  it('reads the proposed contract of the API by its name: its version, its team, the dated review and its shape', async () => {
    const proposedApiContract = vi.fn(async () => loyaltyPoints);
    const hook = setup({ proposedApiContract });
    await waitFor(() => expect(hook.result.current.facts).not.toBeNull());
    expect(proposedApiContract).toHaveBeenCalledWith('loyalty-points');
    expect(hook.result.current.facts).toEqual({ version: 'v0.1.0', owner: 'loyalty-team', review: 'contrat proposé : en revue depuis le 2026-12-04', rejected: false });
    expect(hook.result.current.operations?.map(operation => [operation.operation, operation.fields.map(field => [field.path, field.place, field.required, field.types])]))
      .toEqual([['POST /points', [['customerId', 'request', 'oui', 'string'], ['points', 'request', 'oui', 'integer'], ['balance', 'response 201', 'oui', 'integer']]]]);
    expect(hook.result.current.empty).toBeNull();
    hook.unmount();
  });

  it('says that the catalogue holds no proposed contract for a name it does not hold without contract', async () => {
    const hook = setup({ proposedApiContract: async () => none });
    await waitFor(() => expect(hook.result.current.empty).toBe('Le catalogue ne tient aucun contrat proposé pour cette API.'));
    expect([hook.result.current.facts, hook.result.current.operations]).toEqual([null, null]);
    hook.unmount();
  });

  it('goes back to the catalogue', () => {
    const hook = setup();
    hook.result.current.back();
    expect(hook.onBack).toHaveBeenCalled();
    hook.unmount();
  });

  it('reports the refusal of the reading to the shell', async () => {
    const refusal = new FoundryRefusal('Sign in', 'NotSignedIn');
    const hook = setup({ proposedApiContract: async () => { throw refusal; } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'Sign in', reason: 'NotSignedIn' })));
    expect(hook.result.current.facts).toBeNull();
    hook.unmount();
  });

  it('ignores an answer that comes after the screen was left', async () => {
    const late = deferred<ProposedApiContract>();
    const refused = deferred<ProposedApiContract>();
    const hook = setup({ proposedApiContract: () => late.promise });
    const other = setup({ proposedApiContract: () => refused.promise });
    hook.unmount();
    other.unmount();
    late.resolve(loyaltyPoints);
    refused.reject(new Error('late'));
    await Promise.resolve();
    expect(hook.result.current.facts).toBeNull();
    expect(other.onRefusal).not.toHaveBeenCalled();
  });

  it('starts again for another API and drops the answer of the first', async () => {
    const first = deferred<ProposedApiContract>();
    const proposedApiContract = vi.fn((name: string) => (name === 'loyalty-points' ? first.promise : Promise.resolve(none)));
    const hook = setup({ proposedApiContract });
    hook.rerender({ name: 'stock-sync' });
    await waitFor(() => expect(hook.result.current.empty).not.toBeNull());
    expect(proposedApiContract).toHaveBeenLastCalledWith('stock-sync');
    await act(async () => {
      first.resolve(loyaltyPoints);
    });
    expect([hook.result.current.name, hook.result.current.facts]).toEqual(['stock-sync', null]);
    hook.unmount();
  });
});
