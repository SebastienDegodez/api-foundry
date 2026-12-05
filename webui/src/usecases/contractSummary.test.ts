// Ported from foundry-app/src/main/webui/src/lib/contractSummary.test.js by scripts/migration/svelte2react.mjs
import { describe, expect, it } from 'vitest';
import { contractSummary } from './contractSummary';
import { labelOf } from './labels';

const english = {
  'ui.generate.contract.one': '{0} {1}: {2} operation',
  'ui.generate.contract.many': '{0} {1}: {2} operations'
};
const french = {
  'ui.generate.contract.one': '{0} {1} : {2} opération',
  'ui.generate.contract.many': '{0} {1} : {2} opérations'
};
const labelIn = (labels: any) => (key: any, ...values: any[]) => labelOf(labels, key, ...values);
const contract = (count: any) => ({ apiName: 'Claims API', apiVersion: '0.9', operations: Array.from({ length: count }, (_: any, index: any) => index) });

describe('the contract read on Generate', () => {
  it('counts one operation in the singular', () => {
    expect(contractSummary(labelIn(english), contract(1))).toBe('Claims API 0.9: 1 operation');
  });

  it('counts several operations in the plural', () => {
    expect(contractSummary(labelIn(english), contract(3))).toBe('Claims API 0.9: 3 operations');
  });

  it('speaks the language of the page', () => {
    expect(contractSummary(labelIn(french), contract(1))).toBe('Claims API 0.9 : 1 opération');
  });

  it('says nothing before a contract is read', () => {
    expect(contractSummary(labelIn(english), null)).toBe('');
  });
});
