import { describe, expect, it } from 'vitest';
import { differingText, mappableApis, mappingSnippet, secondarySources } from './flows';
import { labelOf } from '../../shared/kernel/labels';

const labels = {
  'ui.divergences.secondary.operations.one': '{0} operation',
  'ui.divergences.secondary.operations.many': '{0} operations',
  'ui.flows.comparison.in-sync': 'In sync',
  'ui.flows.comparison.not-compared': 'Not compared'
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
  it('says on how many operations the secondary differs, under a column that names the primary', () => {
    expect(differingText(label, order)).toBe('1 operation');
    expect(differingText(label, { ...order, operations: 3 })).toBe('3 operations');
    expect(differingText(label, { ...order, comparison: 'in-sync', operations: 0 })).toBe('In sync');
    expect(differingText(label, payment)).toBe('Not compared');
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
