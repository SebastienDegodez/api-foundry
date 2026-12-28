import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type MockAnswer, type OperationTrial } from '../../../shared/kernel/foundry';
import { aMockAnswer, anOperationTrial } from '../../../testing/fakeFoundryApi';
import { useTryOnMockViewModel, type TryOnMockViewModelInput } from './useTryOnMockViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.operations.examples.nominal': 'nominal',
  'ui.operations.examples.error': 'erreur {0}',
  'ui.operations.try.status': 'statut {0}',
  'ui.operations.try.group.body': 'Corps',
  'ui.operations.try.expected.integer': '{0} : un nombre entier est attendu',
  'ui.refusal.ExampleNotTryable': "L'opération {1} de {0} ne propose pas l'essai de l'exemple {2}"
};

// refunds.create with « remboursement-nominal » (EUR) and « devise-inconnue » (XYZ), both reviewed.
const trial: OperationTrial = anOperationTrial({ examples: [
  ...anOperationTrial().examples,
  { example: 'devise-inconnue', kind: 'error', status: '422',
    request: { method: 'POST', path: '/refunds', query: '', headers: { 'Content-Type': 'application/json' }, body: '{"paymentId":"pay_31Fz9c","amount":4990,"currency":"XYZ"}' } }
] });

const noRules = { values: [], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null };
const contract = { key: 'POST /refunds', fields: [
  { name: 'amount', place: 'body', type: { kind: 'integer', items: null, format: null, unit: 'centimes' }, required: true, rules: noRules },
  { name: 'currency', place: 'body', type: { kind: 'string', items: null, format: null, unit: null }, required: true, rules: noRules }
] };

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>(done => { resolve = done; });
  return { promise, resolve };
}

function setup(tryExample: TryOnMockViewModelInput['api']['tryExample'], input: Partial<TryOnMockViewModelInput> = {}) {
  const onClose = vi.fn();
  const hook = renderHook(() => useTryOnMockViewModel({ api: { tryExample }, name: 'acme-payments', operation: 'refunds.create', trial, contract, labels, onClose, ...input }));
  return { ...hook, onClose };
}

describe('useTryOnMockViewModel', () => {
  it('shows the one target, the reviewed examples, the first chosen, and its request read only, before any trial', () => {
    const hook = setup(async () => aMockAnswer());
    const vm = hook.result.current;
    expect([vm.target, vm.chosen, vm.answer, vm.unreachable, vm.sending]).toEqual(['https://microcks.acme.internal/rest/acme-payments/2.3.0', 'remboursement-nominal', null, false, false]);
    expect(vm.choices).toEqual([{ name: 'remboursement-nominal', kind: 'nominal' }, { name: 'devise-inconnue', kind: 'erreur 422' }]);
    expect(vm.request).toBe('POST /refunds\nContent-Type: application/json\n\n{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}');
    hook.unmount();
  });

  it('sends the example chosen and shows the answer of the mock as it is, whatever its status', async () => {
    const tryExample = vi.fn(async (_name: string, _operation: string, example: string): Promise<MockAnswer> =>
      example === 'devise-inconnue' ? aMockAnswer({ status: 422, body: '{"error":"unsupported_currency"}' }) : aMockAnswer());
    const hook = setup(tryExample);
    act(() => hook.result.current.send());
    await waitFor(() => expect(hook.result.current.answer).toEqual({ status: 'statut 201', mediaType: 'application/json', body: '{"id":"rf_1042","status":"pending"}' }));
    act(() => hook.result.current.choose('devise-inconnue'));
    expect([hook.result.current.answer, hook.result.current.request?.endsWith('"currency":"XYZ"}')]).toEqual([null, true]);
    act(() => hook.result.current.send());
    await waitFor(() => expect(hook.result.current.answer?.body).toBe('{"error":"unsupported_currency"}'));
    expect(hook.result.current.answer?.status).toBe('statut 422');
    expect(tryExample.mock.calls).toEqual([['acme-payments', 'refunds.create', 'remboursement-nominal'], ['acme-payments', 'refunds.create', 'devise-inconnue']]);
    hook.unmount();
  });

  it('shows « mock injoignable » and no answer when the mock does not answer', async () => {
    const hook = setup(async () => 'unreachable');
    act(() => hook.result.current.send());
    await waitFor(() => expect(hook.result.current.unreachable).toBe(true));
    expect([hook.result.current.answer, hook.result.current.refusal, hook.result.current.sending]).toEqual([null, null, false]);
    hook.unmount();
  });

  it('says a refusal of Foundry in the panel, in the language of the page', async () => {
    const hook = setup(async () => { throw new FoundryRefusal('refused', 'ExampleNotTryable', ['acme-payments', 'refunds.create', 'remboursement-nominal']); });
    act(() => hook.result.current.send());
    await waitFor(() => expect(hook.result.current.refusal).toBe("L'opération refunds.create de acme-payments ne propose pas l'essai de l'exemple remboursement-nominal"));
    expect([hook.result.current.answer, hook.result.current.unreachable]).toEqual([null, false]);
    hook.unmount();
  });

  it('drops an answer that arrives after another example was chosen', async () => {
    const late = deferred<MockAnswer>();
    const hook = setup(() => late.promise);
    act(() => hook.result.current.send());
    expect(hook.result.current.sending).toBe(true);
    act(() => hook.result.current.choose('devise-inconnue'));
    await act(async () => late.resolve(aMockAnswer()));
    expect([hook.result.current.answer, hook.result.current.sending, hook.result.current.chosen]).toEqual([null, false, 'devise-inconnue']);
    hook.unmount();
  });

  it('sends the values the person changed, says what the contract expects without stopping them, and goes back to the example', async () => {
    const tryExample = vi.fn(async () => aMockAnswer({ status: 422, body: '{"error":"unsupported_currency"}' }));
    const hook = setup(tryExample);
    const body = () => hook.result.current.values.find(({ place }) => place === 'body')!;
    expect([body().title, body().values.map(({ name, value }) => [name, value]), hook.result.current.changed])
      .toEqual(['Corps', [['paymentId', 'pay_31Fz9c'], ['amount', '4990'], ['currency', 'EUR']], false]);

    act(() => hook.result.current.change('body:2', 'XYZ'));
    act(() => hook.result.current.change('body:1', 'abc'));
    expect(body().values.map(({ departure }) => departure)).toEqual([null, 'amount : un nombre entier est attendu', null]);
    const written = '{"paymentId":"pay_31Fz9c","amount":"abc","currency":"XYZ"}';
    expect([hook.result.current.changed, hook.result.current.request?.endsWith(written)]).toEqual([true, true]);

    act(() => hook.result.current.send());
    await waitFor(() => expect(hook.result.current.answer?.body).toBe('{"error":"unsupported_currency"}'));
    expect(tryExample.mock.calls).toEqual([['acme-payments', 'refunds.create', 'remboursement-nominal', { body: written }]]);

    act(() => hook.result.current.reset());
    expect([hook.result.current.changed, hook.result.current.answer, hook.result.current.request?.endsWith('"amount":4990,"currency":"EUR"}')]).toEqual([false, null, true]);
    hook.unmount();
  });

  it('forgets the values changed when another example is chosen, and drops an answer to the request before the last change', async () => {
    const late = deferred<MockAnswer>();
    const hook = setup(() => late.promise);
    act(() => hook.result.current.send());
    act(() => hook.result.current.change('body:1', '1'));
    await act(async () => late.resolve(aMockAnswer()));
    expect([hook.result.current.answer, hook.result.current.sending]).toEqual([null, false]);
    act(() => hook.result.current.choose('devise-inconnue'));
    expect(hook.result.current.changed).toBe(false);
    hook.unmount();
  });

  it('writes in several lines a text that holds line breaks, even once they are gone', () => {
    const [example] = trial.examples;
    const hook = setup(async () => aMockAnswer(), { trial: anOperationTrial({ examples: [{ ...example!, request: { ...example!.request, body: '{"note":"a\\nb","currency":"EUR"}' } }] }) });
    const several = () => hook.result.current.values.find(({ place }) => place === 'body')!.values.map(value => value.several);
    expect(several()).toEqual([true, false]);
    act(() => hook.result.current.change('body:0', 'ab'));
    expect(several()).toEqual([true, false]);
    hook.unmount();
  });

  it('offers nothing to send when Foundry kept no reviewed example to try, and closes on demand', () => {
    const tryExample = vi.fn(async () => aMockAnswer());
    const hook = setup(tryExample, { trial: anOperationTrial({ examples: [] }) });
    act(() => hook.result.current.send());
    expect([hook.result.current.choices, hook.result.current.chosen, hook.result.current.request]).toEqual([[], null, null]);
    expect(tryExample).not.toHaveBeenCalled();
    act(() => hook.result.current.close());
    expect(hook.onClose).toHaveBeenCalled();
    hook.unmount();
  });
});
