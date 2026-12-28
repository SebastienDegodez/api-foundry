import { describe, expect, it } from 'vitest';
import type { ApiScore, CatalogueApi } from '../../shared/kernel/foundry';
import { qualityRows } from './quality';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');
const api = (name: string, overrides: Partial<CatalogueApi> = {}): CatalogueApi =>
  ({ name, version: '1.0.0', protocol: 'REST', owner: { kind: 'team', teams: ['a-team'] }, importedAt: null, ...overrides });
const rowOf = (overrides: Partial<CatalogueApi>) => qualityRows(label, [api('a', overrides)], [], 'name')[0];

describe('quality', () => {
  // Without owner, only four facts are read (A4.2); without contract, nothing is verified yet (EP-001-S15).
  it('compares the APIs a team owns and whose contract is in force, an unknown owner included', () => {
    const rows = qualityRows(label, [api('owned'), api('unknown', { owner: { kind: 'unknown', teams: [] } }), api('common', { owner: { kind: 'common', teams: [] } }),
      api('proposed', { proposedContract: { state: 'inReview', at: '2026-12-04T09:30:00Z' } })], [], 'name');
    expect(rows.map(row => row.name)).toEqual(['owned', 'unknown']);
  });

  // EP-001-S10: never « 0 » when no traffic was observed.
  it.each([
    [{ breaking: 0, nonBreaking: 0, accepted: 0, checkedAt: null, ageMinutes: 5 }, '0'],
    [{ breaking: 1, nonBreaking: 3, accepted: 0, checkedAt: null, ageMinutes: 5 }, '4'],
    [{ breaking: 1, nonBreaking: 3, accepted: null, checkedAt: null, ageMinutes: 5 }, '4'],
    [{ breaking: 1, nonBreaking: 3, accepted: 1, checkedAt: null, ageMinutes: 5 }, 'ui.catalogue.divergences.accepted.one|4|1'],
    [{ breaking: null, nonBreaking: null, accepted: null, checkedAt: null, ageMinutes: null }, 'ui.catalogue.divergences.notObserved'],
    [null, 'ui.catalogue.divergences.notObserved']
  ])('counts the divergences %j as %s', (divergences, text) => {
    expect(rowOf({ divergences })?.divergences).toBe(text);
  });

  it.each([
    [{ errors: 2, warnings: 5, auditedAt: '2026-12-09T10:20:00Z', failedAt: null }, 'ui.catalogue.audit.errors.many|2'],
    [{ errors: 1, warnings: 0, auditedAt: '2026-12-09T10:20:00Z', failedAt: '2026-12-10T08:50:00Z' }, 'ui.quality.audit.lastFailed|ui.catalogue.audit.errors.one|1'],
    [{ errors: null, warnings: null, auditedAt: null, failedAt: '2026-12-10T08:50:00Z' }, 'ui.quality.audit.failed'],
    [{ errors: null, warnings: null, auditedAt: null, failedAt: null }, 'ui.catalogue.audit.notYet'],
    [null, 'ui.catalogue.audit.notYet']
  ])('sums up the audit %j as %s', (audit, text) => {
    expect(rowOf({ audit })?.audit).toBe(text);
  });

  // EP-001-S13: « vérifié » only for the examples that passed their last test in Microcks.
  it.each([
    [{ reviewed: 5, deliveredAt: null, verified: 3, verifiedAt: null }, 'ui.quality.examples.verified.many|3'],
    [{ reviewed: 5, deliveredAt: null, verified: 0, verifiedAt: null }, 'ui.quality.examples.reviewed.many|5'],
    [null, 'ui.quality.examples.reviewed.zero|0']
  ])('counts the examples %j as %s', (examples, text) => {
    expect(rowOf({ examples })?.examples).toBe(text);
  });

  // EP-001-S16 (Q1): neither the traffic nor the audit of a contract that is no OpenAPI one is read.
  it.each(['EVENT', 'GRAPHQL'])('writes neither divergences nor audit of an API served as %s', protocol => {
    const row = rowOf({ protocol, audit: { errors: null, warnings: null, auditedAt: null, failedAt: '2026-12-09T10:20:00Z' } });
    expect([row?.divergences, row?.audit]).toEqual([null, null]);
  });

  const scores: ApiScore[] = [
    { api: 'loyalty', agents: { percent: 51, status: 'machine-readable' }, humans: { percent: 90, status: 'ready', keptUntil: '2027-01-26T12:00:00Z' } },
    { api: 'orders', agents: { percent: 93, status: 'agent-native' }, humans: { percent: 84, status: 'ready' } }];
  const scored = ['geo', 'loyalty', 'orders', 'stock'].map(name => api(name));

  it('writes both statuses of an API that has points, « à confirmer » while one is only kept, and none otherwise', () => {
    expect(qualityRows(label, scored, scores, 'name').map(row => [row.agents, row.humans])).toEqual([
      [null, null],
      ['ui.score.status|ui.score.status.machine-readable|51', 'ui.score.status|ui.score.status.toConfirm|ui.score.status.ready|90'],
      ['ui.score.status|ui.score.status.agent-native|93', 'ui.score.status|ui.score.status.ready|84'],
      [null, null]]);
  });

  it.each([
    ['name', ['geo', 'loyalty', 'orders', 'stock']], ['agents', ['orders', 'loyalty', 'geo', 'stock']], ['humans', ['loyalty', 'orders', 'geo', 'stock']]
  ] as const)('orders the APIs by %s, those without points last', (order, names) => {
    expect(qualityRows(label, scored, scores, order).map(row => row.name)).toEqual(names);
  });
});
