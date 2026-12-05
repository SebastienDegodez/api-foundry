// Ported from foundry-app/src/main/webui/src/lib/divergences.test.js by scripts/migration/svelte2react.mjs
import { describe, expect, it } from 'vitest';
import { FILTERS, declaredText, divergenceRows, fieldOf, filterCounts, filtered, findingText,
  impactText, levelText, observedText, operationImpactText, operations, placeText, traceText,
  valueText } from './divergences';
import type { FieldDivergence } from '../ports/FoundryApi';
import { labelOf } from './labels';

const labels = {
  'ui.divergence.finding.required-field-absent': '{0} absent in {1} of {2} calls',
  'ui.divergence.finding.header-not-declared': 'header {0} present in {1} of {2} calls, not declared',
  'ui.divergence.finding.value-outside-enum': '{0} outside its enum in {1} of {2} calls',
  'ui.divergence.finding.enum-value': '{0} returns {1}, not in the enum',
  'ui.divergence.finding.status-not-declared': 'status {0} answered in {1} of {2} calls, not declared',
  'ui.divergence.impact.breaking': '✕ Breaking',
  'ui.divergence.impact.breaking-clients': '✕ Breaking for clients',
  'ui.divergence.impact.non-breaking': '! Non-breaking',
  'ui.divergence.level.error': 'Error',
  'ui.divergence.level.info': 'Info',
  'ui.divergence.declared.none': 'not declared',
  'ui.divergence.declared.required': 'required',
  'ui.divergence.declared.enum': 'enum {0}',
  'ui.divergence.declared.any': 'any value',
  'ui.divergence.observed.required-field-absent': 'absent in {0} of {1} calls',
  'ui.divergence.observed.header-not-declared': 'present in {0} of {1} calls',
  'ui.divergence.observed.value-outside-enum': 'outside the enum in {0} of {1} calls',
  'ui.divergence.observed.values': 'also {0}',
  'ui.divergence.observed.value': '{0} in {1} calls',
  'ui.divergence.observed.others': '{0} calls with other values',
  'ui.divergence.observed.withheld': '{0} values withheld'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

const email: FieldDivergence = {
  part: 'request', location: 'body', field: 'customer.email', rule: 'required-field-absent', impact: 'breaking',
  level: 'error', calls: 37, of: 40, declared: { required: true, type: 'string', format: 'email', enumeration: [] },
  values: [], otherValues: 0, withheldValues: 0, evidence: ['00000000000000000000000000000001'], unlistedEvidence: 36
};
const header: FieldDivergence = {
  part: '201', location: 'header', field: 'x-request-id', rule: 'header-not-declared', impact: 'non-breaking',
  level: 'info', calls: 40, of: 40, declared: null, values: [], otherValues: 0, withheldValues: 0, evidence: [],
  unlistedEvidence: 40
};
const status: FieldDivergence = {
  part: '201', location: 'body', field: 'status', rule: 'value-outside-enum', impact: 'breaking', level: 'error',
  calls: 12, of: 40, declared: { required: false, type: 'string', format: '', enumeration: ['"PENDING"', '"PAID"'] },
  values: [{ value: '"SHIPPED"', calls: 12 }], otherValues: 0, withheldValues: 0, evidence: [], unlistedEvidence: 12
};
const list = {
  algorithm: 'diff.classifier v1',
  apis: [{ apiName: 'Order API', apiVersion: '1.3', source: 'microcks', artifact: 'order-api-1.3.yaml', operations: [
    { operation: 'POST /orders', calls: 40, impact: 'breaking', divergences: [email, header, status], unlisted: 0,
      unreadCalls: 0, unnamedFields: 0 }] }]
};

describe('the field-level divergences of each contract', () => {
  it('filters the divergences all, breaking or not', () => {
    expect(FILTERS).toEqual(['all', 'breaking', 'non-breaking']);
  });

  it('lists one row per divergence in the order Foundry gives, and counts each filter', () => {
    const rows = divergenceRows(list);
    expect(rows.map((row) => `${row.api} ${row.operation} ${row.divergence.field}`)).toEqual(
      ['Order API 1.3 POST /orders customer.email', 'Order API 1.3 POST /orders x-request-id',
        'Order API 1.3 POST /orders status']);
    expect(filterCounts(rows)).toEqual({ all: 3, breaking: 2, 'non-breaking': 1 });
    expect(filtered(rows, 'non-breaking').map((row) => row.divergence.field)).toEqual(['x-request-id']);
    expect(divergenceRows(null)).toEqual([]);
    expect(rows.map((row) => row.unreadCalls)).toEqual([0, 0, 0]);
    const first = list.apis[0]!;
    const unread = { apis: [{ ...first, operations: [{ ...first.operations[0]!, unreadCalls: 2 }] }] };
    expect(divergenceRows(unread)[0]!.unreadCalls).toBe(2);
  });

  it('gives each operation listed its API and source for the detail', () => {
    expect(operations(list).map((operation) => [operation.key, operation.source, operation.calls])).toEqual(
      [['Order API 1.3 POST /orders', 'microcks', 40]]);
    expect(operations(undefined)).toEqual([]);
  });

  it('writes where a divergence is, its finding, impact and level', () => {
    expect([email, header, status, { ...status, location: 'status', field: '', part: '202' }].map(placeText))
      .toEqual(['request · customer.email', '201 · header x-request-id', '201 · status', '202']);
    expect([email, header, status].map((divergence) => findingText(label, divergence))).toEqual(
      ['customer.email absent in 37 of 40 calls', 'header x-request-id present in 40 of 40 calls, not declared',
        'status returns SHIPPED, not in the enum']);
    expect(findingText(label, { ...status, values: [] })).toBe('status outside its enum in 12 of 40 calls');
    const unlisted: FieldDivergence = { ...header, rule: 'status-not-declared', location: 'status', field: '', part: '202', calls: 1, of: 2 };
    expect(findingText(label, unlisted)).toBe('status 202 answered in 1 of 2 calls, not declared');
    expect([email, header, status].map((divergence) => impactText(label, divergence)))
      .toEqual(['✕ Breaking', '! Non-breaking', '✕ Breaking for clients']);
    expect([email, header].map((divergence) => levelText(label, divergence))).toEqual(['Error', 'Info']);
    expect([list.apis[0]!.operations[0]!, { impact: 'non-breaking' }].map((operation) => operationImpactText(label,
      operation))).toEqual(['✕ Breaking', '! Non-breaking']);
    expect([fieldOf(email), fieldOf({ part: '202', field: '' })]).toEqual(['customer.email', '202']);
  });

  it('writes what the contract declares and what the traffic shows', () => {
    expect([email, header, status].map((divergence) => declaredText(label, divergence.declared)))
      .toEqual(['required, string (email)', 'not declared', 'enum PENDING, PAID']);
    expect(declaredText(label, { required: false, type: '', format: '', enumeration: [] })).toBe('any value');
    expect(declaredText(label, { required: false, type: 'integer', format: '', enumeration: [] })).toBe('integer');
    expect([email, header, status].map((divergence) => observedText(label, divergence)))
      .toEqual(['absent in 37 of 40 calls', 'present in 40 of 40 calls', 'also SHIPPED in 12 calls']);
    expect(observedText(label, { ...status, values: [], withheldValues: 3 }))
      .toBe('outside the enum in 12 of 40 calls · 3 values withheld');
    expect(observedText(label, { ...status, values: [{ value: '7', calls: 2 }, { value: '"A"', calls: 1 }],
      otherValues: 4 })).toBe('also 7 in 2 calls, A in 1 calls · 4 calls with other values');
  });

  it('writes a value without its quotes and a trace id short', () => {
    expect([valueText('"SHIPPED"'), valueText('42'), valueText('{not json')]).toEqual(['SHIPPED', '42', '{not json']);
    expect([traceText('4bf92f3577b34da6a3ce929d0e0e4736'), traceText('short')]).toEqual(['4bf92f35…0e4736', 'short']);
  });
});
