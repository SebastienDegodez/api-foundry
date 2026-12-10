import { describe, expect, it } from 'vitest';
import { catalogueRows, importText, ownerText, versionText } from './catalogue';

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
    ['2.3.0', 'v2.3.0'],
    ['v1.3.0', 'v1.3.0'],
    ['latest', 'latest']
  ])('writes the version %s as %s', (version, text) => {
    expect(versionText(version)).toBe(text);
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

  it('writes one row per API, in the order Foundry listed them', () => {
    expect(catalogueRows(label, [
      { name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] }, importedAt: local(2026, 12, 9, 10, 12) },
      { name: 'legacy-invoices', version: '1.0.0', protocol: 'REST', owner: { kind: 'unknown', teams: [] }, importedAt: null }
    ])).toEqual([
      { key: 'acme-payments 2.3.0', name: 'acme-payments', owner: 'payments-team', kind: 'team', version: 'v2.3.0', imported: 'ui.catalogue.imported|2026-12-09|10:12' },
      { key: 'legacy-invoices 1.0.0', name: 'legacy-invoices', owner: 'ui.catalogue.owner.unknown', kind: 'unknown', version: 'v1.0.0', imported: 'ui.catalogue.importedUnknown' }
    ]);
  });
});
