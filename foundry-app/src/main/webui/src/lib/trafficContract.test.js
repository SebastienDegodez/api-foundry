import { describe, expect, it } from 'vitest';
import { TRAFFIC_CONTRACTS, checkRows, downloadable, filePath, operationRows, previewPath, toConfirmRows, typesText,
  unmatchedFlows, unreadRows } from './trafficContract.js';
import { labelOf } from './labels.js';

const labels = {
  'ui.trafficContract.calls.one': '{0} call',
  'ui.trafficContract.calls.many': '{0} calls',
  'ui.trafficContract.required': 'Required · {0}/{1}',
  'ui.trafficContract.optional': 'Optional · {0}/{1}',
  'ui.trafficContract.conflict': 'Type conflict, not decided: {0}',
  'ui.trafficContract.body': '(body)',
  'ui.trafficContract.check.openapi-valid': 'OpenAPI valid',
  'ui.preview.outcome.passed': 'Passed',
  'ui.trafficContract.unread.name.one': '{0} name that reads as a value, never written',
  'ui.trafficContract.unread.name.many': '{0} names that read as values, never written',
  'ui.preview.outcome.failed': 'Failed',
  'ui.correction.check.notApplicable': 'Not applicable',
  'ui.trafficContract.check.operation-keys': 'Operation keys match the contract'
};
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);

const contract = {
  flow: 'orders-svc',
  operations: [{
    method: 'POST', path: '/orders', calls: 43,
    fields: [
      { place: 'request', path: 'customer.id', required: true, present: 40, of: 40,
        types: [{ type: 'string', count: 40 }], conflict: false },
      { place: 'request', path: 'customer.email', required: false, present: 37, of: 40,
        types: [{ type: 'string', count: 37 }], conflict: false },
      { place: 'request', path: 'quantity', required: true, present: 40, of: 40,
        types: [{ type: 'integer', count: 38 }, { type: 'string', count: 2 }], conflict: true },
      { place: 'response 201', path: '', required: true, present: 2, of: 2,
        types: [{ type: 'object', count: 1 }, { type: 'array', count: 1 }], conflict: true }
    ]
  }],
  toConfirm: [{ method: 'GET', pattern: '/orders/{orderId}', calls: 1 }]
};

describe('the contract consolidated from the traffic of a flow', () => {
  it('lists the unmatched flows of the bindings', () => {
    expect(unmatchedFlows({ unmatched: [{ service: 'orders-svc' }, { service: 'basket' }] }))
      .toEqual(['orders-svc', 'basket']);
    expect(unmatchedFlows(null)).toEqual([]);
  });

  it('asks the preview, then the file as previewed', () => {
    expect(TRAFFIC_CONTRACTS).toBe('/api/traffic/contracts');
    expect(previewPath('orders svc')).toBe('/api/traffic/contracts?flow=orders%20svc');
    expect(filePath('orders-svc', 'ab&c')).toBe('/api/traffic/contracts/file?flow=orders-svc&previewed=ab%26c');
    expect(filePath('orders-svc', 'd', 43)).toBe('/api/traffic/contracts/file?flow=orders-svc&previewed=d&until=43');
  });

  it('shows each field required or optional with its counts, a conflict with each type, never decided', () => {
    const [post] = operationRows(label, contract);
    expect([post.key, post.method, post.path, post.calls]).toEqual(['POST /orders', 'POST', '/orders', '43 calls']);
    expect(post.fields.map(field => [field.key, field.path, field.presence, field.types, field.conflict])).toEqual([
      ['request customer.id', 'customer.id', 'Required · 40/40', 'string 40', ''],
      ['request customer.email', 'customer.email', 'Optional · 37/40', 'string 37', ''],
      ['request quantity', 'quantity', 'Required · 40/40', 'integer 38 · string 2',
        'Type conflict, not decided: integer 38 · string 2'],
      ['response 201 ', '(body)', 'Required · 2/2', 'object 1 · array 1',
        'Type conflict, not decided: object 1 · array 1']
    ]);
    expect(post.fields[3].place).toBe('response 201');
    expect(operationRows(label, null)).toEqual([]);
  });

  it('lists the patterns still to confirm with their calls', () => {
    expect(toConfirmRows(label, contract)).toEqual([{ key: 'GET /orders/{orderId}', text: 'GET /orders/{orderId}',
      calls: '1 call' }]);
    expect(toConfirmRows(label, undefined)).toEqual([]);
  });

  it('writes the checks of the delivery', () => {
    expect(checkRows(label, { checks: [{ check: 'openapi-valid', outcome: 'failed',
      findings: [{ reason: 'invalid', path: 'paths', detail: 'bad' }, { reason: 'x', path: '', detail: 'only' }] }] }))
      .toEqual([{ check: 'openapi-valid', name: 'OpenAPI valid', outcome: 'failed', result: 'Failed',
        findings: ['paths · bad', 'only'] }]);
    expect(checkRows(label, { checks: [{ check: 'operation-keys', outcome: 'passed', findings: [] },
      { check: 'openapi-valid', outcome: 'passed', findings: [] }] }).map(check => [check.outcome, check.result]))
      .toEqual([['not-applicable', 'Not applicable'], ['passed', 'Passed']]);
    expect(checkRows(label, null)).toEqual([]);
  });

  it('says what the inference did not read or write', () => {
    expect(unreadRows(label, { unread: [{ kind: 'name', count: 4 }] }))
      .toEqual([{ kind: 'name', text: '4 names that read as values, never written' }]);
    expect(unreadRows(label, { unread: [{ kind: 'name', count: 1 }] }))
      .toEqual([{ kind: 'name', text: '1 name that reads as a value, never written' }]);
    expect(unreadRows(label, null)).toEqual([]);
  });

  it('offers the download once the document has an operation and passes the checks', () => {
    expect(downloadable({ contract, checks: { deliverable: true } })).toBe(true);
    expect(downloadable({ contract, checks: { deliverable: false } })).toBe(false);
    expect(downloadable({ contract: { operations: [] }, checks: { deliverable: true } })).toBe(false);
    expect(downloadable(null)).toBe(false);
  });
});
