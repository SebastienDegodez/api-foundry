import { describe, expect, it } from 'vitest';
import { aMockAnswer, anOperationTrial } from '../../testing/fakeFoundryApi';
import { requestText, trialChoices, tryOnMock } from './tryOnMock';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');

describe('the trial of an operation on its mock', () => {
  it.each([
    ['the refund rf_1042, « pending »', aMockAnswer()],
    ['the error « unsupported_currency », as it is', aMockAnswer({ status: 422, body: '{"error":"unsupported_currency"}' })]
  ])('gives the answer of the mock as it is: %s', async (_, answer) => {
    const asked: unknown[][] = [];
    const outcome = await tryOnMock({ tryExample: async (...names) => { asked.push(names); return answer; } }, 'acme-payments', 'refunds.create', 'remboursement-nominal');
    expect(outcome).toEqual({ kind: 'answer', ...answer });
    expect(asked).toEqual([['acme-payments', 'refunds.create', 'remboursement-nominal']]);
  });

  it('gives the mock out of reach, and no answer, when the mock does not answer', async () => {
    expect(await tryOnMock({ tryExample: async () => 'unreachable' }, 'acme-payments', 'refunds.create', 'remboursement-nominal')).toEqual({ kind: 'unreachable' });
  });

  it('offers the reviewed examples Foundry gave, nominal or an error with its status', () => {
    const trial = anOperationTrial({ examples: [
      ...anOperationTrial().examples,
      { example: 'devise-inconnue', kind: 'error', status: '422', request: { method: 'POST', path: '/refunds', query: '', headers: {}, body: '' } },
      { example: 'sans-statut', kind: 'error', status: null, request: { method: 'GET', path: '/refunds', query: '', headers: {}, body: '' } }
    ] });
    expect(trialChoices(label, trial)).toEqual([
      { name: 'remboursement-nominal', kind: 'ui.operations.examples.nominal' },
      { name: 'devise-inconnue', kind: 'ui.operations.examples.error|422' },
      { name: 'sans-statut', kind: 'ui.operations.examples.errorUnknown' }
    ]);
  });

  it('writes the request of an example as it is sent: its verb, path and query, its headers, then its body', () => {
    expect(requestText(anOperationTrial().examples[0]!.request)).toBe(
      'POST /refunds\nContent-Type: application/json\n\n{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}');
    expect(requestText({ method: 'GET', path: '/payments/pay_1/capture', query: 'mode=full', headers: {}, body: '' })).toBe('GET /payments/pay_1/capture?mode=full');
  });
});
