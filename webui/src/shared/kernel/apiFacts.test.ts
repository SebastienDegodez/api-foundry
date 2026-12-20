import { describe, expect, it } from 'vitest';
import { auditText, countText, divergencesText } from './apiFacts';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');

describe('the dated facts of an API', () => {
  it('writes a count in its form: zero, one or many', () => {
    expect([0, 1, 7].map(count => countText(label, 'ui.sdk.verified', count))).toEqual(['ui.sdk.verified.zero|0', 'ui.sdk.verified.one|1', 'ui.sdk.verified.many|7']);
  });

  it('writes the audit dated, or not yet audited', () => {
    expect(auditText(label, { errors: 0, warnings: 3, auditedAt: '2026-12-07T10:20:00', failedAt: null }))
      .toBe('ui.catalogue.audit.summary|ui.catalogue.audit.errors.zero|0|ui.catalogue.audit.warnings.many|3|2026-12-07|10:20');
    expect(auditText(label, null)).toBe('ui.catalogue.audit.notYet');
  });

  it('writes the divergences dated, or no traffic observed', () => {
    expect(divergencesText(label, { breaking: 0, nonBreaking: 0, accepted: 0, checkedAt: '2026-12-08T08:00:00', ageMinutes: 120 }))
      .toBe('ui.catalogue.divergences.checked|ui.catalogue.divergences.none|ui.catalogue.verified|ui.catalogue.age.hours|2');
    expect(divergencesText(label, null)).toBe('ui.catalogue.divergences.notObserved');
  });
});
