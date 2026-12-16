import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type MockAnswer, type OperationTrial, type TryableExample } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useTryOnMockViewModel, type TryOnMockViewModelInput } from './useTryOnMockViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.operations.try.choice': '{0} · {1}',
  'ui.operations.try.answerTyped': '{0} · {1}',
  'ui.operations.try.unreachable': 'mock injoignable',
  'ui.operations.examples.nominal': 'nominal',
  'ui.operations.examples.error': 'erreur {0}',
  'ui.refusal.ExampleNotTryable': 'l\'exemple {2} de {1} n\'est pas proposé à l\'essai'
};

const nominal: TryableExample = {
  example: 'remboursement-nominal', kind: 'nominal', status: '201',
  request: { method: 'POST', path: '/refunds', query: '', headers: {}, body: '{"amount":4990,"currency":"EUR"}' }
};
const unknownCurrency: TryableExample = {
  example: 'devise-inconnue', kind: 'error', status: '422',
  request: { method: 'POST', path: '/refunds', query: '', headers: {}, body: '{"amount":4990,"currency":"XYZ"}' }
};
const trial: OperationTrial = { target: 'http://microcks.acme.test/rest/acme-payments/2.3.0', examples: [nominal, unknownCurrency] };
const created: MockAnswer = { status: 201, mediaType: 'application/json', body: '{"id":"rf_1042","status":"pending"}' };

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>(done => { resolve = done; });
  return { promise, resolve };
}

function setup(tryExample: TryOnMockViewModelInput['api']['tryExample'] = async () => created, input: Partial<TryOnMockViewModelInput> = {}) {
  const api = fakeFoundryApi({ tryExample });
  return renderHook((props: Partial<TryOnMockViewModelInput>) =>
    useTryOnMockViewModel({ api, name: 'acme-payments', operation: 'refunds.create', trial, labels, ...input, ...props }), { initialProps: {} });
}

describe('useTryOnMockViewModel', () => {
  it('offers the trial closed, its one target the address of the mock, the reviewed examples, the first chosen and its request read only', () => {
    const hook = setup();
    const vm = hook.result.current;
    expect([vm.offered, vm.open, vm.target, vm.chosen]).toEqual([true, false, 'http://microcks.acme.test/rest/acme-payments/2.3.0', 'remboursement-nominal']);
    expect(vm.choices).toEqual([{ name: 'remboursement-nominal', text: 'remboursement-nominal · nominal' }, { name: 'devise-inconnue', text: 'devise-inconnue · erreur 422' }]);
    expect(vm.request).toBe('POST /refunds\n\n{"amount":4990,"currency":"EUR"}');
    expect([vm.answer, vm.unreachable, vm.refusal, vm.sending]).toEqual([null, null, null, false]);
    act(() => hook.result.current.toggle());
    expect(hook.result.current.open).toBe(true);
  });

  it('offers no trial when Foundry knows no address of Microcks, nor before an operation is shown', () => {
    expect(setup(undefined, { trial: null }).result.current).toMatchObject({ offered: false, target: null, choices: [], chosen: null, request: null });
    expect(setup(undefined, { operation: null }).result.current.offered).toBe(false);
  });

  it('sends the example chosen by its name and shows the answer of the mock as it is, whatever its status', async () => {
    const tryExample = vi.fn(async () => ({ status: 422, mediaType: 'application/json', body: '{"error":"unsupported_currency"}' }));
    const hook = setup(tryExample);
    act(() => hook.result.current.choose('devise-inconnue'));
    expect(hook.result.current.request).toBe('POST /refunds\n\n{"amount":4990,"currency":"XYZ"}');
    act(() => hook.result.current.send());
    expect(hook.result.current.sending).toBe(true);
    await waitFor(() => expect(hook.result.current.answer).toEqual({ status: '422 · application/json', body: '{"error":"unsupported_currency"}' }));
    expect(tryExample).toHaveBeenCalledWith('acme-payments', 'refunds.create', 'devise-inconnue');
    expect([hook.result.current.sending, hook.result.current.unreachable]).toEqual([false, null]);
  });

  it('says « mock injoignable » and shows no answer when the mock does not answer', async () => {
    const hook = setup(async () => 'unreachable');
    act(() => hook.result.current.send());
    await waitFor(() => expect(hook.result.current.unreachable).toBe('mock injoignable'));
    expect([hook.result.current.answer, hook.result.current.refusal]).toEqual([null, null]);
  });

  it('says a refusal of Foundry in the panel, written again from its reason', async () => {
    const hook = setup(async () => { throw new FoundryRefusal('not offered', 'ExampleNotTryable', ['acme-payments', 'refunds.create', 'remboursement-nominal']); });
    act(() => hook.result.current.send());
    await waitFor(() => expect(hook.result.current.refusal).toBe('l\'exemple remboursement-nominal de refunds.create n\'est pas proposé à l\'essai'));
    expect([hook.result.current.answer, hook.result.current.unreachable]).toEqual([null, null]);
  });

  it('drops an answer that arrives after another example was chosen', async () => {
    const late = deferred<MockAnswer | 'unreachable'>();
    const hook = setup(() => late.promise);
    act(() => hook.result.current.send());
    act(() => hook.result.current.choose('devise-inconnue'));
    await act(async () => late.resolve(created));
    expect([hook.result.current.chosen, hook.result.current.answer, hook.result.current.sending]).toEqual(['devise-inconnue', null, false]);
  });

  it('drops an answer that arrives after another operation was shown, which starts its trial closed', async () => {
    const late = deferred<MockAnswer | 'unreachable'>();
    const hook = setup(() => late.promise);
    act(() => hook.result.current.toggle());
    act(() => hook.result.current.send());
    hook.rerender({ operation: 'refunds.get' });
    await act(async () => late.resolve(created));
    expect([hook.result.current.open, hook.result.current.answer, hook.result.current.sending]).toEqual([false, null, false]);
  });
});
