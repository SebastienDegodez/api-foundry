// The paths of the resources are tested with the HTTP adapter.
import { describe, expect, it } from 'vitest';
import {
  auditCount, contractsOf, disabledText, filterKept, fixText, groupsOf, isAuditedTwice, lastAudit, latestAudit, levels, messageParts, ruleText,
  shownText, sourceFile, sourceText, tallyOf, typeChoices, typesText, where
} from './audit';
import { labelOf } from '../../shared/kernel/labels';

const labels = {
  'ui.audit.source.kind.microcks': 'Microcks',
  'ui.audit.source.kind.git': 'git',
  'ui.audit.role.primary': 'primary',
  'ui.audit.role.secondary': 'secondary',
  'ui.audit.role.no-microcks-copy': 'no Microcks copy',
  'ui.audit.source.kind.file': 'file',
  'ui.audit.today': 'today {0}',
  'ui.audit.yesterday': 'yesterday',
  'ui.audit.where.operations': '{0} operations',
  'ui.audit.where.places': '{0} places',
  'ui.audit.rule.audit.references': 'Unresolved reference {0}',
  'ui.audit.rule.audit.naming': 'Inconsistent naming {0}',
  'ui.audit.rule.audit.examples': 'Missing examples',
  'ui.audit.citation': 'Rule {0}',
  'ui.audit.disabledList': 'Disabled: {0}',
  'ui.audit.lastAudit': 'Last audit: {0}',
  'ui.audit.errors.one': '1 error',
  'ui.audit.errors.many': '{0} errors',
  'ui.audit.warnings.one': '1 warning',
  'ui.audit.warnings.many': '{0} warnings',
  'ui.audit.found.one': '1 finding',
  'ui.audit.found.many': '{0} findings',
  'ui.audit.contracts.one': '1 contract',
  'ui.audit.contracts.many': '{0} contracts',
  'ui.audit.shown': '{0}, {1}',
  'ui.audit.fix.one': 'Fix 1 finding',
  'ui.audit.fix.many': 'Fix {0} findings',
  'ui.audit.type.all': 'All',
  'ui.audit.type.security': 'Security',
  'ui.audit.type.design': 'Design',
  'ui.audit.type.count': '{0} {1}',
  'ui.audit.rule.security.authentication': 'Authentication missing ({0})'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

const operation = (site: string, line: number) => ({ site, kind: 'operation', line });

describe('the Quality screen', () => {
  it('counts every finding of the last audits for its tab', () => {
    expect(auditCount({ contracts: [{ errors: 2, warnings: 2 }, { errors: 0, warnings: 1 }] })).toBe(5);
    expect(auditCount(null)).toBe(0);
  });

  it('names where a contract was read and the part Foundry gives its source', () => {
    expect(sourceText(label, { source: 'microcks', role: 'secondary' })).toBe('Microcks · secondary');
    expect(sourceText(label, { source: 'git', role: 'primary' })).toBe('git · primary');
    expect(sourceText(label, { source: 'git', role: 'no-microcks-copy' })).toBe('git · no Microcks copy');
    expect(sourceText(label, { source: 'file', role: '', artifact: 'contracts/order-api.yaml' }))
      .toBe('file · contracts/order-api.yaml');
    expect(sourceFile({ source: 'git', artifact: 'openapi.yaml' })).toBe('openapi.yaml');
    expect(sourceFile({ source: 'microcks', artifact: 'Order API-1.3.yaml' })).toBe('');
  });

  it('writes how many errors then warnings in words, without a level that has none', () => {
    expect(levels(label, { errors: 1, warnings: 3 })).toEqual([{ kind: 'error', text: '1 error' }, { kind: 'warning', text: '3 warnings' }]);
    expect(levels(label, { errors: 2, warnings: 0 })).toEqual([{ kind: 'error', text: '2 errors' }]);
    expect(levels(label, { errors: 0, warnings: 1 })).toEqual([{ kind: 'warning', text: '1 warning' }]);
    expect(levels(label, { errors: 0, warnings: 0 })).toEqual([]);
  });

  it('writes the last audit as today with its time, yesterday, or its date', () => {
    const now = new Date(2026, 11, 3, 16, 30);

    expect(lastAudit(label, new Date(2026, 11, 3, 14, 2).toISOString(), now)).toBe('today 14:02');
    expect(lastAudit(label, new Date(2026, 11, 2, 9, 0).toISOString(), now)).toBe('yesterday');
    expect(lastAudit(label, new Date(2026, 10, 20, 12, 0).toISOString(), now)).toBe('2026-11-20');
  });

  it('shows one place as its operation and several as a count', () => {
    expect(where(label, { places: [operation('POST /orders', 8)] })).toEqual({ text: 'POST /orders', code: true });
    expect(where(label, { places: [operation('GET /orders/{orderId}', 38), operation('GET /shipments', 56)] }))
      .toEqual({ text: '2 operations', code: false });
    expect(where(label, { places: [operation('GET /a', 3), { site: '#/components/schemas/A', kind: 'component' }] }))
      .toEqual({ text: '2 places', code: false });
  });

  it('writes the rule message with its arguments as code', () => {
    expect(messageParts(labels, { rule: 'audit.references', arguments: ['#/components/schemas/Adress'] })).toEqual([
      { text: 'Unresolved reference ', code: false }, { text: '#/components/schemas/Adress', code: true }]);
    expect(messageParts(labels, { rule: 'audit.naming', arguments: ['orderId / order_id'] })).toEqual([
      { text: 'Inconsistent naming ', code: false }, { text: 'orderId', code: true }, { text: ' / ', code: false },
      { text: 'order_id', code: true }]);
    expect(messageParts(labels, { rule: 'audit.examples', arguments: [] }))
      .toEqual([{ text: 'Missing examples', code: false }]);
  });

  it('cites the rule with its version', () => {
    expect(ruleText(label, { citation: 'audit.references v1' })).toBe('Rule audit.references v1');
  });

  it('dates the latest audit, none before any', () => {
    const now = new Date(2026, 11, 3, 16, 30);
    const at = (day: number, hour: number) => ({ auditedAt: new Date(2026, 11, day, hour, 5).toISOString() });
    expect(latestAudit(label, [at(1, 9), at(3, 8), at(2, 23)], now)).toBe('Last audit: today 08:05');
    expect(latestAudit(label, [], now)).toBeNull();
  });

  it('names the rules the team disabled, nothing when none', () => {
    expect(disabledText(label, { disabledRules: ['audit.naming v1', 'audit.examples v1'] })).toBe('Disabled: audit.naming v1, audit.examples v1');
    expect(disabledText(label, { disabledRules: [] })).toBeNull();
    expect(disabledText(label, null)).toBeNull();
  });

  it('offers to fix the findings Foundry can correct, and nothing when it can correct none', () => {
    expect(fixText(label, { corrected: 1 })).toBe('Fix 1 finding');
    expect(fixText(label, { corrected: 3 })).toBe('Fix 3 findings');
    expect(fixText(label, { corrected: 0 })).toBeNull();
    expect(fixText(label, null)).toBeNull();
  });

  it('writes the message of a security rule with its category as code', () => {
    expect(messageParts(labels, { rule: 'security.authentication', arguments: ['API2:2023'] }))
      .toEqual([{ text: 'Authentication missing (', code: false }, { text: 'API2:2023', code: true },
        { text: ')', code: false }]);
  });
});

describe('the types of findings', () => {
  const security = { type: 'security', errors: 1, warnings: 1 };
  const design = { type: 'design', errors: 2, warnings: 1 };
  const orders = { apiName: 'Orders API', apiVersion: '0.9', errors: 2, warnings: 2, types: [{ ...security, errors: 1, warnings: 0 }, { type: 'design', errors: 1, warnings: 2 }] };
  const refunds = { apiName: 'Refunds API', apiVersion: '1.2', errors: 1, warnings: 0, types: [{ type: 'design', errors: 1, warnings: 0 }] };
  const ledger = { apiName: 'Ledger API', apiVersion: '1.0', errors: 0, warnings: 0, types: [] };
  const all = [orders, refunds, ledger];

  it('offers every type at once, then each type Foundry gives, its number in its name', () => {
    expect(typeChoices(label, [security, design])).toEqual([
      { type: null, text: 'All 5' }, { type: 'security', text: 'Security 2' }, { type: 'design', text: 'Design 3' }]);
  });

  it('keeps the contracts that have a finding of the type, a clean one only under all of them', () => {
    expect(contractsOf(all, null)).toEqual(all);
    expect(contractsOf(all, 'security')).toEqual([orders]);
    expect(contractsOf(all, 'design')).toEqual([orders, refunds]);
  });

  it('counts of a contract what the filter leaves', () => {
    expect(tallyOf(orders, null)).toMatchObject({ errors: 2, warnings: 2 });
    expect(tallyOf(orders, 'design')).toMatchObject({ errors: 1, warnings: 2 });
    expect(tallyOf(ledger, 'design')).toEqual({ errors: 0, warnings: 0 });
    expect(typesText(label, orders, null)).toBe('Security 1 · Design 3');
    expect(typesText(label, orders, 'security')).toBe('Security 1');
  });

  it('says how many contracts and findings the filter leaves', () => {
    expect(shownText(label, all, null)).toBe('3 contracts, 5 findings');
    expect(shownText(label, [orders], 'security')).toBe('1 contract, 1 finding');
  });

  it('leaves the filter of a type that has no finding any more', () => {
    expect(filterKept([security], 'security')).toBe('security');
    expect(filterKept([design], 'security')).toBeNull();
    expect(filterKept([design], null)).toBeNull();
  });

  it('groups the findings of a contract by type, in the order of the types, its errors first', () => {
    const found = [
      { id: 1, type: 'design', level: 'warning' }, { id: 2, type: 'design', level: 'error' }, { id: 3, type: 'security', level: 'warning' }];
    const ids = (type: string | null) => groupsOf(found, [security, design], type).map(group => [group.type, group.findings.map(finding => finding.id)]);
    expect(ids(null)).toEqual([['security', [3]], ['design', [2, 1]]]);
    expect(ids('design')).toEqual([['design', [2, 1]]]);
    expect(groupsOf([], [security], null)).toEqual([]);
  });

  it('knows an API audited in two sources, which its name alone does not tell apart', () => {
    expect(isAuditedTwice([orders, orders, ledger], orders)).toBe(true);
    expect(isAuditedTwice([orders, { ...orders, apiVersion: '1.0' }], orders)).toBe(false);
  });
});
