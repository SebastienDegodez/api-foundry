// Ported from foundry-app/src/main/webui/src/lib/contractCoverage.test.js by scripts/migration/svelte2react.mjs
import { describe, expect, it } from 'vitest';
import { OVERVIEW_ROWS, additionSnippet, coverageRows, findingText, impactText, omittedLines, shownRows,
  windowText, type CoverageRow } from './contractCoverage';
import { labelOf } from './labels';

const labels = {
  'ui.coverage.traffic.operation.one': 'Called once, not in the contract',
  'ui.coverage.traffic.operation.many': 'Called {0} times, not in the contract',
  'ui.coverage.traffic.parameter.one': 'Undocumented query parameter {0}, in {1} of {2} call',
  'ui.coverage.traffic.parameter.many': 'Undocumented query parameter {0}, in {1} of {2} calls',
  'ui.coverage.traffic.unobserved': 'Not observed for {0}',
  'ui.coverage.traffic.silent': 'No traffic observed ({0})',
  'ui.coverage.traffic.window.day': '1 day',
  'ui.coverage.traffic.window.days': '{0} days',
  'ui.coverage.traffic.window.hour': '1 hour',
  'ui.coverage.traffic.window.hours': '{0} hours',
  'ui.coverage.traffic.window.recent': 'less than an hour',
  'ui.coverage.traffic.nonBreaking': 'Non-breaking',
  'ui.coverage.traffic.notReported': 'Not reported',
  'ui.coverage.traffic.omitted.withheld-parameter.one': '{1}: {0} parameter name withheld',
  'ui.coverage.traffic.omitted.withheld-parameter.many': '{1}: {0} parameter names withheld',
  'ui.coverage.traffic.omitted.unmeasured.one': '{1} could not be measured',
  'ui.coverage.traffic.omitted.unread-call.many': '{1}: {0} calls that could not be read',
  'ui.coverage.traffic.apisLeftOut.one': 'and {0} more contract, not measured',
  'ui.coverage.traffic.apisLeftOut.many': 'and {0} more contracts, not measured'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

const history = { method: 'GET', pattern: '/orders/{orderId}/history', status: 'proposed', parameters: ['orderId'],
  calls: 8, response: '404', action: 'propose-addition' };
const order = {
  apiName: 'Order API', apiVersion: '1.3', source: 'microcks', calls: 60,
  unobserved: [{ operation: 'DELETE /orders/{orderId}', impact: 'not-reported' }],
  undocumented: [history],
  parameters: [{ operation: 'GET /orders', name: 'size', calls: 52, of: 52 }],
  omitted: [{ kind: 'withheld-parameter', count: 1 }, { kind: 'withheld-parameter', count: 3 }]
};
const silent = { apiName: 'Shop API', apiVersion: '1.0', source: 'git', calls: 0,
  unobserved: [{ operation: 'GET /baskets', impact: 'not-reported' }], undocumented: [], parameters: [],
  omitted: [{ kind: 'withheld-parameter', count: 2 }] };
const broken = { apiName: 'Payment API', apiVersion: '2.1', source: 'git', calls: 0, unobserved: [],
  undocumented: [], parameters: [], omitted: [{ kind: 'unmeasured', count: 1 }] };
const coverage = { windowDays: 7, windowHours: 168, apis: [order, silent, broken], unreached: [] };

describe('contract coverage', () => {
  it('lists the undocumented operations, then the parameters, then the operations nobody called', () => {
    expect(coverageRows(coverage).map((row) => [row.kind, row.api, row.operation])).toEqual([
      ['undocumented', 'Order API 1.3', 'GET /orders/{orderId}/history'],
      ['parameter', 'Order API 1.3', 'GET /orders'],
      ['unobserved', 'Order API 1.3', 'DELETE /orders/{orderId}'],
      ['silent', 'Shop API 1.0', '']
    ]);
    expect(coverageRows(null)).toEqual([]);
    expect(coverageRows({})).toEqual([]);
  });

  it('shows on the Overview only the contracts some call counted for, at most a few rows, the others counted', () => {
    expect(coverageRows(coverage, true).map((row) => row.kind)).toEqual(['undocumented', 'parameter', 'unobserved']);
    const many = { ...coverage, apis: [{ ...order, unobserved: Array.from({ length: 12 },
      (_, index) => ({ operation: `GET /items${index}`, impact: 'not-reported' })) }] };
    expect(shownRows(many, true).rows.length).toBe(OVERVIEW_ROWS);
    expect(shownRows(many, true).more).toBe(14 - OVERVIEW_ROWS);
    expect(shownRows(many).rows.length).toBe(14);
    expect(shownRows(many).more).toBe(0);
  });

  it('says the window as observed, never longer', () => {
    expect([windowText(label, coverage), windowText(label, { windowDays: 1, windowHours: 30 }),
      windowText(label, { windowDays: 0, windowHours: 5 }), windowText(label, { windowDays: 0, windowHours: 1 }),
      windowText(label, { windowDays: 0, windowHours: 0 }), windowText(label, null)])
      .toEqual(['7 days', '1 day', '5 hours', '1 hour', 'less than an hour', 'less than an hour']);
  });

  it('says each finding in the person\'s words, never as a divergence for what nobody called', () => {
    const [operation, parameter, unobserved, quiet] = coverageRows(coverage) as [CoverageRow, CoverageRow, CoverageRow, CoverageRow];
    expect(findingText(label, operation, coverage)).toBe('Called 8 times, not in the contract');
    expect(findingText(label, { ...operation, calls: 1 } as CoverageRow, coverage)).toBe('Called once, not in the contract');
    expect(findingText(label, parameter, coverage)).toBe('Undocumented query parameter size, in 52 of 52 calls');
    expect(findingText(label, { ...parameter, calls: 1, of: 1 } as CoverageRow, coverage))
      .toBe('Undocumented query parameter size, in 1 of 1 call');
    expect(findingText(label, unobserved, coverage)).toBe('Not observed for 7 days');
    expect(findingText(label, quiet, { windowDays: 0, windowHours: 3 })).toBe('No traffic observed (3 hours)');
    expect(impactText(label, unobserved)).toBe('Not reported');
    expect(impactText(label, quiet)).toBe('Not reported');
    expect(impactText(label, parameter)).toBe('Non-breaking');
    expect(impactText(label, operation)).toBe('Non-breaking');
  });

  it('counts what was not listed, singular or plural, each line naming its API', () => {
    expect(omittedLines(label, coverage).map((line) => line.text)).toEqual([
      'Order API 1.3: 1 parameter name withheld', 'Order API 1.3: 3 parameter names withheld',
      'Shop API 1.0: 2 parameter names withheld', 'Payment API 2.1 could not be measured']);
    expect(omittedLines(label, coverage, true).map((line) => line.text)).toEqual([
      'Order API 1.3: 1 parameter name withheld', 'Order API 1.3: 3 parameter names withheld',
      'Payment API 2.1 could not be measured']);
    expect(omittedLines(label, null)).toEqual([]);
  });

  it('never says no traffic was observed for a contract whose calls could not be read', () => {
    const unread = { apiName: 'Stock API', apiVersion: '3.0', source: 'git', calls: 0,
      unobserved: [{ operation: 'GET /stock', impact: 'not-reported' }], undocumented: [], parameters: [],
      omitted: [{ kind: 'unread-call', count: 4 }] };
    const read = { windowDays: 7, windowHours: 168, apis: [unread], unreached: [] };

    expect(coverageRows(read)).toEqual([]);
    expect(omittedLines(label, read, true).map((line) => line.text)).toEqual(['Stock API 3.0: 4 calls that could not be read']);
  });

  it('counts the contracts past those one view measures', () => {
    expect(omittedLines(label, { ...coverage, apis: [], apisLeftOut: 1 }).map((line) => line.text))
      .toEqual(['and 1 more contract, not measured']);
    expect(omittedLines(label, { ...coverage, apis: [], apisLeftOut: 12 }).map((line) => line.text))
      .toEqual(['and 12 more contracts, not measured']);
  });

  it('shows the path item to add, each path parameter a required string, the status most calls got', () => {
    expect(additionSnippet(history)).toBe('paths:\n  "/orders/{orderId}/history":\n    get:\n      parameters:\n'
      + '        - name: "orderId"\n          in: path\n          required: true\n          schema:\n'
      + '            type: string\n      responses:\n        "404":\n          description: Observed response');
    expect(additionSnippet({ method: 'POST', pattern: '/orders: "x"', parameters: [], response: null })).toBe(
      'paths:\n  "/orders: \\"x\\"":\n    post:\n      responses:\n        "200":\n          description: Observed response');
  });
});
