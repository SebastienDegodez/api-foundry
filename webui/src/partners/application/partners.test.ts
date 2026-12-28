import { describe, expect, it, vi } from 'vitest';
import type { PartnerApiPage, PartnerOpenings, PartnerOperation } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import {
  apiHash, changesHash, decidePartnerOpening, decisionLines, openedPage, operationHash, pageNotFound, partnerApiLine, partnerApiLines, partnerContextFile,
  partnerFindings, partnerOperationLinks, partnerOperationPage, partnerRows, portalCompany, readPartnerApi, readPartnerOpenings, readPartnerOperation,
  readPartnerOperationContext, searchPartnerCatalogue, toolsHash
} from './partners';

const labels = {
  'ui.partners.state.open': 'ouverte', 'ui.partners.state.internal': 'non ouverte',
  'ui.partners.open': 'Ouvrir à {0}', 'ui.partners.close': 'Refermer à {0}',
  'ui.partners.decision': '{0} · {1} · {2} · {3}', 'ui.partners.decision.opening': 'ouverture', 'ui.partners.decision.closing': 'fermeture',
  'ui.partnerPortal.version': 'version {0}', 'ui.partnerPortal.verified': 'vérifiée le {0}',
  'ui.operations.place.query': 'requête', 'ui.operations.type.integer': 'entier', 'ui.operations.type.string': 'chaîne',
  'ui.operations.type.unit': '{0} en {1}', 'ui.operations.required': 'requis', 'ui.operations.optional': 'facultatif', 'ui.operations.separator': ' · ', 'ui.operations.rule.values': 'valeurs : {0}',
  'ui.operations.examples.nominal': 'nominal', 'ui.operations.examples.error': 'erreur {0}', 'ui.operations.examples.errorUnknown': 'erreur',
  'ui.operations.examples.technique': 'technique : {0}', 'ui.partnerPortal.technique.boundary-values': 'valeurs limites',
  'ui.partnerPortal.example.reviewed': 'relu par l\'équipe propriétaire le {0}', 'ui.partnerPortal.example.reviewedUndated': 'relu par l\'équipe propriétaire',
  'ui.partnerPortal.markdown.download': 'Télécharger {0}'
};

const openings: PartnerOpenings = {
  api: 'acme-payments',
  changeable: true,
  missingRightIn: null,
  companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: true }, { company: 'orion-credit', name: 'Orion Credit', open: false }],
  decisions: [
    { by: 'Inès', at: '2026-12-10T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' },
    { by: 'Karim', at: '2026-12-09T08:30:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'closing' }
  ],
  masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0
};

describe('the openings of an API to partner companies', () => {
  it('reads the tab of the API from its gateway', async () => {
    const partnerOpenings = vi.fn(async () => openings);
    expect(await readPartnerOpenings(fakeFoundryApi({ partnerOpenings }), 'acme-payments')).toBe(openings);
    expect(partnerOpenings).toHaveBeenCalledWith('acme-payments');
  });

  it('opens the API to a company, and closes it again, through its gateway', async () => {
    const openToPartner = vi.fn(async () => openings);
    const closeToPartner = vi.fn(async () => openings);
    const api = fakeFoundryApi({ openToPartner, closeToPartner });
    await decidePartnerOpening(api, 'acme-payments', 'lumen-bank', true);
    expect(openToPartner).toHaveBeenCalledWith('acme-payments', 'lumen-bank');
    expect(closeToPartner).not.toHaveBeenCalled();
    await decidePartnerOpening(api, 'acme-payments', 'orion-credit', false);
    expect(closeToPartner).toHaveBeenCalledWith('acme-payments', 'orion-credit');
  });

  it('writes each company, whether the API is open to it, and the move its owner team may make', () => {
    expect(partnerRows(labels, openings)).toEqual([
      { company: 'lumen-bank', name: 'Lumen Bank', open: true, awaiting: false, state: 'ouverte', action: 'Refermer à Lumen Bank' },
      { company: 'orion-credit', name: 'Orion Credit', open: false, awaiting: false, state: 'non ouverte', action: 'Ouvrir à Orion Credit' }
    ]);
  });

  it('writes the journal of the API, who, when, which company, opening or closing', () => {
    const zone = process.env.TZ;
    process.env.TZ = 'UTC';
    try {
      expect(decisionLines(labels, openings)).toEqual([
        { key: '2026-12-10T10:00:00Z lumen-bank opening Inès', text: 'Inès · 2026-12-10 · Lumen Bank · ouverture' },
        { key: '2026-12-09T08:30:00Z lumen-bank closing Karim', text: 'Karim · 2026-12-09 · Lumen Bank · fermeture' }
      ]);
    } finally {
      process.env.TZ = zone;
    }
  });

  it('keeps the instant as Foundry wrote it when it cannot read it', () => {
    expect(decisionLines(labels, { ...openings, decisions: [{ ...openings.decisions[0]!, at: 'soon' }] }).map(line => line.text)).toEqual(['Inès · soon · Lumen Bank · ouverture']);
  });
});

describe('the « Portail partenaires »', () => {
  it('writes each API open to the company, its version and the day it was verified, in the order Foundry gives', () => {
    const catalogue = { company: 'lumen-bank', name: 'Lumen Bank', apis: [
      { name: 'acme-billing', version: '1.0.0', verifiedAt: '2026-12-10T09:00:00Z' },
      { name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z' }
    ] };
    expect(partnerApiLines(labels, catalogue)).toEqual([
      { name: 'acme-billing', version: 'version 1.0.0', verified: 'vérifiée le 2026-12-10' },
      { name: 'acme-payments', version: 'version 2.3.0', verified: 'vérifiée le 2026-12-10' }
    ]);
    expect(partnerApiLine(labels, { name: 'acme-ledger', version: '1.4.0', verifiedAt: 'later' }).verified).toBe('vérifiée le later');
  });

  it('finds an API, an operation or a field, each a link to its page with what holds it (FR-602)', async () => {
    const api = { name: 'acme payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z' };
    const found = { total: 3, results: [
      { kind: 'api' as const, ...api, operation: null, field: null },
      { kind: 'operation' as const, ...api, operation: 'refunds.create', field: null },
      { kind: 'field' as const, ...api, operation: 'refunds.create', field: 'amount' }
    ] };
    const searchPartner = vi.fn(async () => found);
    expect(await searchPartnerCatalogue(fakeFoundryApi({ searchPartnerCatalogue: searchPartner }), 'a')).toBe(found);
    expect(searchPartner).toHaveBeenCalledWith('a');
    expect(partnerFindings({ 'ui.search.kind.api': 'API', 'ui.search.kind.operation': 'Opération', 'ui.search.kind.field': 'Champ' }, found)).toEqual([
      { key: 'api acme payments', text: 'acme payments', href: '#partners/acme%20payments', kind: 'API', within: '' },
      { key: 'operation refunds.create acme payments', text: 'refunds.create', href: '#partners/acme%20payments/refunds.create', kind: 'Opération', within: 'acme payments' },
      { key: 'field amount refunds.create acme payments', text: 'amount', href: '#partners/acme%20payments/refunds.create', kind: 'Champ', within: 'refunds.create · acme payments' }
    ]);
  });

  it('reads one API from its gateway', async () => {
    const partnerApi = vi.fn(async () => ({ name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z', description: null, operations: [] }));
    expect((await readPartnerApi(fakeFoundryApi({ partnerApi }), 'acme-payments')).version).toBe('2.3.0');
    expect(partnerApi).toHaveBeenCalledWith('acme-payments');
  });

  it('tells the page that does not exist for the person from any other refusal', () => {
    expect(pageNotFound({ message: 'Page introuvable', reason: 'PageNotFound' })).toBe(true);
    expect(pageNotFound({ message: 'Réservé', reason: 'NotAPartner' })).toBe(false);
    expect(pageNotFound({ message: 'Down' })).toBe(false);
  });

  it('reads the page a hash opens, an API or one of its operations, and writes the hash of each', () => {
    expect(openedPage('#partners/acme%20payments')).toEqual({ api: 'acme payments', operation: null });
    expect(openedPage('#partners/acme-payments/refunds.create')).toEqual({ api: 'acme-payments', operation: 'refunds.create' });
    expect(openedPage('#partners/acme-payments/refunds%2Fcreate')).toEqual({ api: 'acme-payments', operation: 'refunds/create' });
    expect(openedPage('#partners/%E0%A4%A/%E0%A4%A')).toEqual({ api: '%E0%A4%A', operation: '%E0%A4%A' });
    expect(openedPage('#partner-changes/acme%20payments')).toEqual({ api: 'acme payments', operation: null, changes: true });
    expect(openedPage('#partner-changes/')).toBeNull();
    expect(openedPage('#partner-tools/acme%20payments')).toEqual({ api: 'acme payments', operation: null, tools: true });
    expect(openedPage('#partner-tools/acme-payments/refunds%2Fcreate')).toEqual({ api: 'acme-payments', operation: 'refunds/create', tools: true });
    expect(openedPage('#partner-tools/')).toBeNull();
    expect(toolsHash('acme payments', null)).toBe('#partner-tools/acme%20payments');
    expect(toolsHash('acme payments', 'refunds/create')).toBe('#partner-tools/acme%20payments/refunds%2Fcreate');
    expect(openedPage('#partners/partner-changes/acme-payments')).toEqual({ api: 'partner-changes', operation: 'acme-payments' });
    expect(changesHash('acme payments')).toBe('#partner-changes/acme%20payments');
    expect(openedPage('#partners/')).toBeNull();
    expect(openedPage('#partners//refunds.create')).toBeNull();
    expect(openedPage('')).toBeNull();
    expect(openedPage('#catalogue')).toBeNull();
    expect(openedPage('#catalogue/partners/acme-payments')).toBeNull();
    expect(apiHash('acme payments')).toBe('#partners/acme%20payments');
    expect(operationHash('acme payments', 'refunds/create')).toBe('#partners/acme%20payments/refunds%2Fcreate');
  });

  it('names the company whose portal an address opens (FR-603)', () => {
    expect(portalCompany('#portal/lumen-bank')).toBe('lumen-bank');
    expect(portalCompany('#portal/Lumen%20Bank/autre')).toBe('Lumen Bank/autre');
    expect(['#portal/', '#portal', '', '#partners/lumen-bank', '#catalogue#portal/lumen-bank'].map(portalCompany)).toEqual([null, null, null, null, null]);
  });
});

const refunds: PartnerOperation = {
  api: 'acme-payments', version: '2.3.0', verifiedAt: '2027-01-06T09:05:00Z', operation: 'refunds.create', key: 'POST /refunds',
  group: 'remboursements', description: 'Rembourse un paiement.',
  fields: [
    { name: 'dryRun', place: 'query', type: { kind: 'string', items: null, format: null, unit: null }, required: false,
      rules: { values: ['oui', 'non'], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null } },
    { name: 'amount', place: 'body', type: { kind: 'integer', items: null, format: null, unit: 'centimes' }, required: true,
      rules: { values: [], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null } }
  ],
  examples: [
    { example: 'remboursement-partiel-25-eur', kind: 'nominal', status: null, technique: 'boundary-values', reviewedAt: '2027-01-05T10:00:00Z' },
    { example: 'devise-inconnue', kind: 'error', status: '422', technique: 'declared-error', reviewedAt: null },
    { example: 'sans-statut', kind: 'error', status: null, technique: 'boundary-values', reviewedAt: 'unreadable' }
  ]
};

describe('the open part of an API at the « Portail partenaires »', () => {
  it('lists the operations of an API, each a link to its page, with its key and its group', () => {
    const page: PartnerApiPage = {
      name: 'acme payments', version: '2.3.0', verifiedAt: '2027-01-06T09:05:00Z', description: null,
      operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' }, { operation: 'ping', key: 'GET /ping', group: null }]
    };
    expect(partnerOperationLinks(page)).toEqual([
      { name: 'refunds.create', href: '#partners/acme%20payments/refunds.create', key: 'POST /refunds', group: 'remboursements' },
      { name: 'ping', href: '#partners/acme%20payments/ping', key: 'GET /ping', group: null }
    ]);
  });

  it('reads one operation from its gateway, and its Markdown for an agent', async () => {
    const partnerOperation = vi.fn(async () => refunds);
    const partnerOperationContext = vi.fn(async () => '# refunds.create');
    const api = fakeFoundryApi({ partnerOperation, partnerOperationContext });
    expect(await readPartnerOperation(api, 'acme-payments', 'refunds.create')).toBe(refunds);
    expect(partnerOperation).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    expect(await readPartnerOperationContext(api, 'acme-payments', 'GET /refunds')).toBe('# refunds.create');
    expect(partnerOperationContext).toHaveBeenCalledWith('acme-payments', 'GET /refunds');
  });

  it('gives the Markdown of an operation as a file to download, named after the operation', () => {
    expect(partnerContextFile(labels, 'refunds.create', '# refunds.create\n« relu »')).toEqual({
      name: 'refunds.create.md', text: 'Télécharger refunds.create.md',
      href: 'data:text/markdown;charset=utf-8,%23%20refunds.create%0A%C2%AB%20relu%20%C2%BB'
    });
    expect(partnerContextFile(labels, 'GET /refunds/{id}', '').name).toBe('GET-refunds-id.md');
  });

  // The Markdown of the same page is written by Foundry in UTC: a day of the person's time zone would contradict it.
  it.each(['Pacific/Kiritimati', 'UTC', 'America/Los_Angeles'])('writes each day in UTC, as the Markdown of the page, for a person in %s', zone => {
    vi.stubEnv('TZ', zone);
    try {
      const page = partnerOperationPage(labels, { ...refunds, verifiedAt: '2027-01-06T23:30:00Z', examples: [{ ...refunds.examples[0]!, reviewedAt: '2027-01-05T00:30:00Z' }] });
      expect(page.api.verified).toBe('vérifiée le 2027-01-06');
      expect(page.examples[0]?.trace).toContain('le 2027-01-05');
    } finally {
      vi.unstubAllEnvs();
    }
  });

  it('writes the operation, its API, its fields and its verified examples, the review attributed to the owner team', () => {
    const zone = process.env.TZ;
    process.env.TZ = 'UTC';
    try {
      expect(partnerOperationPage(labels, refunds)).toEqual({
        name: 'refunds.create',
        api: { name: 'acme-payments', version: 'version 2.3.0', verified: 'vérifiée le 2027-01-06' },
        key: 'POST /refunds', group: 'remboursements', description: 'Rembourse un paiement.',
        fields: [
          { key: 'query dryRun', name: 'dryRun', place: 'requête', type: 'chaîne', rule: 'facultatif · valeurs : oui, non', meaning: { deprecated: null, description: null, values: [] } },
          { key: 'body amount', name: 'amount', place: null, type: 'entier en centimes', rule: 'requis', meaning: { deprecated: null, description: null, values: [] } }
        ],
        access: null,
        answers: null,
        examples: [
          { name: 'remboursement-partiel-25-eur', trace: 'nominal · technique : valeurs limites · relu par l\'équipe propriétaire le 2027-01-05' },
          { name: 'devise-inconnue', trace: 'erreur 422 · technique : declared-error · relu par l\'équipe propriétaire' },
          { name: 'sans-statut', trace: 'erreur · technique : valeurs limites · relu par l\'équipe propriétaire' }
        ]
      });
    } finally {
      process.env.TZ = zone;
    }
  });
});
