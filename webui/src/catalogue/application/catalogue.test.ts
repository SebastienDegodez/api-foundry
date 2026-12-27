import { describe, expect, it } from 'vitest';
import { ageText, auditText, catalogueRows, countsText, divergencesText, examplesText, importText, ownerText, proposalText, recentDivergenceLines, reliabilityLines, scopeText, verificationText, recentChangeLines, verifiedOnText } from './catalogue';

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

  it('writes one row per API, in the order Foundry listed them, with the dated summary of its audit', () => {
    expect(catalogueRows(label, [
      { name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] }, importedAt: local(2026, 12, 9, 10, 12),
        audit: { errors: 2, warnings: 5, auditedAt: local(2026, 12, 9, 10, 20), failedAt: null },
        divergences: { breaking: 0, nonBreaking: 0, accepted: 0, checkedAt: local(2026, 12, 9, 8, 0), ageMinutes: 120 },
        examples: { reviewed: 12, deliveredAt: local(2026, 12, 8, 16, 30), verified: 3, verifiedAt: local(2026, 12, 8, 6, 10) } },
      { name: 'legacy-invoices', version: '1.0.0', protocol: 'REST', owner: { kind: 'unknown', teams: [] }, importedAt: null,
        audit: { errors: null, warnings: null, auditedAt: null, failedAt: local(2026, 12, 9, 10, 20) } }
    ])).toEqual([
      { key: 'acme-payments 2.3.0', name: 'acme-payments', protocol: 'ui.catalogue.protocol.REST', owner: 'payments-team', kind: 'team', version: 'v2.3.0', description: null, imported: 'ui.catalogue.imported|2026-12-09|10:12',
        audit: 'ui.catalogue.audit.summary|ui.catalogue.audit.errors.many|2|ui.catalogue.audit.warnings.many|5|2026-12-09|10:20', auditFailed: false, proposal: null,
        divergences: 'ui.catalogue.divergences.checked|ui.catalogue.divergences.none|ui.catalogue.verified|ui.catalogue.age.hours|2', operations: true,
        examples: 'ui.catalogue.examples.dated|ui.catalogue.examples.verified.many|3|2026-12-08', protocolKey: 'rest', divergencesTone: 'ok', auditTone: 'warn', examplesTone: 'ok', breaking: null, scores: [], contribution: null },
      { key: 'legacy-invoices 1.0.0', name: 'legacy-invoices', protocol: 'ui.catalogue.protocol.REST', owner: 'ui.catalogue.owner.unknown', kind: 'unknown', version: 'v1.0.0', description: null, imported: 'ui.catalogue.importedUnknown',
        audit: 'ui.catalogue.audit.failed|2026-12-09|10:20', auditFailed: true, proposal: null, divergences: 'ui.catalogue.divergences.notObserved',
        operations: true, examples: 'ui.catalogue.examples.zero|0', protocolKey: 'rest', divergencesTone: 'none', auditTone: 'warn', examplesTone: 'none', breaking: null, scores: [], contribution: null }
    ]);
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

  // EP-001-S16 (FR-101, Q1): an Events or GraphQL API is labelled with its protocol and shows no audit line and no divergence
  // line, its contract being no OpenAPI one; whether it opens a page of operations is EP-001-S24's, below.
  it.each([
    ['EVENT', 'ui.catalogue.protocol.EVENT'],
    ['GRAPHQL', 'ui.catalogue.protocol.GRAPHQL']
  ])('labels an API served as %s with its protocol, without any audit or divergence', (protocol, text) => {
    const [row] = catalogueRows(label, [{ name: 'orders-events', version: '1.2.0', protocol, owner: { kind: 'team', teams: ['logistics-team'] },
      importedAt: null, audit: { errors: null, warnings: null, auditedAt: null, failedAt: null } }]);
    expect([row?.protocol, row?.audit, row?.auditFailed, row?.divergences]).toEqual([text, null, false, null]);
    expect([row?.protocolKey, row?.auditTone, row?.divergencesTone]).toEqual([protocol.toLowerCase(), null, null]);
  });

  // A4.2 (AC-01): of an API no team owns, its name, its protocol, its version and its import date alone, whatever Foundry answers.
  it.each(['REST', 'EVENT'])('writes the four facts alone of an API served as %s that no team owns', protocol => {
    const [row] = catalogueRows(label, [{ name: 'api-stock', version: '1.4.0', protocol, owner: { kind: 'common', teams: [] }, importedAt: null,
      audit: { errors: 2, warnings: 5, auditedAt: '2026-12-09T10:20:00Z', failedAt: '2026-12-09T10:20:00Z' },
      divergences: { breaking: 1, nonBreaking: 0, accepted: 0, checkedAt: null, ageMinutes: 5 } }]);
    expect(row).toEqual({
      key: 'api-stock 1.4.0', name: 'api-stock', protocol: `ui.catalogue.protocol.${protocol}`, protocolKey: protocol.toLowerCase(), owner: 'ui.catalogue.owner.common',
      kind: 'common', version: 'v1.4.0', description: null, imported: 'ui.catalogue.importedUnknown', audit: null, auditFailed: false, proposal: null,
      divergences: null, operations: false, examples: null, divergencesTone: null, auditTone: null, examplesTone: 'none', breaking: null, scores: [], contribution: null
    });
  });

  // Q1: the audit reads OpenAPI contracts only, so an Events or GraphQL API is never marked as a failed audit, even when a
  // failure date reaches the page.
  it.each(['EVENT', 'GRAPHQL'])('never marks an API served as %s as a failed audit', protocol => {
    const [row] = catalogueRows(label, [{ name: 'orders-events', version: '1.2.0', protocol, owner: { kind: 'team', teams: ['orders-team'] },
      importedAt: null, audit: { errors: null, warnings: null, auditedAt: null, failedAt: '2026-12-09T10:20:00Z' } }]);
    expect(row?.auditFailed).toBe(false);
  });

  // EP-001-S24 (AC-04): the page of an Events API lists its operations by their direction, so its card opens it; a GraphQL
  // API has no page of its operations yet.
  it.each([['EVENT', true], ['GRAPHQL', false]])('opens the page of the operations of an API served as %s: %s', (protocol, operations) => {
    const [row] = catalogueRows(label, [{ name: 'orders-events', version: '1.2.0', protocol: protocol as string, owner: { kind: 'team', teams: ['orders-team'] }, importedAt: null }]);
    expect(row?.operations).toBe(operations);
  });

  // EP-001-S15 (FR-107, NFR-02, NFR-03): an API seen only in the traffic is « sans contrat », with the dated review of its
  // proposed contract; never the reason of a rejection nor who decided, which Foundry does not send.
  it('writes an API without contract « sans contrat », with the dated review of its proposed contract instead of an import date', () => {
    expect(catalogueRows(label, [
      { name: 'loyalty-points', version: '0.1.0', protocol: 'REST', owner: { kind: 'team', teams: ['loyalty-team'] }, importedAt: null,
        audit: { errors: null, warnings: null, auditedAt: null, failedAt: null }, proposedContract: { state: 'inReview', at: local(2026, 12, 4, 9, 30) } }
    ])).toEqual([
      { key: 'loyalty-points 0.1.0', name: 'loyalty-points', protocol: 'ui.catalogue.protocol.REST', owner: 'loyalty-team', kind: 'team', version: 'v0.1.0', description: null, imported: 'ui.catalogue.withoutContract',
        audit: 'ui.catalogue.audit.notYet', auditFailed: false, proposal: 'ui.catalogue.proposal.inReview|2026-12-04',
        divergences: 'ui.catalogue.divergences.notObserved', operations: false, examples: 'ui.catalogue.examples.zero|0',
        protocolKey: 'rest', divergencesTone: 'none', auditTone: 'none', examplesTone: 'none', breaking: null, scores: [], contribution: null }
    ]);
  });

  // EP-001-S07 (FR-102, FR-104): the examples a person reviewed and a merged pull request delivered, dated by the day the
  // last of them merged; « aucun exemple relu et livré » otherwise; never « vérifié » while none is verified (AC-03).
  const examples = (key: string, ...parameters: unknown[]) => ({
    'ui.catalogue.examples.zero': 'aucun exemple relu et livré',
    'ui.catalogue.examples.one': `${parameters[0]} exemple relu et livré`,
    'ui.catalogue.examples.many': `${parameters[0]} exemples relus et livrés`,
    'ui.catalogue.examples.dated': `${parameters[0]} au ${parameters[1]}`,
    'ui.catalogue.examples.verified.one': `${parameters[0]} exemple vérifié dans Microcks`,
    'ui.catalogue.examples.verified.many': `${parameters[0]} exemples vérifiés dans Microcks`,
    'ui.catalogue.examples.verifiedMessages.one': `${parameters[0]} message exemple vérifié`,
    'ui.catalogue.examples.verifiedMessages.many': `${parameters[0]} messages exemples vérifiés`
  })[key] ?? key;
  const reviewedOnly = (reviewed: number, deliveredAt: string | null) => ({ reviewed, deliveredAt, verified: 0, verifiedAt: null });

  it.each([
    [reviewedOnly(12, local(2026, 12, 8, 16, 30)), '12 exemples relus et livrés au 2026-12-08'],
    [reviewedOnly(1, local(2026, 12, 5, 9, 0)), '1 exemple relu et livré au 2026-12-05'],
    [reviewedOnly(0, null), 'aucun exemple relu et livré'],
    [reviewedOnly(3, 'not a date'), '3 exemples relus et livrés'],
    [null, 'aucun exemple relu et livré'],
    [undefined, 'aucun exemple relu et livré']
  ])('writes the examples reviewed and delivered %j as « %s », never « vérifié » while none is verified', (counted, text) => {
    expect(examplesText(examples, counted, 'REST')).toBe(text);
    expect(examplesText(examples, counted, 'REST')).not.toMatch(/vérifié/);
  });

  // EP-001-S13 (FR-102, AC-02, AC-maquette-1): once some are verified, the card counts them, dated by the most recent of
  // their last tests: « 48 exemples vérifiés dans Microcks au 2026-12-08 », « 12 messages exemples vérifiés au … » for an
  // Events API.
  it.each([
    [{ reviewed: 5, deliveredAt: local(2026, 12, 4, 0, 0), verified: 3, verifiedAt: local(2026, 12, 8, 6, 10) }, 'REST', '3 exemples vérifiés dans Microcks au 2026-12-08'],
    [{ reviewed: 48, deliveredAt: local(2026, 12, 4, 0, 0), verified: 48, verifiedAt: local(2026, 12, 8, 0, 0) }, 'REST', '48 exemples vérifiés dans Microcks au 2026-12-08'],
    [{ reviewed: 12, deliveredAt: local(2026, 12, 4, 0, 0), verified: 12, verifiedAt: local(2026, 12, 8, 0, 0) }, 'EVENT', '12 messages exemples vérifiés au 2026-12-08'],
    [{ reviewed: 2, deliveredAt: local(2026, 12, 4, 0, 0), verified: 1, verifiedAt: local(2026, 12, 8, 0, 0) }, 'EVENT', '1 message exemple vérifié au 2026-12-08'],
    [{ reviewed: 2, deliveredAt: local(2026, 12, 4, 0, 0), verified: 1, verifiedAt: 'not a date' }, 'GRAPHQL', '1 exemple vérifié dans Microcks']
  ])('counts the verified examples %j of a %s API as « %s »', (counted, protocol, text) => {
    expect(examplesText(examples, counted, protocol)).toBe(text);
  });

  const proposals = (key: string, ...parameters: unknown[]) => ({
    'ui.catalogue.proposal.inReview': `contrat proposé : en revue depuis le ${parameters[0]}`,
    'ui.catalogue.proposal.accepted': `contrat proposé : accepté le ${parameters[0]}`,
    'ui.catalogue.proposal.rejected': `contrat proposé : rejeté le ${parameters[0]}`
  })[key] ?? key;

  it.each([
    [{ state: 'inReview' as const, at: local(2026, 12, 4, 9, 30) }, 'contrat proposé : en revue depuis le 2026-12-04'],
    [{ state: 'accepted' as const, at: local(2026, 12, 5, 11, 0) }, 'contrat proposé : accepté le 2026-12-05'],
    [{ state: 'rejected' as const, at: local(2026, 12, 6, 16, 45) }, 'contrat proposé : rejeté le 2026-12-06'],
    [{ state: 'rejected' as const, at: 'not a date' }, 'contrat proposé : rejeté le '],
    [null, null],
    [undefined, null]
  ])('writes the review of the proposed contract %j as « %s », by its day', (proposal, text) => {
    expect(proposalText(proposals, proposal)).toBe(text);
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

  // The tone of each fact of a card (the dot before it, as the mock-up shows): green when nothing is to look at, amber
  // when something is, none when there is nothing to say yet. Foundry's counts, never counted again.
  it.each([
    [{ breaking: 0, nonBreaking: 0, accepted: 0, checkedAt: null, ageMinutes: 5 }, 'ok'],
    [{ breaking: 1, nonBreaking: 0, accepted: 0, checkedAt: null, ageMinutes: 5 }, 'warn'],
    [{ breaking: 0, nonBreaking: 2, accepted: 0, checkedAt: null, ageMinutes: 5 }, 'warn'],
    [{ breaking: 0, nonBreaking: 2, accepted: 1, checkedAt: null, ageMinutes: 5 }, 'warn'],
    [{ breaking: 1, nonBreaking: 1, accepted: 2, checkedAt: null, ageMinutes: 5 }, 'ok'],
    [{ breaking: 0, nonBreaking: 1, accepted: null, checkedAt: null, ageMinutes: 5 }, 'warn'],
    [{ breaking: null, nonBreaking: null, accepted: null, checkedAt: null, ageMinutes: null }, 'none'],
    [null, 'none']
  ])('tones the divergences %j %s, the accepted ones left out', (divergences, tone) => {
    const [row] = catalogueRows(label, [{ name: 'a', version: '1', protocol: 'REST', owner: { kind: 'team', teams: ['orders-team'] }, divergences }]);
    expect(row?.divergencesTone).toBe(tone);
  });

  it.each([
    [{ errors: 0, warnings: 3, auditedAt: '2026-12-09T10:20:00Z', failedAt: null }, 'ok'],
    [{ errors: 1, warnings: 0, auditedAt: '2026-12-09T10:20:00Z', failedAt: null }, 'warn'],
    [{ errors: 0, warnings: 0, auditedAt: '2026-12-09T10:20:00Z', failedAt: '2026-12-10T10:20:00Z' }, 'warn'],
    [{ errors: null, warnings: null, auditedAt: null, failedAt: '2026-12-10T10:20:00Z' }, 'warn'],
    [{ errors: null, warnings: null, auditedAt: null, failedAt: null }, 'none'],
    [{ errors: 0, warnings: 0, auditedAt: 'not a date', failedAt: null }, 'none'],
    [null, 'none']
  ])('tones the audit %j %s', (audit, tone) => {
    const [row] = catalogueRows(label, [{ name: 'a', version: '1', protocol: 'REST', owner: { kind: 'team', teams: ['orders-team'] }, audit }]);
    expect(row?.auditTone).toBe(tone);
  });

  // EP-001-S13: the dot is green only once some examples are verified; reviewed but none verified, nothing to say yet.
  it.each([
    [{ reviewed: 3, deliveredAt: null, verified: 1, verifiedAt: '2026-12-08T06:10:00Z' }, 'ok'],
    [{ reviewed: 3, deliveredAt: null, verified: 0, verifiedAt: null }, 'none'],
    [{ reviewed: 0, deliveredAt: null, verified: 0, verifiedAt: null }, 'none'],
    [null, 'none']
  ])('tones the examples %j %s', (examples, tone) => {
    const [row] = catalogueRows(label, [{ name: 'a', version: '1', protocol: 'EVENT', owner: { kind: 'team', teams: ['orders-team'] }, examples }]);
    expect(row?.examplesTone).toBe(tone);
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

  it.each([
    ['all' as const, 'ui.catalogue.scope.counted|ui.catalogue.scope.all|24'],
    ['mine' as const, 'ui.catalogue.scope.counted|ui.catalogue.scope.mine|12'],
    ['common' as const, 'ui.catalogue.scope.counted|ui.catalogue.scope.common|5']
  ])('writes the scope %s with the APIs Foundry counted for it: %s', (scope, text) => {
    expect(scopeText(label, scope, { apis: 3, teams: 2, scopes: { all: 24, mine: 12, common: 5 } })).toBe(text);
  });

  it('writes a scope under its name alone when Foundry counted nothing', () => {
    expect([scopeText(label, 'mine', null), scopeText(label, 'all', undefined)]).toEqual(['ui.catalogue.scope.mine', 'ui.catalogue.scope.all']);
  });

  // EP-001-S20 (FR-102, FR-104): the « Fiabilité du catalogue » panel, Foundry's counts as they are, no line before the first pass.
  it('writes the three counts of the « Fiabilité du catalogue » panel, and none before the first pass', () => {
    expect(reliabilityLines(label, { trafficConfronted: { count: 21, of: 24 }, replayedExamples: 1312, owned: { count: 19, of: 24 } })).toEqual([
      { key: 'trafficConfronted', label: 'ui.catalogue.reliability.trafficConfronted', value: 'ui.catalogue.reliability.share|21|24' },
      { key: 'replayedExamples', label: 'ui.catalogue.reliability.replayedExamples', value: '1\u202F312' },
      { key: 'owned', label: 'ui.catalogue.reliability.owned', value: 'ui.catalogue.reliability.share|19|24' }]);
    expect([reliabilityLines(label, null), reliabilityLines(label, undefined)]).toEqual([null, null]);
  });
});
