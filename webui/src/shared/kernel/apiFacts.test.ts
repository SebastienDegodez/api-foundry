import { describe, expect, it } from 'vitest';
import type { ApiPage } from './foundry';
import { auditText, countText, divergencesText, exampleOperation, namedOperations } from './apiFacts';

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

  it('takes as example the operation with an operationId that has the most reviewed examples, the first in the page on a tie (EP-004-S04 AC-05, Q3)', () => {
    const reviewed = (count: number) => ({ reviewed: Array.from({ length: count }, (_, index) => ({ example: `e${index}` })), automatic: [], allVerified: true });
    const page = {
      operations: [
        { operation: 'GET /health', key: 'GET /health', group: null },
        { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', group: 'paiements' },
        { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' },
      ],
      examples: [
        { operation: 'GET /health', key: 'GET /health', group: null, examples: reviewed(5) },
        { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', group: 'paiements', examples: reviewed(1) },
        { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', examples: reviewed(2) },
      ],
    } as unknown as ApiPage;
    expect(exampleOperation(page)).toBe('refunds.create');
    expect(exampleOperation({ ...page, examples: undefined })).toBe('payments.capture');
    expect(exampleOperation({ ...page, operations: [page.operations[0]!] })).toBeNull();
    expect(exampleOperation(null)).toBeNull();
    expect(namedOperations(page)).toEqual(['payments.capture', 'refunds.create']);
    expect(namedOperations(null)).toEqual([]);
  });
});
