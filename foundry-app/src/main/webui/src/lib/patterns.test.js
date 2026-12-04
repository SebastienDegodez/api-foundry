import { describe, expect, it } from 'vitest';
import { PATTERNS, confirm, confirmable, correct, correctable, decisionText, origin, status } from './patterns.js';
import { labelOf } from './labels.js';

const labels = {
  'ui.sources.patterns.origin.contract': 'contract {0}',
  'ui.sources.patterns.origin.dictionary': 'dictionary {0}',
  'ui.sources.patterns.origin.previous-segment': 'segment before: {0}',
  'ui.sources.patterns.origin.previous-segment.none': 'no segment before',
  'ui.sources.patterns.origin.person': "a person's correction",
  'ui.sources.patterns.status.proposed': 'To confirm',
  'ui.sources.patterns.status.corrected': 'Corrected',
  'ui.sources.patterns.journal.confirmed': '{0} confirmed {1}',
  'ui.sources.patterns.journal.corrected': '{0} corrected {1} into {2}'
};
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);

describe('the path patterns of the Sources screen', () => {
  it('says where each name comes from', () => {
    expect(origin(label, { name: 'orderId', origin: 'contract', detail: 'Order API 1.3' }))
      .toBe('contract Order API 1.3');
    expect(origin(label, { name: 'customerId', origin: 'dictionary', detail: 'customers.csv' }))
      .toBe('dictionary customers.csv');
    expect(origin(label, { name: 'cartId', origin: 'previous-segment', detail: 'carts' }))
      .toBe('segment before: carts');
    expect(origin(label, { name: 'id', origin: 'previous-segment', detail: '' })).toBe('no segment before');
    expect(origin(label, { name: 'basketId', origin: 'person', detail: '' })).toBe("a person's correction");
  });

  it('shows the status and offers Confirm only to a pattern still to confirm', () => {
    expect(status(label, { status: 'proposed' })).toEqual({ kind: 'proposed', text: 'To confirm' });
    expect(status(label, { status: 'corrected' })).toEqual({ kind: 'corrected', text: 'Corrected' });
    expect(confirmable({ status: 'proposed' })).toBe(true);
    expect(confirmable({ status: 'confirmed' })).toBe(false);
    expect(confirmable({ status: 'corrected' })).toBe(false);
  });

  it('offers Correct to every pattern but one a person kept fixed', () => {
    expect(correctable({ status: 'proposed', parameters: [{ name: 'cartId' }] })).toBe(true);
    expect(correctable({ status: 'corrected', parameters: [{ name: 'basketId' }] })).toBe(true);
    expect(correctable({ status: 'proposed', parameters: [] })).toBe(true);
    expect(correctable({ status: 'corrected', parameters: [] })).toBe(false);
  });

  it('writes each decision of the journal', () => {
    expect(decisionText(label, { decision: 'corrected', decider: 'karim', pattern: '/orders/{orderId}',
      corrected: '/orders/history' })).toBe('karim corrected /orders/{orderId} into /orders/history');
    expect(decisionText(label, { decision: 'confirmed', decider: 'karim', pattern: '/carts/{cartId}' }))
      .toBe('karim confirmed /carts/{cartId}');
  });

  it('posts a confirmation and a correction of the pattern as listed', async () => {
    const posted = [];
    const api = { post: async (path, body) => posted.push({ path, body }) };

    await confirm(api, { pattern: '/carts/{cartId}' });
    await correct(api, { pattern: '/orders/{orderId}' }, '/orders/history');

    expect(posted).toEqual([
      { path: `${PATTERNS}/confirmation`, body: { pattern: '/carts/{cartId}' } },
      { path: `${PATTERNS}/correction`, body: { pattern: '/orders/{orderId}', corrected: '/orders/history' } }
    ]);
  });
});
