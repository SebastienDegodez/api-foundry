import { describe, expect, it, vi } from 'vitest';
import type { PartnerOpenings } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { apiHash, decidePartnerOpening, decisionLines, openedApi, pageNotFound, partnerApiLine, partnerApiLines, partnerRows, readPartnerApi, readPartnerOpenings } from './partners';

const labels = {
  'ui.partners.state.open': 'ouverte', 'ui.partners.state.internal': 'non ouverte',
  'ui.partners.open': 'Ouvrir à {0}', 'ui.partners.close': 'Refermer à {0}',
  'ui.partners.decision': '{0} · {1} · {2} · {3}', 'ui.partners.decision.opening': 'ouverture', 'ui.partners.decision.closing': 'fermeture',
  'ui.partnerPortal.version': 'version {0}', 'ui.partnerPortal.verified': 'vérifiée le {0}'
};

const openings: PartnerOpenings = {
  api: 'acme-payments',
  changeable: true,
  companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: true }, { company: 'orion-credit', name: 'Orion Credit', open: false }],
  decisions: [
    { by: 'Inès', at: '2026-12-10T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' },
    { by: 'Karim', at: '2026-12-09T08:30:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'closing' }
  ]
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
      { company: 'lumen-bank', name: 'Lumen Bank', open: true, state: 'ouverte', action: 'Refermer à Lumen Bank' },
      { company: 'orion-credit', name: 'Orion Credit', open: false, state: 'non ouverte', action: 'Ouvrir à Orion Credit' }
    ]);
  });

  it('writes the journal of the API, who, when, which company, opening or closing', () => {
    const zone = process.env.TZ;
    process.env.TZ = 'UTC';
    try {
      expect(decisionLines(labels, openings)).toEqual([
        { key: '2026-12-10T10:00:00Z lumen-bank opening Inès', text: 'Inès · 2026-12-10 10:00 · Lumen Bank · ouverture' },
        { key: '2026-12-09T08:30:00Z lumen-bank closing Karim', text: 'Karim · 2026-12-09 08:30 · Lumen Bank · fermeture' }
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

  it('reads one API from its gateway', async () => {
    const partnerApi = vi.fn(async () => ({ name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z' }));
    expect((await readPartnerApi(fakeFoundryApi({ partnerApi }), 'acme-payments')).version).toBe('2.3.0');
    expect(partnerApi).toHaveBeenCalledWith('acme-payments');
  });

  it('tells the page that does not exist for the person from any other refusal', () => {
    expect(pageNotFound({ message: 'Page introuvable', reason: 'PageNotFound' })).toBe(true);
    expect(pageNotFound({ message: 'Réservé', reason: 'NotAPartner' })).toBe(false);
    expect(pageNotFound({ message: 'Down' })).toBe(false);
  });

  it('reads the API a hash opens, and writes the hash of an API', () => {
    expect(openedApi('#partners/acme%20payments')).toBe('acme payments');
    expect(openedApi('#partners/%E0%A4%A')).toBe('%E0%A4%A');
    expect(openedApi('#partners/')).toBeNull();
    expect(openedApi('')).toBeNull();
    expect(openedApi('#catalogue')).toBeNull();
    expect(apiHash('acme payments')).toBe('#partners/acme%20payments');
  });
});
