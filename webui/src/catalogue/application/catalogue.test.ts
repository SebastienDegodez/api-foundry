import { describe, expect, it } from 'vitest';
import { ageText, catalogueRows, countsText, recentDivergenceLines, reliabilityLines, verificationText, recentChangeLines, verifiedOnText } from './catalogue';
import { auditText, divergencesText, importText, ownerText } from '../../shared/kernel/apiFacts';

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

  it('writes one card per API, in the order Foundry listed them: what says which API it is, and nothing of its other facts', () => {
    expect(catalogueRows(label, [
      { name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] }, importedAt: local(2026, 12, 9, 10, 12),
        audit: { errors: 2, warnings: 5, auditedAt: local(2026, 12, 9, 10, 20), failedAt: null }, breaking: true },
      { name: 'orders-events', version: '1.0.0', protocol: 'EVENT', owner: { kind: 'unknown', teams: [] }, importedAt: null }
    ])).toEqual([
      { key: 'acme-payments 2.3.0', name: 'acme-payments', protocol: 'ui.catalogue.protocol.REST', protocolKey: 'rest', owner: 'payments-team', kind: 'team',
        version: 'v2.3.0', description: null, breaking: 'ui.catalogue.breaking', opens: 'operations' },
      { key: 'orders-events 1.0.0', name: 'orders-events', protocol: 'ui.catalogue.protocol.EVENT', protocolKey: 'event', owner: 'ui.catalogue.owner.unknown', kind: 'unknown',
        version: 'v1.0.0', description: null, breaking: null, opens: 'operations' }
    ]);
  });

  // The page of its operations (FR-103, EP-001-S24), else its « Changements »; an API no team owns has a page to claim it (A4.2).
  it.each([
    ['REST', 'team', 'operations'], ['EVENT', 'team', 'operations'], ['GRAPHQL', 'team', 'operations'], ['GRPC', 'team', 'operations'], ['SOAP_HTTP', 'team', 'changes'], ['SOAP_HTTP', 'unknown', 'changes'], ['SOAP_HTTP', 'common', 'operations']
  ] as const)('opens, from the card of a %s API of owner %s, its page « %s »', (protocol, kind, opens) => {
    expect(catalogueRows(label, [{ name: 'a', version: '1', protocol, owner: { kind, teams: [] } }])[0]?.opens).toBe(opens);
  });

  // EP-001-S15 (FR-107): an API seen only in the traffic is « sans contrat » and opens its proposed contract.
  it('writes an API without contract « sans contrat » in place of its version, and opens its proposed contract', () => {
    const [row] = catalogueRows(label, [{ name: 'loyalty-points', version: '0.1.0', protocol: 'REST', owner: { kind: 'team', teams: ['loyalty-team'] },
      proposedContract: { state: 'inReview', at: local(2026, 12, 4, 9, 30) } }]);
    expect([row?.version, row?.opens]).toEqual(['ui.catalogue.withoutContract', 'proposed']);
  });

  // EP-001-S18 (FR-102): the description the contract writes of the API, as written; none when it writes none, never a stand-in.
  it.each([
    ['Paiements, remboursements et moyens de paiement des clients.', 'Paiements, remboursements et moyens de paiement des clients.'],
    ['<b>Paiements</b> **bold**', '<b>Paiements</b> **bold**'],
    ['', null],
    [null, null],
    [undefined, null]
  ])('shows the description %j of the API as %j, never a stand-in', (description, shown) => {
    expect(catalogueRows(label, [{ name: 'acme-geo', version: '1.0.0', protocol: 'REST', owner: { kind: 'common', teams: [] }, description }])[0]?.description).toBe(shown);
  });

  // EP-001-S10 (FR-102, NFR-02, NFR-03): the divergences Foundry counted and how long ago they were checked, the accepted
  // ones only once there is one; « pas de trafic observé », never « 0 écart », when no traffic was observed.
  const divergences = (key: string, ...parameters: unknown[]) => ({
    'ui.catalogue.divergences.none': '0 écart contrat / trafic',
    'ui.catalogue.divergences.breaking.zero': `${parameters[0]} écart cassant`,
    'ui.catalogue.divergences.breaking.one': `${parameters[0]} écart cassant`,
    'ui.catalogue.divergences.breaking.many': `${parameters[0]} écarts cassants`,
    'ui.catalogue.divergences.nonBreaking.zero': `${parameters[0]} non cassant`,
    'ui.catalogue.divergences.nonBreaking.one': `${parameters[0]} non cassant`,
    'ui.catalogue.divergences.nonBreaking.many': `${parameters[0]} non cassants`,
    'ui.catalogue.divergences.counts': `${parameters[0]} · ${parameters[1]}`,
    'ui.catalogue.divergences.accepted.one': `${parameters[0]}, dont ${parameters[1]} accepté`,
    'ui.catalogue.divergences.accepted.many': `${parameters[0]}, dont ${parameters[1]} acceptés`,
    'ui.catalogue.divergences.checked': `${parameters[0]} · ${parameters[1]}`,
    'ui.catalogue.divergences.notObserved': 'pas de trafic observé',
    'ui.catalogue.verified': `vérifié il y a ${parameters[0]}`,
    'ui.catalogue.age.hours': `${parameters[0]} h`,
    'ui.catalogue.age.minutes': `${parameters[0]} min`
  })[key] ?? key;

  it.each([
    [{ breaking: 0, nonBreaking: 0, accepted: 0, checkedAt: local(2026, 12, 9, 8, 0), ageMinutes: 120 }, '0 écart contrat / trafic · vérifié il y a 2 h'],
    [{ breaking: 1, nonBreaking: 3, accepted: 0, checkedAt: local(2026, 12, 9, 8, 0), ageMinutes: 40 }, '1 écart cassant · 3 non cassants · vérifié il y a 40 min'],
    [{ breaking: 1, nonBreaking: 3, accepted: 1, checkedAt: local(2026, 12, 9, 8, 0), ageMinutes: 40 },
      '1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min'],
    [{ breaking: 0, nonBreaking: 2, accepted: 2, checkedAt: local(2026, 12, 9, 8, 0), ageMinutes: 40 },
      '0 écart cassant · 2 non cassants, dont 2 acceptés · vérifié il y a 40 min'],
    [{ breaking: 2, nonBreaking: 1, accepted: null, checkedAt: local(2026, 12, 9, 8, 0), ageMinutes: 65 }, '2 écarts cassants · 1 non cassant · vérifié il y a 1 h 5 min'],
    [{ breaking: null, nonBreaking: null, accepted: null, checkedAt: null, ageMinutes: null }, 'pas de trafic observé'],
    [null, 'pas de trafic observé'],
    [undefined, 'pas de trafic observé']
  ])('writes the divergences %j as « %s », a dated fact, never a verdict', (counted, text) => {
    expect(divergencesText(divergences, counted)).toBe(text);
  });

  // EP-001-S03 (FR-102, NFR-03): the two numbers and the date, « pas encore audité », the failure dated beside the last
  // summary, or alone; never a detail of the audit. « 0 erreur » and « 1 erreur » in French, « 0 errors » in English: the
  // message files decide, by the keys zero, one and many.
  const audits = (key: string, ...parameters: unknown[]) => ({
    'ui.catalogue.audit.summary': `audit : ${parameters[0]}, ${parameters[1]} · audité le ${parameters[2]} à ${parameters[3]}`,
    'ui.catalogue.audit.errors.zero': `${parameters[0]} erreur`,
    'ui.catalogue.audit.errors.one': `${parameters[0]} erreur`,
    'ui.catalogue.audit.errors.many': `${parameters[0]} erreurs`,
    'ui.catalogue.audit.warnings.zero': `${parameters[0]} avertissement`,
    'ui.catalogue.audit.warnings.one': `${parameters[0]} avertissement`,
    'ui.catalogue.audit.warnings.many': `${parameters[0]} avertissements`,
    'ui.catalogue.audit.notYet': 'pas encore audité',
    'ui.catalogue.audit.lastFailed': `${parameters[0]} · dernier audit en échec le ${parameters[1]} à ${parameters[2]}`,
    'ui.catalogue.audit.failed': `audit en échec le ${parameters[0]} à ${parameters[1]}`
  })[key] ?? key;

  it.each([
    [{ errors: 2, warnings: 5, auditedAt: local(2026, 12, 9, 10, 20), failedAt: null }, 'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20'],
    [{ errors: 0, warnings: 3, auditedAt: local(2026, 12, 9, 11, 10), failedAt: null }, 'audit : 0 erreur, 3 avertissements · audité le 2026-12-09 à 11:10'],
    [{ errors: 2, warnings: 1, auditedAt: local(2026, 12, 9, 10, 20), failedAt: null }, 'audit : 2 erreurs, 1 avertissement · audité le 2026-12-09 à 10:20'],
    [{ errors: 2, warnings: 5, auditedAt: local(2026, 12, 9, 10, 20), failedAt: local(2026, 12, 9, 11, 10) },
      'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20 · dernier audit en échec le 2026-12-09 à 11:10'],
    [{ errors: null, warnings: null, auditedAt: null, failedAt: local(2026, 12, 9, 10, 20) }, 'audit en échec le 2026-12-09 à 10:20'],
    [{ errors: null, warnings: null, auditedAt: null, failedAt: null }, 'pas encore audité'],
    [undefined, 'pas encore audité']
  ])('writes the audit %j as « %s »', (audit, text) => {
    expect(auditText(audits, audit)).toBe(text);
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
    ], () => 'never written');
    expect(lines.map(line => [line.api, line.text, line.breaking, line.verdict])).toEqual([
      ['acme-payments', 'acme-payments v3.0.0 → v3.1.0 · 0 cassant · 2026-12-11', false, 'ui.catalogue.recent.compatible'],
      ['acme-payments', 'acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09', true, 'ui.catalogue.recent.breaking']]);
    expect(new Set(lines.map(line => line.key)).size).toBe(2);
  });
  // EP-001-S21 (Q1): the change Foundry chose, written with the words of the « Changements » page, and the others counted.
  it.each([
    [undefined, undefined, null],
    [null, 3, null],
    [{ part: 'response', location: ['body', 'status'], kind: 'enum-value', value: 'PENDING', sign: 'removed', verdict: 'breaking' }, 0, 'written enum-value PENDING'],
    [{ part: 'response', location: ['body', 'status'], kind: 'enum-value', value: 'PENDING', sign: 'removed', verdict: 'breaking' }, undefined, 'written enum-value PENDING'],
    [{ part: 'response', location: ['body', 'status'], kind: 'enum-value', value: 'PENDING', sign: 'removed', verdict: 'breaking' }, 1, 'ui.catalogue.recent.others.one|written enum-value PENDING|1'],
    [{ part: 'response', location: ['body', 'status'], kind: 'enum-value', value: 'PENDING', sign: 'removed', verdict: 'breaking' }, 1240, 'ui.catalogue.recent.others.many|written enum-value PENDING|1\u202F240']
  ])('says what a version proposed changes from the change %j and %s others: %s', (headline, otherChanges, said) => {
    const [line] = recentChangeLines(label, [{ api: 'acme-orders', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1,
      comparedAt: local(2026, 12, 9, 9, 50), headline, otherChanges }], change => `written ${change.kind} ${change.value}`);
    expect(line?.said).toBe(said);
  });

  // EP-001-S21 (Q3): each divergence no team accepted, in Foundry's order, written with the words of its rule, dated by its day.
  it('writes each divergence as « API · operation · what the rule says · day », in the order Foundry gave, after the chip « écart »', () => {
    const lines = recentDivergenceLines(label, [
      { api: 'acme-orders', operation: 'GET /orders/{id}', rule: 'value-outside-enum', part: '200', field: 'status', seenAt: local(2026, 12, 9, 8, 0) },
      { api: 'acme-orders', operation: 'POST /orders', rule: 'status-not-declared', part: '409', field: '', seenAt: local(2026, 12, 8, 10, 0) }
    ]);
    expect(lines.map(line => [line.api, line.text, line.verdict])).toEqual([
      ['acme-orders', 'ui.catalogue.recent.divergence.line|acme-orders|GET /orders/{id}|ui.audit.rule.value-outside-enum|status|2026-12-09', 'ui.catalogue.recent.divergence'],
      ['acme-orders', 'ui.catalogue.recent.divergence.line|acme-orders|POST /orders|ui.audit.rule.status-not-declared|409|2026-12-08', 'ui.catalogue.recent.divergence']]);
    expect(new Set(lines.map(line => line.key)).size).toBe(2);
    expect([recentDivergenceLines(label, undefined), recentDivergenceLines(label, null)]).toEqual([[], []]);
  });

  // EP-001-S21 (Q2): « changement cassant » on the card of an API a version proposed of breaks; nothing otherwise.
  it.each([[true, 'ui.catalogue.breaking'], [false, null], [undefined, null]])('writes the badge of an API whose breaking is %s as %s', (breaking, badge) => {
    const [row] = catalogueRows(label, [{ name: 'a', version: '1', protocol: 'REST', owner: { kind: 'team', teams: ['orders-team'] }, breaking }]);
    expect(row?.breaking).toBe(badge);
  });

  // EP-001-S19 (FR-101): what Foundry counted, written with the count forms of the message files; nothing when it did not.
  it.each([
    [{ apis: 24, teams: 6, scopes: { all: 24, mine: 12, common: 5 } }, 'ui.catalogue.counts|ui.catalogue.count.apis.many|24|ui.catalogue.count.teams.many|6'],
    [{ apis: 1, teams: 1, scopes: { all: 1, mine: 0, common: 0 } }, 'ui.catalogue.counts|ui.catalogue.count.apis.one|1|ui.catalogue.count.teams.one|1'],
    [{ apis: 0, teams: 0, scopes: { all: 0, mine: 0, common: 0 } }, 'ui.catalogue.counts|ui.catalogue.count.apis.zero|0|ui.catalogue.count.teams.zero|0'],
    [null, null],
    [undefined, null]
  ])('writes the counts %j of the header as %s', (counts, text) => {
    expect(countsText(label, counts)).toBe(text);
  });

  // EP-001-S20 (FR-102, FR-104): the counts of « Qualité », Foundry's counts as they are, no line before the first pass.
  it('writes the three counts of the whole catalogue, and none before the first pass', () => {
    expect(reliabilityLines(label, { trafficConfronted: { count: 21, of: 24 }, replayedExamples: 1312, owned: { count: 19, of: 24 } })).toEqual([
      { key: 'trafficConfronted', label: 'ui.catalogue.reliability.trafficConfronted', value: 'ui.catalogue.reliability.share|21|24' },
      { key: 'replayedExamples', label: 'ui.catalogue.reliability.replayedExamples', value: '1\u202F312' },
      { key: 'owned', label: 'ui.catalogue.reliability.owned', value: 'ui.catalogue.reliability.share|19|24' }]);
    expect([reliabilityLines(label, null), reliabilityLines(label, undefined)]).toEqual([null, null]);
  });
});
