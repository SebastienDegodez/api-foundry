import { describe, expect, it } from 'vitest';
import { auditCount, disabledText, explanation, findingsPath, lastAudit, messageParts, ruleTitle, sarifPath,
  settingMark, sourceFile, sourceText, tally, commonNote, where } from './audit.js';
import { labelOf } from './labels.js';

const labels = {
  'ui.audit.source.kind.microcks': 'Microcks',
  'ui.audit.source.kind.git': 'git',
  'ui.audit.role.primary': 'primary',
  'ui.audit.role.secondary': 'secondary',
  'ui.audit.role.no-microcks-copy': 'no Microcks copy',
  'ui.audit.source.kind.file': 'file',
  'ui.ownership.commonWarning': '{0} is a common API',
  'ui.audit.commonMany': '{0} are common APIs',
  'ui.audit.today': 'today {0}',
  'ui.audit.yesterday': 'yesterday',
  'ui.audit.where.operations': '{0} operations',
  'ui.audit.where.places': '{0} places',
  'ui.audit.rule.audit.references': 'Unresolved reference {0}',
  'ui.audit.rule.audit.naming': 'Inconsistent naming {0}',
  'ui.audit.rule.audit.examples': 'Missing examples',
  'ui.audit.why': '{0} · {1}',
  'ui.audit.why.audit.references': 'The schema it points to does not exist.',
  'ui.audit.disabled': '1 rule disabled',
  'ui.audit.disabledMany': '{0} rules disabled',
  'ui.audit.title.audit.naming': 'Inconsistent naming',
  'ui.audit.title.security.authentication': 'Authentication missing',
  'ui.audit.rule.security.authentication': 'Authentication missing ({0})'
};
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);

const operation = (site, line) => ({ site, kind: 'operation', line });

describe('the Audit screen', () => {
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

  it('writes one note for every common API of the list', () => {
    const payment = { apiName: 'Payment API', apiVersion: '2.1', common: true };
    const shipping = { apiName: 'Shipping API', apiVersion: '1.0', common: true };
    const own = { apiName: 'Order API', apiVersion: '1.3', common: false };

    expect(commonNote(label, [own, payment])).toBe('Payment API 2.1 is a common API');
    expect(commonNote(label, [payment, own, shipping])).toBe('Payment API 2.1, Shipping API 1.0 are common APIs');
    expect(commonNote(label, [own])).toBeNull();
    expect(commonNote(label, null)).toBeNull();
  });

  it('marks errors with ✕, warnings with ! and none with ✓', () => {
    expect(tally(2, 'error')).toEqual({ mark: '✕', count: 2, kind: 'error' });
    expect(tally(3, 'warning')).toEqual({ mark: '!', count: 3, kind: 'warning' });
    expect(tally(0, 'error')).toEqual({ mark: '✓', count: 0, kind: 'none' });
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

  it('explains why the rule matters and cites it with its version', () => {
    expect(explanation(label, { rule: 'audit.references', citation: 'audit.references v1' }))
      .toBe('The schema it points to does not exist. · audit.references v1');
  });

  it('asks the findings and the SARIF report of one contract by its key', () => {
    expect(findingsPath('microcks:Order API-1.3.yaml')).toBe('/api/audits/findings?contract=microcks%3AOrder%20API-1.3.yaml');
    expect(sarifPath('git:contracts/order-api.yaml')).toBe('/api/audits/sarif?contract=git%3Acontracts%2Forder-api.yaml');
  });

  it('says how many rules the team disabled, nothing when none', () => {
    expect(disabledText(label, { disabledRules: ['audit.naming v1'] })).toBe('1 rule disabled');
    expect(disabledText(label, { disabledRules: ['audit.naming v1', 'audit.examples v1'] })).toBe('2 rules disabled');
    expect(disabledText(label, { disabledRules: [] })).toBeNull();
    expect(disabledText(label, null)).toBeNull();
  });

  it('marks each rule level and names the OWASP category of a security rule', () => {
    expect(['error', 'warning', 'disabled', 'other'].map(settingMark)).toEqual(['✕', '!', '–', '']);
    expect(ruleTitle(label, { rule: 'security.authentication', category: 'API2:2023' }))
      .toBe('Authentication missing · API2:2023');
    expect(ruleTitle(label, { rule: 'audit.naming', category: '' })).toBe('Inconsistent naming');
    expect(messageParts(labels, { rule: 'security.authentication', arguments: ['API2:2023'] }))
      .toEqual([{ text: 'Authentication missing (', code: false }, { text: 'API2:2023', code: true },
        { text: ')', code: false }]);
  });
});
