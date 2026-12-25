import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { PartnerMock, PartnerMocks } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { isMoving, mockLines, readPartnerMocks } from './mocks';

const labels = {
  'ui.partners.mock.awaitingRepository': 'mock {0} en attente · aucun dépôt', 'ui.partners.mock.awaitingWorkflow': 'mock {0} en attente · workflow à fusionner',
  'ui.partners.mock.preparing': 'mock {0} en préparation · demandé le {1}', 'ui.partners.mock.withdrawing': 'mock {0} en cours de retrait · demandé le {1}',
  'ui.partners.mock.imported': 'mock {0} importé · v{1} · {2} · {3} · {4}',
  'ui.partners.mock.operations.one': '1 opération', 'ui.partners.mock.operations.many': '{0} opérations',
  'ui.partners.mock.examples.one': '1 exemple vérifié', 'ui.partners.mock.examples.many': '{0} exemples vérifiés'
};
const lumen: PartnerMock = { company: 'lumen-bank', companyName: 'Lumen Bank', mock: 'acme-payments--lumen-bank', standing: 'preparing', at: '2026-12-09T14:00:00Z', served: null };
const reading = (...mocks: PartnerMock[]): PartnerMocks => ({ api: 'acme-payments', microcksRead: true, mocks });
const textOf = (mock: Partial<PartnerMock>) => mockLines(labels, reading({ ...lumen, ...mock }))[0]?.text;

describe('the mocks of the partners', () => {
  const zone = process.env.TZ;
  beforeEach(() => {
    process.env.TZ = 'UTC';
  });
  afterEach(() => {
    process.env.TZ = zone;
  });

  it('are read through the gateway', async () => {
    const partnerMocks = vi.fn(async () => reading(lumen));
    expect(await readPartnerMocks(fakeFoundryApi({ partnerMocks }), 'acme-payments')).toEqual(reading(lumen));
    expect(partnerMocks).toHaveBeenCalledWith('acme-payments');
  });

  it('say how each stands, and since when to the minute until it is imported', () => {
    expect(textOf({})).toBe('mock Lumen Bank en préparation · demandé le 2026-12-09 14:00');
    expect(textOf({ standing: 'withdrawing' })).toBe('mock Lumen Bank en cours de retrait · demandé le 2026-12-09 14:00');
    expect(textOf({ standing: 'awaitingRepository', at: null })).toBe('mock Lumen Bank en attente · aucun dépôt');
    expect(textOf({ standing: 'awaitingWorkflow', at: null })).toBe('mock Lumen Bank en attente · workflow à fusionner');
  });

  it('say what an imported one serves and the day of its import', () => {
    expect(mockLines(labels, reading({ ...lumen, standing: 'imported', served: { version: '2.3.0', operations: 14, examples: 12 } })))
      .toEqual([{ key: 'acme-payments--lumen-bank', text: 'mock Lumen Bank importé · v2.3.0 · 2026-12-09 · 14 opérations · 12 exemples vérifiés', imported: true }]);
    expect(textOf({ standing: 'imported', served: { version: '2.3.0', operations: 1, examples: 1 } })).toBe('mock Lumen Bank importé · v2.3.0 · 2026-12-09 · 1 opération · 1 exemple vérifié');
  });

  it('move until every one is imported, never while no repository is declared', () => {
    const imported: PartnerMock = { ...lumen, standing: 'imported', served: { version: '2.3.0', operations: 14, examples: 12 } };
    expect([reading(), reading(imported), reading({ ...lumen, standing: 'awaitingRepository' })].map(isMoving)).toEqual([false, false, false]);
    expect([reading(imported, lumen), reading({ ...lumen, standing: 'awaitingWorkflow' }), { ...reading(imported), microcksRead: false }].map(isMoving)).toEqual([true, true, true]);
  });
});
