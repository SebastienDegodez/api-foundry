import { describe, expect, it } from 'vitest';
import { ageText, catalogueRows, importText, ownerText, verificationText, recentChangeLines, verifiedOnText } from './catalogue';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');
// Instants written in the time of the machine that runs the tests, as the person's browser reads them.
const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

describe('catalogue', () => {
  it.each([
    [{ kind: 'team' as const, teams: ['payments-team'] }, 'payments-team'],
    [{ kind: 'team' as const, teams: ['billing-team', 'payments-team'] }, 'billing-team, payments-team'],
    [{ kind: 'common' as const, teams: [] }, 'ui.catalogue.owner.common'],
    [{ kind: 'unknown' as const, teams: [] }, 'ui.catalogue.owner.unknown']
  ])('writes the owner %j as %s, never common when unknown', (owner, text) => {
    expect(ownerText(label, owner)).toBe(text);
  });

  it.each([
    [local(2026, 12, 9, 10, 12), 'ui.catalogue.imported|2026-12-09|10:12'],
    [local(2026, 12, 1, 8, 0), 'ui.catalogue.imported|2026-12-01|08:00'],
    [null, 'ui.catalogue.importedUnknown'],
    [undefined, 'ui.catalogue.importedUnknown'],
    ['not a date', 'ui.catalogue.importedUnknown']
  ])('dates the import %s in the time of the person', (importedAt, text) => {
    expect(importText(label, importedAt)).toBe(text);
  });

  it.each([
    [local(2026, 12, 10, 9, 0), '2026-12-10 09:00'],
    [null, null],
    ['not a date', null]
  ])('writes the date of the last verification %s in the time of the person', (verifiedAt, text) => {
    expect(verifiedOnText(verifiedAt)).toBe(text);
  });

  it('writes one row per API, in the order Foundry listed them', () => {
    expect(catalogueRows(label, [
      { name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] }, importedAt: local(2026, 12, 9, 10, 12) },
      { name: 'legacy-invoices', version: '1.0.0', protocol: 'REST', owner: { kind: 'unknown', teams: [] }, importedAt: null }
    ])).toEqual([
      { key: 'acme-payments 2.3.0', name: 'acme-payments', owner: 'payments-team', kind: 'team', version: 'v2.3.0', imported: 'ui.catalogue.imported|2026-12-09|10:12' },
      { key: 'legacy-invoices 1.0.0', name: 'legacy-invoices', owner: 'ui.catalogue.owner.unknown', kind: 'unknown', version: 'v1.0.0', imported: 'ui.catalogue.importedUnknown' }
    ]);
  });

  const units = (key: string, ...parameters: unknown[]) =>
    ({ 'ui.catalogue.age.days': `${parameters[0]} j`, 'ui.catalogue.age.hours': `${parameters[0]} h`, 'ui.catalogue.age.minutes': `${parameters[0]} min` })[key] ?? key;

  it.each([
    [8, '8 min'],
    [7 * 24 * 60, '7 j'],
    [7 * 24 * 60 + 60, '7 j 1 h'],
    [65, '1 h 5 min'],
    [24 * 60 + 5, '1 j'],
    [0, '0 min']
  ])('writes an age of %i minutes as « %s »: two units at most, a zero unit left out', (minutes, text) => {
    expect(ageText(units, minutes)).toBe(text);
  });

  it.each([
    [{ ageMinutes: 8, stale: false }, 'ui.catalogue.verified|8 min'],
    [{ ageMinutes: 7 * 24 * 60 + 60, stale: true }, 'ui.catalogue.stale|ui.catalogue.verified|7 j 1 h'],
    [{ ageMinutes: null, stale: false }, null]
  ])('dates the last verification %j, marked stale only when Foundry finds it so', (catalogue, text) => {
    const labelWithAgeUnits = (key: string, ...parameters: unknown[]) => (key.startsWith('ui.catalogue.age.') ? units(key, ...parameters) : label(key, ...parameters));
    expect(verificationText(labelWithAgeUnits, catalogue)).toBe(text);
  });

  it('writes each recent change as « API vX → vY · N cassant · day », in the order Foundry gave, 0 breaking included', () => {
    const french = (key: string, ...parameters: unknown[]) =>
      key === 'ui.catalogue.recent.line' ? `${parameters[0]} ${parameters[1]} → ${parameters[2]} · ${parameters[3]} cassant · ${parameters[4]}` : key;
    const lines = recentChangeLines(french, [
      { api: 'acme-payments', currentVersion: '3.0.0', proposedVersion: '3.1.0', breaking: 0, comparedAt: local(2026, 12, 11, 8, 0) },
      { api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: local(2026, 12, 9, 9, 50) }
    ]);
    expect(lines.map(line => [line.api, line.text, line.breaking])).toEqual([
      ['acme-payments', 'acme-payments v3.0.0 → v3.1.0 · 0 cassant · 2026-12-11', false],
      ['acme-payments', 'acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09', true]]);
    expect(new Set(lines.map(line => line.key)).size).toBe(2);
  });
});
