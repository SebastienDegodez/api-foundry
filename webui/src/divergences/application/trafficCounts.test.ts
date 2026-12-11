import { describe, expect, it } from 'vitest';
import { countRows, summedText } from './trafficCounts';
import type { TrafficCounts } from '../../shared/kernel/foundry';
import { labelOf } from '../../shared/kernel/labels';

const labels = {
  'ui.counts.calls.one': '1 call',
  'ui.counts.calls.many': '{0} calls',
  'ui.counts.noTraffic': 'No traffic observed',
  'ui.counts.field.one': '{0} in 1 call',
  'ui.counts.field.many': '{0} in {1} calls',
  'ui.counts.divergence.one': '{0}, {1}: 1 call',
  'ui.counts.divergence.many': '{0}, {1}: {2} calls',
  'ui.counts.breaking.one': '1 breaking',
  'ui.counts.breaking.many': '{0} breaking',
  'ui.counts.nonBreaking.one': '1 non-breaking',
  'ui.counts.nonBreaking.many': '{0} non-breaking',
  'ui.divergence.impact.breaking': '✕ Breaking',
  'ui.divergence.impact.breaking-clients': '✕ Breaking for clients',
  'ui.divergence.impact.non-breaking': '! Non-breaking'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

// The counts of acme-payments 2.3.0 the story gives: refunds.create called 1 240 times, reason in 1 180 of them, amount
// over its bound in 3; payments.capture never called.
const counts: TrafficCounts = {
  countedAt: '2026-12-09T10:28:00+00:00', windowDays: 7, windowHours: 168,
  apis: [{ apiName: 'acme-payments', apiVersion: '2.3.0', operations: [
    { operation: 'POST /refunds', traffic: 'observed', impact: 'breaking', calls: 1240,
      fields: [{ part: 'request', field: 'amount', calls: 1240 }, { part: 'request', field: 'reason', calls: 1180 }, { part: '201', field: 'id', calls: 1 }],
      divergences: [
        { part: 'request', location: 'body', field: 'amount', rule: 'value-outside-bounds', impact: 'breaking', calls: 3 },
        { part: '201', location: 'header', field: 'x-trace', rule: 'header-not-declared', impact: 'non-breaking', calls: 1 }],
      breaking: 1, nonBreaking: 1 },
    { operation: 'POST /payments/{paymentId}/capture', traffic: 'no-traffic-observed', impact: 'not-reported', calls: null,
      fields: [], divergences: [], breaking: null, nonBreaking: null }] }]
};

describe('the counts of the traffic of each operation', () => {
  it('gives each operation observed its calls, its fields present and its divergences with their calls', () => {
    const [refunds] = countRows(label, counts);
    expect(refunds).toEqual({
      key: 'acme-payments 2.3.0 POST /refunds', api: 'acme-payments 2.3.0', operation: 'POST /refunds', observed: true,
      calls: '1240 calls',
      fields: [{ key: 'request amount', text: 'amount in 1240 calls' }, { key: 'request reason', text: 'reason in 1180 calls' },
        { key: '201 id', text: '201 · id in 1 call' }],
      divergences: [
        { key: 'request body amount value-outside-bounds', kind: 'breaking', impact: '✕ Breaking', text: 'request · amount, value-outside-bounds: 3 calls' },
        { key: '201 header x-trace header-not-declared', kind: 'non-breaking', impact: '! Non-breaking', text: '201 · header x-trace, header-not-declared: 1 call' }],
      totals: '1 breaking, 1 non-breaking'
    });
  });

  it('says « no traffic observed » for an operation nobody called, never 0 divergence nor an alert', () => {
    const [, capture] = countRows(label, counts);
    expect(capture).toEqual({
      key: 'acme-payments 2.3.0 POST /payments/{paymentId}/capture', api: 'acme-payments 2.3.0',
      operation: 'POST /payments/{paymentId}/capture', observed: false, calls: 'No traffic observed', fields: [], divergences: [], totals: null
    });
  });

  it('gives no total for an operation observed without divergence, and lists nothing before the counts', () => {
    const observedWithoutDivergence = { ...counts, apis: [{ ...counts.apis[0]!, operations: [{ ...counts.apis[0]!.operations[0]!, calls: 1, divergences: [], breaking: 0, nonBreaking: 0 }] }] };
    expect(countRows(label, observedWithoutDivergence).map(row => [row.calls, row.totals])).toEqual([['1 call', null]]);
    expect(countRows(label, null)).toEqual([]);
  });

  it('writes when the counts were summed, in UTC to the minute', () => {
    expect(summedText('2026-12-09T10:28:00+00:00')).toBe('2026-12-09 10:28 UTC');
    expect(summedText('2026-12-09T11:28:30.5+01:00')).toBe('2026-12-09 10:28 UTC');
  });
});
