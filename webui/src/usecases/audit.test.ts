import { describe, expect, it } from 'vitest';
import { ruleTitle, settingMark } from './audit';
import { labelOf } from './labels';

const labels = {
  'ui.audit.title.audit.naming': 'Inconsistent naming',
  'ui.audit.title.security.authentication': 'Authentication missing'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

describe('the audit rules of the Context screen', () => {
  it('marks each rule level and names the OWASP category of a security rule', () => {
    expect(['error', 'warning', 'disabled', 'other'].map(settingMark)).toEqual(['✕', '!', '–', '']);
    expect(ruleTitle(label, { rule: 'security.authentication', category: 'API2:2023' }))
      .toBe('Authentication missing · API2:2023');
    expect(ruleTitle(label, { rule: 'audit.naming', category: '' })).toBe('Inconsistent naming');
  });
});
