import { describe, expect, it } from 'vitest';
import { COVERAGE, additionSnippet, coverageRows, findingText, impactText, omittedLines } from './contractCoverage.js';
import { labelOf } from './labels.js';

const labels = {
  'ui.coverage.traffic.operation.one': 'Called once, not in the contract',
  'ui.coverage.traffic.operation.many': 'Called {0} times, not in the contract',
  'ui.coverage.traffic.parameter.one': 'Undocumented query parameter {0}, in {1} of {2} call',
  'ui.coverage.traffic.parameter.many': 'Undocumented query parameter {0}, in {1} of {2} calls',
  'ui.coverage.traffic.unobserved': 'Not observed for {0} days',
  'ui.coverage.traffic.nonBreaking': 'Non-breaking',
  'ui.coverage.traffic.notReported': 'Not reported',
  'ui.coverage.traffic.omitted.withheld-parameter.one': '{0} parameter name withheld in {1}',
  'ui.coverage.traffic.omitted.withheld-parameter.many': '{0} parameter names withheld in {1}'
};
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);

const history = { method: 'GET', pattern: '/orders/{orderId}/history', status: 'proposed', parameters: ['orderId'],
  calls: 8, action: 'propose-addition' };
const coverage = {
  windowDays: 7,
  apis: [{
    apiName: 'Order API', apiVersion: '1.3', source: 'microcks',
    unobserved: [{ operation: 'DELETE /orders/{orderId}', impact: 'not-reported' }],
    undocumented: [history],
    parameters: [{ operation: 'GET /orders', name: 'size', calls: 52, of: 52 }],
    omitted: [{ kind: 'withheld-parameter', count: 1 }, { kind: 'withheld-parameter', count: 3 }]
  }],
  unreached: []
};

describe('contract coverage', () => {
  it('reads the coverage of the team space', () => {
    expect(COVERAGE).toBe('/api/traffic/coverage');
  });

  it('lists the undocumented operations, then the parameters, then the operations nobody called', () => {
    expect(coverageRows(coverage).map(row => [row.kind, row.api, row.operation])).toEqual([
      ['undocumented', 'Order API 1.3', 'GET /orders/{orderId}/history'],
      ['parameter', 'Order API 1.3', 'GET /orders'],
      ['unobserved', 'Order API 1.3', 'DELETE /orders/{orderId}']
    ]);
    expect(coverageRows(null)).toEqual([]);
    expect(coverageRows({})).toEqual([]);
  });

  it('says each finding in the person\'s words, never as a divergence for what nobody called', () => {
    const [operation, parameter, unobserved] = coverageRows(coverage);
    expect(findingText(label, operation, 7)).toBe('Called 8 times, not in the contract');
    expect(findingText(label, { ...operation, calls: 1 }, 7)).toBe('Called once, not in the contract');
    expect(findingText(label, parameter, 7)).toBe('Undocumented query parameter size, in 52 of 52 calls');
    expect(findingText(label, { ...parameter, calls: 1, of: 1 }, 7))
      .toBe('Undocumented query parameter size, in 1 of 1 call');
    expect(findingText(label, unobserved, 7)).toBe('Not observed for 7 days');
    expect(impactText(label, unobserved)).toBe('Not reported');
    expect(impactText(label, parameter)).toBe('Non-breaking');
    expect(impactText(label, operation)).toBe('Non-breaking');
  });

  it('counts what was not listed, singular or plural', () => {
    expect(omittedLines(label, coverage).map(line => line.text)).toEqual([
      '1 parameter name withheld in Order API 1.3', '3 parameter names withheld in Order API 1.3']);
    expect(omittedLines(label, null)).toEqual([]);
  });

  it('shows the path item to add, each path parameter a required string', () => {
    expect(additionSnippet(history)).toBe('paths:\n  "/orders/{orderId}/history":\n    get:\n      parameters:\n'
      + '        - name: "orderId"\n          in: path\n          required: true\n          schema:\n'
      + '            type: string\n      responses:\n        "200":\n          description: Observed response');
    expect(additionSnippet({ method: 'POST', pattern: '/orders: "x"', parameters: [] })).toBe(
      'paths:\n  "/orders: \\"x\\"":\n    post:\n      responses:\n        "200":\n          description: Observed response');
  });
});
