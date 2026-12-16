import { describe, expect, it, vi } from 'vitest';
import type { OperationTrial, TryableExample } from '../../shared/kernel/foundry';
import { chosenExample, requestText, trialAnswer, trialChoices, tryOnMock } from './tryOnMock';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');

const nominal: TryableExample = {
  example: 'remboursement-nominal', kind: 'nominal', status: '201',
  request: { method: 'POST', path: '/refunds', query: '', headers: { 'Content-Type': 'application/json' }, body: '{"amount":4990,"currency":"EUR"}' }
};
const unknownCurrency: TryableExample = {
  example: 'devise-inconnue', kind: 'error', status: '422',
  request: { method: 'POST', path: '/refunds', query: '', headers: {}, body: '{"amount":4990,"currency":"XYZ"}' }
};
const trial: OperationTrial = { target: 'http://microcks.acme.test/rest/acme-payments/2.3.0', examples: [nominal, unknownCurrency] };

describe('the trial of an operation on the mock of its API', () => {
  it('offers its reviewed examples by their name and their kind, and nothing without a trial', () => {
    expect(trialChoices(label, trial)).toEqual([
      { name: 'remboursement-nominal', text: 'ui.operations.try.choice|remboursement-nominal|ui.operations.examples.nominal' },
      { name: 'devise-inconnue', text: 'ui.operations.try.choice|devise-inconnue|ui.operations.examples.error|422' }
    ]);
    expect(trialChoices(label, null)).toEqual([]);
  });

  it('pre-fills the trial with the example chosen, the first offered by default or when the one chosen is no longer offered', () => {
    expect(chosenExample(trial, 'devise-inconnue')).toBe(unknownCurrency);
    expect(chosenExample(trial, null)).toBe(nominal);
    expect(chosenExample(trial, 'remboursement-partiel')).toBe(nominal);
    expect(chosenExample({ ...trial, examples: [] }, null)).toBeNull();
    expect(chosenExample(null, 'remboursement-nominal')).toBeNull();
  });

  it('writes the request of the example as HTTP does: verb, path and query, headers, then body', () => {
    expect(requestText(nominal.request)).toBe('POST /refunds\nContent-Type: application/json\n\n{"amount":4990,"currency":"EUR"}');
    expect(requestText({ method: 'GET', path: '/refunds/rf_1042', query: 'expand=payment', headers: {}, body: '' })).toBe('GET /refunds/rf_1042?expand=payment');
  });

  it('writes the answer of the mock as it is: its status, its media type when it gave one, and its body unchanged', () => {
    expect(trialAnswer(label, { status: 422, mediaType: 'application/json', body: '{"error":"unsupported_currency"}' }))
      .toEqual({ status: 'ui.operations.try.answerTyped|422|application/json', body: '{"error":"unsupported_currency"}' });
    expect(trialAnswer(label, { status: 204, mediaType: null, body: '' })).toEqual({ status: 'ui.operations.try.answer|204', body: '' });
  });

  it('asks Foundry to send the example by its name, never the request nor an address', async () => {
    const tryExample = vi.fn(async () => 'unreachable' as const);
    expect(await tryOnMock({ tryExample }, 'acme-payments', 'refunds.create', unknownCurrency)).toBe('unreachable');
    expect(tryExample).toHaveBeenCalledWith('acme-payments', 'refunds.create', 'devise-inconnue');
  });
});
