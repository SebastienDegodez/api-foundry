import { describe, expect, it, vi } from 'vitest';
import type { OperationTrial, TrialRequest } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { answerLines, requestText, trialChoices, tryOnMock } from './tryOnMock';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');

const refund: TrialRequest = {
  method: 'POST', path: '/refunds', query: '', headers: { 'Content-Type': 'application/json' },
  body: '{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}'
};

const trial: OperationTrial = {
  target: 'https://microcks.acme.internal/rest/acme-payments/2.3.0',
  examples: [
    { example: 'remboursement-nominal', kind: 'nominal', status: '201', request: refund },
    { example: 'devise-inconnue', kind: 'error', status: '422', request: { ...refund, body: '{"paymentId":"pay_31Fz9c","amount":4990,"currency":"XYZ"}' } },
    { example: 'refus-sans-statut', kind: 'error', status: null, request: refund }
  ]
};

describe('the trial of an operation on its mock', () => {
  it('asks Foundry to send the request of the example chosen to the mock, by the names of the API, the operation and the example only', async () => {
    const tryExample = vi.fn(async () => 'unreachable' as const);

    const answer = await tryOnMock(fakeFoundryApi({ tryExample }), 'acme-payments', 'refunds.create', 'remboursement-nominal');

    expect(answer).toBe('unreachable');
    expect(tryExample).toHaveBeenCalledWith('acme-payments', 'refunds.create', 'remboursement-nominal');
  });

  it('writes the request of an example as it is sent: its verb and path, its headers, then its body after a blank line', () => {
    expect(requestText({ ...refund, path: '/payments/pay_31Fz9c/capture', query: 'mode=full', headers: { 'Content-Type': 'application/json', 'X-Trace': 'trace-42' } }))
      .toBe('POST /payments/pay_31Fz9c/capture?mode=full\nContent-Type: application/json\nX-Trace: trace-42\n\n{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}');
  });

  it('writes a request without query string, header nor body on its first line only', () => {
    expect(requestText({ method: 'GET', path: '/refunds/rf_1042', query: '', headers: {}, body: null })).toBe('GET /refunds/rf_1042');
  });

  it('offers the examples of the trial in Foundry\'s order, each by its name and kind, the one chosen marked', () => {
    expect(trialChoices(label, trial, 'devise-inconnue')).toEqual([
      { key: 'remboursement-nominal', name: 'remboursement-nominal', kind: 'ui.operations.examples.nominal', chosen: false },
      { key: 'devise-inconnue', name: 'devise-inconnue', kind: 'ui.operations.examples.error|422', chosen: true },
      { key: 'refus-sans-statut', name: 'refus-sans-statut', kind: 'ui.operations.examples.errorUnknown', chosen: false }
    ]);
  });

  it('writes the answer of the mock as it is: its status, whatever it is, its media type and its body', () => {
    expect(answerLines(label, { status: 422, mediaType: 'application/json', body: '{"error":"unsupported_currency"}' }))
      .toEqual({ status: 'ui.operations.try.status|422', mediaType: 'application/json', body: '{"error":"unsupported_currency"}', failed: true });
    expect(answerLines(label, { status: 201, mediaType: 'application/json', body: '{"id":"rf_1042","status":"pending"}' }))
      .toEqual({ status: 'ui.operations.try.status|201', mediaType: 'application/json', body: '{"id":"rf_1042","status":"pending"}', failed: false });
  });

  it('says an answer without body is one, never an invented body', () => {
    expect(answerLines(label, { status: 204, mediaType: null, body: '' }))
      .toEqual({ status: 'ui.operations.try.status|204', mediaType: null, body: null, failed: false });
  });
});
