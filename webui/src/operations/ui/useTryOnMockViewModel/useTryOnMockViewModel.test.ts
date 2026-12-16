import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type MockAnswer, type OperationTrial } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useTryOnMockViewModel, type TryOnMockViewModelInput } from './useTryOnMockViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.operations.examples.nominal': 'nominal',
  'ui.operations.examples.error': 'erreur {0}',
  'ui.operations.try.status': 'Statut {0}',
  'ui.operations.try.unreachable': 'mock injoignable',
  'ui.refusal.ExampleNotTryable': 'L\'exemple {2} de {1} ne peut être essayé'
};

const body = (currency: string) => `{"paymentId":"pay_31Fz9c","amount":4990,"currency":"${currency}"}`;

const trial: OperationTrial = {
  target: 'https://microcks.acme.internal/rest/acme-payments/2.3.0',
  examples: [
    { example: 'remboursement-nominal', kind: 'nominal', status: '201',
      request: { method: 'POST', path: '/refunds', query: '', headers: { 'Content-Type': 'application/json' }, body: body('EUR') } },
    { example: 'devise-inconnue', kind: 'error', status: '422',
      request: { method: 'POST', path: '/refunds', query: '', headers: { 'Content-Type': 'application/json' }, body: body('XYZ') } }
  ]
};

const created: MockAnswer = { status: 201, mediaType: 'application/json', body: '{"id":"rf_1042","status":"pending"}' };
const refused: MockAnswer = { status: 422, mediaType: 'application/json', body: '{"error":"unsupported_currency"}' };

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>(done => { resolve = done; });
  return { promise, resolve };
}

function setup(tryExample: TryOnMockViewModelInput['api']['tryExample'], input: Partial<TryOnMockViewModelInput> = {}) {
  const api = fakeFoundryApi({ tryExample });
  return renderHook((props: Partial<TryOnMockViewModelInput>) =>
    useTryOnMockViewModel({ api, name: 'acme-payments', operation: 'refunds.create', trial, labels, ...input, ...props }), { initialProps: {} });
}

describe('useTryOnMockViewModel', () => {
  it('pre-fills the trial with the first reviewed example, its one target and its request read only, before anything is sent', () => {
    const tryExample = vi.fn(async () => created);
    const hook = setup(tryExample);

    expect(hook.result.current.target).toBe('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    expect(hook.result.current.choices.map(choice => [choice.name, choice.kind, choice.chosen]))
      .toEqual([['remboursement-nominal', 'nominal', true], ['devise-inconnue', 'erreur 422', false]]);
    expect(hook.result.current.request).toBe(`POST /refunds\nContent-Type: application/json\n\n${body('EUR')}`);
    expect([hook.result.current.sending, hook.result.current.answer, hook.result.current.unreachable]).toEqual([false, null, null]);
    expect(tryExample).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('offers no way to change the target or the request: it chooses an example and sends it, nothing else', () => {
    const hook = setup(vi.fn(async () => created));

    const actions = Object.entries(hook.result.current).filter(([, value]) => typeof value === 'function').map(([key]) => key);

    expect(actions.sort()).toEqual(['choose', 'label', 'send']);
    hook.unmount();
  });

  it('sends the example chosen by its names only, then shows the answer of the mock as it is', async () => {
    const answered = deferred<MockAnswer>();
    const tryExample = vi.fn(() => answered.promise);
    const hook = setup(tryExample);

    act(() => hook.result.current.send());
    expect(hook.result.current.sending).toBe(true);
    await act(async () => answered.resolve(created));

    expect(tryExample).toHaveBeenCalledWith('acme-payments', 'refunds.create', 'remboursement-nominal');
    expect(hook.result.current.sending).toBe(false);
    expect(hook.result.current.answer).toEqual({ status: 'Statut 201', mediaType: 'application/json', body: '{"id":"rf_1042","status":"pending"}', failed: false });
    expect(hook.result.current.unreachable).toBeNull();
    hook.unmount();
  });

  it('shows the error the mock answered as it is, whatever its status', async () => {
    const tryExample = vi.fn(async () => refused);
    const hook = setup(tryExample);

    act(() => hook.result.current.choose('devise-inconnue'));
    expect(hook.result.current.request).toBe(`POST /refunds\nContent-Type: application/json\n\n${body('XYZ')}`);
    act(() => hook.result.current.send());

    await waitFor(() => expect(hook.result.current.answer).not.toBeNull());
    expect(tryExample).toHaveBeenCalledWith('acme-payments', 'refunds.create', 'devise-inconnue');
    expect(hook.result.current.answer).toEqual({ status: 'Statut 422', mediaType: 'application/json', body: '{"error":"unsupported_currency"}', failed: true });
    hook.unmount();
  });

  it('says « mock injoignable » and shows no answer when the mock does not answer', async () => {
    const hook = setup(vi.fn(async () => 'unreachable' as const));

    act(() => hook.result.current.send());

    await waitFor(() => expect(hook.result.current.unreachable).toBe('mock injoignable'));
    expect(hook.result.current.answer).toBeNull();
    expect(hook.result.current.sending).toBe(false);
    hook.unmount();
  });

  it('drops an answer that arrives after another example was chosen', async () => {
    const late = deferred<MockAnswer>();
    const hook = setup(vi.fn(() => late.promise));

    act(() => hook.result.current.send());
    act(() => hook.result.current.choose('devise-inconnue'));
    await act(async () => late.resolve(created));

    expect([hook.result.current.answer, hook.result.current.unreachable, hook.result.current.sending]).toEqual([null, null, false]);
    expect(hook.result.current.choices.find(choice => choice.chosen)?.name).toBe('devise-inconnue');
    hook.unmount();
  });

  it('clears the answer shown when another example is chosen', async () => {
    const hook = setup(vi.fn(async () => created));
    act(() => hook.result.current.send());
    await waitFor(() => expect(hook.result.current.answer).not.toBeNull());

    act(() => hook.result.current.choose('devise-inconnue'));

    expect(hook.result.current.answer).toBeNull();
    hook.unmount();
  });

  it('shows a refusal of Foundry in the panel, written again from its reason, and leaves the rest of the page to itself', async () => {
    const hook = setup(vi.fn(async () => {
      throw new FoundryRefusal('not tryable', 'ExampleNotTryable', ['acme-payments', 'refunds.create', 'remboursement-nominal']);
    }));

    act(() => hook.result.current.send());

    await waitFor(() => expect(hook.result.current.refusal).toBe('L\'exemple remboursement-nominal de refunds.create ne peut être essayé'));
    expect([hook.result.current.answer, hook.result.current.unreachable, hook.result.current.sending]).toEqual([null, null, false]);
    hook.unmount();
  });

  it('has nothing to send when no reviewed example pre-fills the trial', () => {
    const tryExample = vi.fn(async () => created);
    const hook = setup(tryExample, { trial: { ...trial, examples: [] } });

    act(() => hook.result.current.send());

    expect([hook.result.current.choices, hook.result.current.request, hook.result.current.sending]).toEqual([[], null, false]);
    expect(tryExample).not.toHaveBeenCalled();
    hook.unmount();
  });
});
