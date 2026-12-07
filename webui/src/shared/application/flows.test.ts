import { describe, expect, it } from 'vitest';
import { boundFlowText, comparisonText, contractRows, differingText, correspondenceText, mappableApis, mappingSnippet,
  secondarySources, sourceText } from './flows';
import { labelOf } from '../kernel/labels';

const labels = {
  'ui.flows.differs.one': 'Differs from primary on {0} operation',
  'ui.flows.differs.many': 'Differs from primary on {0} operations',
  'ui.flows.boundFlow.one': '{0} · {1} exchange',
  'ui.flows.boundFlow.many': '{0} · {1} exchanges',
  'ui.divergences.secondary.operations.one': '{0} operation',
  'ui.divergences.secondary.operations.many': '{0} operations',
  'ui.flows.comparison.in-sync': 'In sync',
  'ui.flows.comparison.not-compared': 'Not compared',
  'ui.flows.rule.service-name': 'service.name = {0}',
  'ui.flows.rule.microcks-label': 'label foundry-service-name = {0}',
  'ui.flows.rule.team-mapping': 'mappings.yaml: {0}'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

const order = {
  apiName: 'Order API', apiVersion: '1.3',
  primary: { source: 'microcks', artifact: 'Order API-1.3.yaml', key: 'microcks:Order API-1.3.yaml' },
  secondary: { source: 'git', artifact: 'openapi.yaml', key: 'git:openapi.yaml' },
  comparison: 'differs', operations: 1
};
const payment = {
  apiName: 'Payment API', apiVersion: '2.1',
  primary: { source: 'microcks', artifact: 'Payment API-2.1.yaml', key: 'microcks:Payment API-2.1.yaml' },
  secondary: null, comparison: 'not-compared', operations: 0
};

describe('the binding of each flow and the sources of each contract', () => {
  it('names a source by its kind and artifact', () => {
    expect(sourceText(order.primary)).toBe('Microcks · Order API-1.3.yaml');
    expect(sourceText(order.secondary)).toBe('git · openapi.yaml');
    expect(sourceText({ source: 'file', artifact: 'x.yaml' })).toBe('file · x.yaml');
  });

  it('counts the exchanges of a bound flow, one or many', () => {
    expect(boundFlowText(label, { service: 'payment-api', exchanges: 1 })).toBe('payment-api · 1 exchange');
    expect(boundFlowText(label, { service: 'orders-svc', exchanges: 2 })).toBe('orders-svc · 2 exchanges');
  });

  it('says how the secondary compares with the primary', () => {
    expect(comparisonText(label, order)).toBe('Differs from primary on 1 operation');
    expect(comparisonText(label, { ...order, operations: 3 })).toBe('Differs from primary on 3 operations');
    expect(comparisonText(label, { ...order, comparison: 'in-sync', operations: 0 })).toBe('In sync');
    expect(comparisonText(label, payment)).toBe('Not compared');
  });

  it('says on how many operations the secondary differs, under a column that names the primary', () => {
    expect(differingText(label, order)).toBe('1 operation');
    expect(differingText(label, { ...order, operations: 3 })).toBe('3 operations');
    expect(differingText(label, { ...order, comparison: 'in-sync', operations: 0 })).toBe('In sync');
    expect(differingText(label, payment)).toBe('Not compared');
  });

  it('writes each correspondence after its rule', () => {
    expect([
      correspondenceText(label, { rule: 'service-name', name: 'order-api' }),
      correspondenceText(label, { rule: 'microcks-label', name: 'orders-svc' }),
      correspondenceText(label, { rule: 'team-mapping', name: 'checkout-svc' })
    ]).toEqual(['service.name = order-api', 'label foundry-service-name = orders-svc', 'mappings.yaml: checkout-svc']);
  });

  it('joins the sources and the bindings of one API by its name and version', () => {
    const bindings = { apis: [
      { apiName: 'Order API', apiVersion: '1.3', correspondences: [{ rule: 'microcks-label', name: 'orders-svc' }],
        flows: [{ service: 'orders-svc', rule: 'microcks-label', exchanges: 2 }], unlisted: 3 },
      { apiName: 'Order API', apiVersion: '1.4', correspondences: [], flows: [] }
    ] };

    const rows = contractRows({ apis: [order, payment] }, bindings);

    expect(rows.map((row) => row.api)).toEqual(['Order API 1.3', 'Payment API 2.1']);
    expect(rows[0]?.correspondences).toEqual([{ rule: 'microcks-label', name: 'orders-svc' }]);
    expect(rows[0]?.flows).toHaveLength(1);
    expect(rows[0]?.unlisted).toBe(3);
    expect(rows[1]).toMatchObject({ correspondences: [], flows: [], unlisted: 0, secondary: null,
      comparison: 'not-compared' });
    expect(contractRows(null, null)).toEqual([]);
  });

  it('lists a correspondence two copies of a contract give once', () => {
    const twice = { rule: 'service-name', name: 'order-api' };
    const bindings = { apis: [{ apiName: 'Order API', apiVersion: '1.3',
      correspondences: [twice, { ...twice }, { rule: 'microcks-label', name: 'order-api' }], flows: [] }] };

    expect(contractRows({ apis: [order] }, bindings)[0]?.correspondences)
      .toEqual([twice, { rule: 'microcks-label', name: 'order-api' }]);
  });

  it('lists the secondary sources only', () => {
    expect(secondarySources({ apis: [order, payment] })).toEqual([order]);
    expect(secondarySources(null)).toEqual([]);
  });

  it('offers the APIs of the bindings and writes the mapping line to add, quoted', () => {
    const apis = mappableApis({ apis: [{ apiName: 'Order API', apiVersion: '1.3', correspondences: [], flows: [] }] });
    expect(apis).toEqual([{ name: 'Order API', version: '1.3' }]);
    expect(mappableApis(null)).toEqual([]);
    expect(mappingSnippet('loyalty-svc', apis[0]!)).toBe(
      'traffic:\n  - service: "loyalty-svc"\n    api: "Order API"\n    version: "1.3"');
    expect(mappingSnippet('a: b', apis[0]!)).toContain('service: "a: b"');
  });
});
