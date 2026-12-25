import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerCompanies, type PartnerCompany, type PartnerCompanyImported, type PartnerCompanyDeclaration, type PartnerCompanyDecision } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { AdminScreen } from './AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.partners.title': 'Entreprises partenaires', 'ui.admin.partners.company': 'Entreprise', 'ui.admin.partners.issuer': 'Émetteur d\'identité',
  'ui.admin.partners.administrator': 'Administrateur', 'ui.admin.partners.portal': 'Adresse du portail', 'ui.admin.partners.declaration': 'Déclaration',
  'ui.admin.partners.declared': 'déclarée par {0} le {1}', 'ui.admin.partners.none': 'Aucune entreprise partenaire déclarée pour l\'instant',
  'ui.admin.partners.field.name': 'Nom de l\'entreprise', 'ui.admin.partners.field.issuer': 'Adresse de l\'émetteur',
  'ui.admin.partners.field.administrator': 'E-mail de l\'administrateur', 'ui.admin.partners.declare': 'Déclarer l\'entreprise',
  'ui.admin.partners.field.address': 'Adresse du portail', 'ui.admin.partners.actions': 'Actions', 'ui.admin.partners.change': 'Modifier',
  'ui.admin.partners.changed': 'modifiée par {0} le {1}', 'ui.admin.partners.change.title': 'Modifier {0}', 'ui.admin.partners.save': 'Enregistrer',
  'ui.admin.partners.change.address.hint': 'L\'ancienne adresse continue de mener à la nouvelle.', 'ui.admin.partners.cancel': 'Annuler',
  'ui.admin.partners.change.administrator.hint': 'L\'ancien administrateur entre encore si son fournisseur lui donne le groupe {0}.',
  'ui.admin.partners.change.issuer.hint': 'Un autre émetteur met fin aux sessions.', 'ui.admin.partners.change.unsaved': 'La modification de {0} n\'est pas enregistrée',
  'ui.admin.partners.withdraw.loss.unknown': '{0} perd son portail et des API, dont le nombre ne peut pas être lu',
  'ui.admin.partners.withdraw': 'Retirer', 'ui.admin.partners.withdraw.title': 'Retirer {0}', 'ui.admin.partners.withdraw.loss.none': '{0} perd son portail ; aucune API ne lui est ouverte',
  'ui.admin.partners.withdraw.loss.one': '{0} perd l\'accès à 1 API', 'ui.admin.partners.withdraw.loss.many': '{0} perd l\'accès à {1} API',
  'ui.admin.partners.journal': 'Journal des entreprises partenaires', 'ui.admin.partners.journal.line': '{0} · {1} · {2}',
  'ui.admin.partners.journal.change': '{0} : {1} → {2}', 'ui.admin.partners.journal.withdrawal': 'retrait', 'ui.admin.partners.journal.declaration': 'déclaration',
  'ui.admin.partners.journal.name': 'nom', 'ui.admin.partners.journal.address': 'adresse du portail', 'ui.admin.partners.journal.administrator': 'administrateur',
  'ui.admin.partners.export': 'Exporter', 'ui.admin.partners.export.done': '{0} est exportée dans {1}', 'ui.admin.partners.import.title': 'Importer une entreprise exportée',
  'ui.admin.partners.import.hint': 'Aucune API ne s\'ouvre.', 'ui.admin.partners.import.file': 'Fichier de l\'entreprise', 'ui.admin.partners.import.choose': 'Choisir un fichier',
  'ui.admin.partners.import.noFile': 'Aucun fichier choisi', 'ui.admin.partners.import.submit': 'Importer', 'ui.admin.partners.import.done': '{0} est importée',
  'ui.admin.partners.import.none': 'Le fichier ne nomme aucune API.', 'ui.admin.partners.import.awaiting': '{0} : à confirmer par son équipe',
  'ui.admin.partners.import.decided': '{0} : déjà tranchée', 'ui.admin.partners.import.unread.title': 'L\'entreprise est importée',
  'ui.admin.partners.import.unread': 'Ce que deviennent ses API ne peut pas être lu', 'ui.admin.partners.export.unnamed.one': '1 API comptée', 'ui.admin.partners.export.unnamed.many': '{0} API comptées',
  'ui.refusal.PartnerCompaniesUnavailable': 'Réessayez dans un instant', 'ui.admin.partners.import.withoutOwner': '{0} : sans équipe', 'ui.admin.partners.import.notFound': '{0} : introuvable',
  'ui.admin.partners.import.unnamed.one': '1 API non reprise', 'ui.admin.partners.import.unnamed.many': '{0} API non reprises',
  'ui.refusal.PartnerFileUnreadable': 'Ce fichier n\'est pas celui d\'une entreprise', 'ui.refusal.PartnerCompanySeeded': '{0} vient des réglages',
  'ui.refusal.PartnerCompanyChanged': '{0} a changé depuis que vous l\'avez lue', 'ui.refusal.PartnerIssuerReserved': 'Cet émetteur est réservé à l\'interne'
};

const mount = (api: ReturnType<typeof fakeFoundryApi>, saveFile = vi.fn()) => render(<AdminScreen api={api} saveFile={saveFile} labels={labels} onNamed={vi.fn()} onMembers={vi.fn()} onBack={vi.fn()} onRefusal={vi.fn()} />);
const zone = () => screen.findByRole('region', { name: 'Entreprises partenaires' });

async function declare(issuer: string) {
  const partners = within(await zone());
  fireEvent.change(partners.getByRole('textbox', { name: 'Nom de l\'entreprise' }), { target: { value: 'Lumen Bank' } });
  fireEvent.change(partners.getByRole('textbox', { name: 'Adresse de l\'émetteur' }), { target: { value: issuer } });
  fireEvent.change(partners.getByRole('textbox', { name: 'E-mail de l\'administrateur' }), { target: { value: 'marc.roy@lumenbank.example' } });
  fireEvent.click(partners.getByRole('button', { name: 'Déclarer l\'entreprise' }));
  return partners;
}

afterEach(cleanup);

describe('the partner companies of the Administration (FR-603)', () => {
  it('AC-01: Nadia declares Lumen Bank, listed with its issuer, its administrator and « déclarée par Nadia le 2027-01-06 »', async () => {
    mount(fakeFoundryApi());
    const partners = within(await zone());
    expect(partners.getByText('Aucune entreprise partenaire déclarée pour l\'instant')).not.toBeNull();
    expect(partners.getByRole('button', { name: 'Déclarer l\'entreprise' })).toHaveProperty('disabled', true);
    await declare('https://login.lumenbank.example');
    const table = within(await partners.findByRole('table', { name: 'Entreprises partenaires' }));
    expect(table.getAllByRole('columnheader').map(header => header.textContent))
      .toEqual(['Entreprise', 'Émetteur d\'identité', 'Administrateur', 'Adresse du portail', 'Déclaration', 'Actions']);
    const row = within(table.getByRole('row', { name: /^Lumen Bank/ }));
    expect(row.getAllByRole('cell').map(cell => cell.textContent))
      .toEqual(['https://login.lumenbank.example', 'marc.roy@lumenbank.example', '/#portal/lumen-bank', 'déclarée par Nadia le 2027-01-06', 'ModifierExporterRetirer']);
  });

  it('AC-04: the internal issuer is refused under the form, and Lumen Bank is not listed', async () => {
    const declarePartnerCompany = vi.fn(async (_company: PartnerCompanyDeclaration) => { throw new FoundryRefusal('reserved', 'PartnerIssuerReserved', []); });
    mount(fakeFoundryApi({ declarePartnerCompany }));
    const partners = await declare('https://login.acme.example');
    expect((await partners.findByRole('alert')).textContent).toBe('Cet émetteur est réservé à l\'interne');
    expect(partners.queryByRole('table')).toBeNull();
    expect(partners.getByRole('textbox', { name: 'Adresse de l\'émetteur' })).toHaveProperty('value', 'https://login.acme.example');
  });

  it('is offered to no one who does not administer the instance', async () => {
    const aiUsage = vi.fn(async () => ({ days: 30, providers: [], latest: [], unreadable: [], listed: true }));
    mount(fakeFoundryApi({ aiUsage, partnerCompanies: async () => { throw new FoundryRefusal('no', 'NotAnAdministrator'); } }));
    await screen.findAllByText('ui.admin.usage.none');
    expect(screen.queryByRole('region', { name: 'Entreprises partenaires' })).toBeNull();
  });
});

const lumen: PartnerCompany = {
  company: 'lumen-bank', name: 'Lumen Bank', address: 'lumen-bank', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example',
  declaredBy: 'Nadia', declaredAt: '2027-01-06T10:00:00Z', changedBy: null, changedAt: null, revision: 'd1', openApis: 1
};
const norda: PartnerCompany = {
  company: 'norda-bank', name: 'Norda Bank', address: 'norda-bank', issuer: 'https://id.nordabank.example', administrator: null,
  declaredBy: null, declaredAt: null, changedBy: null, changedAt: null, revision: null, openApis: 0
};
const decided = (day: string, kind: PartnerCompanyDecision['kind'], ...changes: PartnerCompanyDecision['changes']): PartnerCompanyDecision =>
  ({ by: 'Nadia', at: `${day}T10:00:00Z`, company: 'Lumen Bank', kind, changes });
const DECLARED = decided('2027-01-06', 'declaration');

describe('a partner company changed or withdrawn (#867)', () => {
  // jsdom draws no modal window: opened, it is a dialog like another; the browser is the business of the e2e journey.
  beforeEach(() => {
    HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
  });

  const offered = async (name: RegExp, action: string) => within(within(await zone()).getByRole('row', { name })).getByRole('button', { name: action });
  const listed = async () => within(within(await zone()).getByRole('list', { name: 'Journal des entreprises partenaires' })).getAllByRole('listitem').map(line => line.textContent);

  it('AC-01, AC-06: « Modifier » opens the form filled, « Enregistrer » sends it with the revision read, the row and the journal say it', async () => {
    const changed: PartnerCompanies = {
      companies: [{ ...lumen, administrator: 'lea.martin@lumenbank.example', changedBy: 'Nadia', changedAt: '2027-02-03T10:00:00Z', revision: 'd3' }, norda],
      decisions: [decided('2027-02-03', 'change', { subject: 'administrator', from: 'marc.roy@lumenbank.example', to: 'lea.martin@lumenbank.example' }), DECLARED]
    };
    const changePartnerCompany = vi.fn(async () => changed);
    // Another administrator moved the portal since the page was read: the form holds what is now.
    const partnerCompanies = vi.fn(async () => ({ companies: [{ ...lumen, address: 'lumen', revision: 'd2' }, norda], decisions: [DECLARED] }))
      .mockResolvedValueOnce({ companies: [lumen, norda], decisions: [DECLARED] });
    mount(fakeFoundryApi({ partnerCompanies, changePartnerCompany }));
    fireEvent.click(await offered(/^Lumen Bank/, 'Modifier'));
    const form = within(await screen.findByRole('form', { name: 'Modifier Lumen Bank' }));
    const name = form.getByRole('textbox', { name: 'Nom de l\'entreprise' });
    expect(document.activeElement).toBe(name);
    expect(form.getByRole('textbox', { name: 'Adresse du portail', description: 'L\'ancienne adresse continue de mener à la nouvelle.' })).toHaveProperty('value', 'lumen');
    fireEvent.change(form.getByRole('textbox', { name: 'E-mail de l\'administrateur' }), { target: { value: ' ' } });
    expect(form.getByRole('button', { name: 'Enregistrer' })).toHaveProperty('disabled', true);
    fireEvent.change(form.getByRole('textbox', { name: 'E-mail de l\'administrateur' }), { target: { value: ' lea.martin@lumenbank.example ' } });
    fireEvent.click(form.getByRole('button', { name: 'Enregistrer' }));
    expect(form.getByRole('button', { name: 'Enregistrer' }).getAttribute('aria-disabled')).toBe('true');
    fireEvent.click(form.getByRole('button', { name: 'Enregistrer' }));
    expect(await within(await zone()).findByText('modifiée par Nadia le 2027-02-03')).not.toBeNull();
    expect(changePartnerCompany).toHaveBeenCalledExactlyOnceWith('lumen-bank', {
      name: 'Lumen Bank', address: 'lumen', issuer: 'https://login.lumenbank.example', administrator: 'lea.martin@lumenbank.example', revision: 'd2'
    });
    expect(screen.queryByRole('form', { name: 'Modifier Lumen Bank' })).toBeNull();
    expect(document.activeElement).toBe(await offered(/^Lumen Bank/, 'Modifier'));
    expect(await listed()).toEqual([
      'Nadia · 2027-02-03 · Lumen Bank · administrateur : marc.roy@lumenbank.example → lea.martin@lumenbank.example', 'Nadia · 2027-01-06 · Lumen Bank · déclaration'
    ]);
  });

  it('AC-01: the form has the focus on its first field as soon as it is drawn, so that nothing typed at once is lost', async () => {
    mount(fakeFoundryApi({ partnerCompanies: async () => ({ companies: [lumen], decisions: [DECLARED] }) }));
    fireEvent.click(await offered(/^Lumen Bank/, 'Modifier'));
    const focused = new Promise<Element | null>(resolve => {
      const drawn = new MutationObserver(() => {
        if (screen.queryByRole('form', { name: 'Modifier Lumen Bank' })) {
          drawn.disconnect();
          resolve(document.activeElement);
        }
      });
      drawn.observe(document.body, { childList: true, subtree: true });
    });
    const form = within(await screen.findByRole('form', { name: 'Modifier Lumen Bank' }));
    expect(await focused).toBe(form.getByRole('textbox', { name: 'Nom de l\'entreprise' }));
  });

  it('AC-08, AC-09: a change of the name or of the address alone does not repeat the company; one with the rest does', async () => {
    const name = { subject: 'name' as const, from: 'Lumen Bank', to: 'Lumen Group' };
    const address = { subject: 'address' as const, from: 'lumen-bank', to: 'lumen-group' };
    mount(fakeFoundryApi({ partnerCompanies: async () => ({
      companies: [lumen],
      decisions: [decided('2027-02-10', 'withdrawal'), decided('2027-02-09', 'change', name, { subject: 'administrator', from: null, to: 'a@b' }), decided('2027-02-08', 'change', address), decided('2027-02-08', 'change', name)]
    }) }));
    await zone();
    expect(await listed()).toEqual([
      'Nadia · 2027-02-10 · Lumen Bank · retrait', 'Nadia · 2027-02-09 · Lumen Bank · nom : Lumen Bank → Lumen Group · administrateur : — → a@b',
      'Nadia · 2027-02-08 · adresse du portail : lumen-bank → lumen-group', 'Nadia · 2027-02-08 · nom : Lumen Bank → Lumen Group'
    ]);
  });

  it('writes a refusal in the form, which keeps what was typed until « Annuler » or Escape', async () => {
    const changePartnerCompany = vi.fn(async () => { throw new FoundryRefusal('reserved', 'PartnerIssuerReserved', []); });
    mount(fakeFoundryApi({ partnerCompanies: async () => ({ companies: [lumen], decisions: [] }), changePartnerCompany }));
    fireEvent.click(await offered(/^Lumen Bank/, 'Modifier'));
    const form = within(await screen.findByRole('form', { name: 'Modifier Lumen Bank' }));
    fireEvent.change(form.getByRole('textbox', { name: 'Adresse de l\'émetteur' }), { target: { value: 'https://login.acme.example' } });
    fireEvent.click(form.getByRole('button', { name: 'Enregistrer' }));
    expect((await form.findByRole('alert')).textContent).toBe('Cet émetteur est réservé à l\'interne');
    // The refusal is that of the issuer: read with its field, and with no other.
    const issuer = form.getByRole('textbox', { name: 'Adresse de l\'émetteur', description: 'Un autre émetteur met fin aux sessions. Cet émetteur est réservé à l\'interne' });
    expect(issuer).toHaveProperty('value', 'https://login.acme.example');
    expect(form.getAllByRole('textbox').filter(field => field.getAttribute('aria-invalid') === 'true')).toEqual([issuer]);
    expect(form.getByRole('button', { name: 'Enregistrer' }).getAttribute('aria-disabled')).toBe('false');
    fireEvent.keyDown(await offered(/^Lumen Bank/, 'Retirer'), { key: 'Escape' });
    expect(screen.queryByRole('form', { name: 'Modifier Lumen Bank' })).not.toBeNull();
    fireEvent.keyDown(form.getByRole('button', { name: 'Annuler' }), { key: 'Enter' });
    expect(screen.queryByRole('form', { name: 'Modifier Lumen Bank' })).not.toBeNull();
    fireEvent.keyDown(form.getByRole('button', { name: 'Annuler' }), { key: 'Escape' });
    expect(screen.queryByRole('form', { name: 'Modifier Lumen Bank' })).toBeNull();
    expect(document.activeElement).toBe(await offered(/^Lumen Bank/, 'Modifier'));
  });

  it('says under the administrator that the former one keeps the access their provider still gives', async () => {
    mount(fakeFoundryApi({ partnerCompanies: async () => ({ companies: [lumen], decisions: [] }) }));
    fireEvent.click(await offered(/^Lumen Bank/, 'Modifier'));
    const form = within(await screen.findByRole('form', { name: 'Modifier Lumen Bank' }));
    expect(form.getByRole('textbox', {
      name: 'E-mail de l\'administrateur', description: 'L\'ancien administrateur entre encore si son fournisseur lui donne le groupe partner:lumen-bank.'
    })).not.toBeNull();
  });

  it('keeps what was typed when « Modifier » is chosen on another company, says it, and opens that one once it is given up', async () => {
    const orion: PartnerCompany = { ...lumen, company: 'orion', name: 'Orion Credit', address: 'orion', revision: 'o1' };
    mount(fakeFoundryApi({ partnerCompanies: async () => ({ companies: [lumen, orion], decisions: [] }) }));
    fireEvent.click(await offered(/^Orion Credit/, 'Modifier'));
    await screen.findByRole('form', { name: 'Modifier Orion Credit' });
    fireEvent.click(await offered(/^Lumen Bank/, 'Modifier'));
    const form = within(await screen.findByRole('form', { name: 'Modifier Lumen Bank' }));
    fireEvent.change(form.getByRole('textbox', { name: 'Nom de l\'entreprise' }), { target: { value: 'Lumen Group' } });
    fireEvent.click(await offered(/^Orion Credit/, 'Modifier'));
    expect(within(await zone()).getByRole('alert').textContent).toBe('La modification de Lumen Bank n\'est pas enregistrée');
    expect(form.getByRole('textbox', { name: 'Nom de l\'entreprise' })).toHaveProperty('value', 'Lumen Group');
    fireEvent.click(form.getByRole('button', { name: 'Annuler' }));
    expect(within(await zone()).queryByRole('alert')).toBeNull();
    fireEvent.click(await offered(/^Orion Credit/, 'Modifier'));
    expect(await screen.findByRole('form', { name: 'Modifier Orion Credit' })).not.toBeNull();
  });

  it('withdraws a company whose number of APIs cannot be read, and says so', async () => {
    const withdrawPartnerCompany = vi.fn(async (): Promise<PartnerCompanies> => ({ companies: [], decisions: [decided('2027-02-10', 'withdrawal')] }));
    mount(fakeFoundryApi({ partnerCompanies: async () => ({ companies: [{ ...lumen, openApis: null }], decisions: [] }), withdrawPartnerCompany }));
    fireEvent.click(await offered(/^Lumen Bank/, 'Retirer'));
    const confirmation = await screen.findByRole('dialog', { description: 'Lumen Bank perd son portail et des API, dont le nombre ne peut pas être lu' });
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Retirer Lumen Bank' }));
    await vi.waitFor(() => expect(withdrawPartnerCompany).toHaveBeenCalledExactlyOnceWith('lumen-bank', 'd1'));
  });

  it('AC-04: « Retirer » says in a window what is lost, counted again, and the company leaves the list once confirmed', async () => {
    const withdrawPartnerCompany = vi.fn(async (): Promise<PartnerCompanies> => ({ companies: [norda], decisions: [decided('2027-02-10', 'withdrawal')] }))
      .mockRejectedValueOnce(new FoundryRefusal('changed', 'PartnerCompanyChanged', ['Lumen Bank']));
    const partnerCompanies = vi.fn(async () => ({ companies: [{ ...lumen, openApis: 3 }, norda], decisions: [] }))
      .mockResolvedValueOnce({ companies: [lumen, norda], decisions: [] });
    mount(fakeFoundryApi({ partnerCompanies, withdrawPartnerCompany }));
    fireEvent.click(await offered(/^Lumen Bank/, 'Retirer'));
    const confirmation = await screen.findByRole('dialog', { name: 'Retirer Lumen Bank', description: 'Lumen Bank perd l\'accès à 3 API' });
    expect(document.activeElement).toBe(within(confirmation).getByRole('button', { name: 'Annuler' }));
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Retirer Lumen Bank' }));
    expect(within(confirmation).getByRole('button', { name: 'Retirer Lumen Bank' }).getAttribute('aria-disabled')).toBe('true');
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Retirer Lumen Bank' }));
    expect((await within(confirmation).findByRole('alert')).textContent).toBe('Lumen Bank a changé depuis que vous l\'avez lue');
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Retirer Lumen Bank' }));
    await vi.waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    expect(withdrawPartnerCompany.mock.calls).toEqual([['lumen-bank', 'd1'], ['lumen-bank', 'd1']]);
    expect(within(await zone()).queryByRole('row', { name: /^Lumen Bank/ })).toBeNull();
    expect(document.activeElement).toBe(within(await zone()).getByRole('heading', { name: 'Entreprises partenaires' }));
  });

  it('gives the withdrawal up with « Annuler » or Escape, the focus back on « Retirer »', async () => {
    const withdrawPartnerCompany = vi.fn();
    mount(fakeFoundryApi({ partnerCompanies: async () => ({ companies: [{ ...lumen, openApis: 0 }], decisions: [] }), withdrawPartnerCompany }));
    fireEvent.click(await offered(/^Lumen Bank/, 'Retirer'));
    fireEvent.click(within(await screen.findByRole('dialog', { description: 'Lumen Bank perd son portail ; aucune API ne lui est ouverte' })).getByRole('button', { name: 'Annuler' }));
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(document.activeElement).toBe(await offered(/^Lumen Bank/, 'Retirer'));
    fireEvent.click(await offered(/^Lumen Bank/, 'Retirer'));
    fireEvent(await screen.findByRole('dialog'), new Event('cancel', { cancelable: true }));
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(withdrawPartnerCompany).not.toHaveBeenCalled();
  });

  it('AC-07: a company the settings seed offers neither « Modifier » nor « Retirer »', async () => {
    mount(fakeFoundryApi({ partnerCompanies: async () => ({ companies: [norda], decisions: [] }) }));
    expect(within(within(await zone()).getByRole('row', { name: /^Norda Bank/ })).queryAllByRole('button')).toEqual([]);
    expect(within(await zone()).queryByRole('list')).toBeNull();
  });

  it('opens nothing for a company withdrawn meanwhile, nor when the companies cannot be read, which it says', async () => {
    const partnerCompanies = vi.fn(async (): Promise<PartnerCompanies> => ({ companies: [norda], decisions: [] }))
      .mockResolvedValueOnce({ companies: [lumen, norda], decisions: [] })
      .mockRejectedValueOnce(new FoundryRefusal('reserved', 'PartnerIssuerReserved', []));
    mount(fakeFoundryApi({ partnerCompanies }));
    fireEvent.click(await offered(/^Lumen Bank/, 'Modifier'));
    expect((await within(await zone()).findByRole('alert')).textContent).toBe('Cet émetteur est réservé à l\'interne');
    fireEvent.click(await offered(/^Lumen Bank/, 'Modifier'));
    await vi.waitFor(() => expect(screen.queryByRole('row', { name: /^Lumen Bank/ })).toBeNull());
    expect(within(await zone()).queryByRole('alert')).toBeNull();
    expect(screen.queryByRole('form', { name: 'Modifier Lumen Bank' })).toBeNull();
    expect(document.activeElement).toBe(within(await zone()).getByRole('heading', { name: 'Entreprises partenaires' }));
  });
});

describe('a partner company exported and imported again (#884)', () => {
  const file = new File(['{"schemaVersion":1}'], 'partner-lumen-bank.json', { type: 'application/json' });
  const answer = (imported: Partial<PartnerCompanyImported['imported']>): PartnerCompanyImported => ({
    imported: { name: 'Lumen Bank', awaiting: [], decided: [], withoutOwner: [], notFound: [], unnamed: 0, ...imported }
  });
  // No company at first, these ones once something was asked.
  const listedAfter = (companies: PartnerCompany[]) => vi.fn(async (): Promise<PartnerCompanies> => ({ companies, decisions: [] })).mockResolvedValueOnce({ companies: [], decisions: [] });
  const choose = (partners: ReturnType<typeof within>, chosen: File[]) => fireEvent.change(partners.getByLabelText(/^Fichier de l'entreprise/), { target: { files: chosen } });
  const importButton = (partners: ReturnType<typeof within>) => partners.getByRole('button', { name: 'Importer' }) as HTMLButtonElement;

  it('AC-01: Nadia exports Lumen Bank, saved under the name Foundry gives the file, and is told it; never a seeded company', async () => {
    const exportPartnerCompany = vi.fn(async () => ({ name: 'partner-lumen-bank.json', text: '{"unnamedOpenings":0}' }));
    const saveFile = vi.fn();
    mount(fakeFoundryApi({ partnerCompanies: async () => ({ companies: [lumen, norda], decisions: [] }), exportPartnerCompany }), saveFile);
    const partners = within(await zone());
    fireEvent.click(partners.getByRole('button', { name: 'Exporter', description: 'Lumen Bank' }));
    await vi.waitFor(() => expect(partners.getByRole('status').textContent).toBe('Lumen Bank est exportée dans partner-lumen-bank.json'));
    expect(exportPartnerCompany).toHaveBeenCalledExactlyOnceWith('lumen-bank');
    expect(saveFile).toHaveBeenCalledExactlyOnceWith('{"unnamedOpenings":0}', 'partner-lumen-bank.json', 'application/json');
  });

  it.each([[1, 'Lumen Bank est exportée dans l.json 1 API comptée'], [3, 'Lumen Bank est exportée dans l.json 3 API comptées']])(
    'says how many APIs open to it the file only counts: %i', async (unnamedOpenings, said) => {
      mount(fakeFoundryApi({
        partnerCompanies: async () => ({ companies: [lumen], decisions: [] }),
        exportPartnerCompany: async () => ({ name: 'l.json', text: JSON.stringify({ unnamedOpenings }) })
      }));
      const partners = within(await zone());
      fireEvent.click(partners.getByRole('button', { name: 'Exporter' }));
      await vi.waitFor(() => expect(partners.getByRole('status').textContent).toBe(said));
    });

  it('tells why an export is refused, and saves nothing', async () => {
    const saveFile = vi.fn();
    mount(fakeFoundryApi({
      partnerCompanies: async () => ({ companies: [lumen], decisions: [] }),
      exportPartnerCompany: async () => { throw new FoundryRefusal('seeded', 'PartnerCompanySeeded', ['Lumen Bank']); }
    }), saveFile);
    const partners = within(await zone());
    fireEvent.click(partners.getByRole('button', { name: 'Exporter' }));
    expect((await partners.findByRole('alert')).textContent).toBe('Lumen Bank vient des réglages');
    expect(saveFile).not.toHaveBeenCalled();
  });

  it('AC-02, AC-04: the file imported as it is, what became of each API is listed under a title that takes the focus', async () => {
    const importPartnerCompany = vi.fn(async (_file: Blob) => answer({ awaiting: ['acme-payments'], decided: ['acme-refunds'], withoutOwner: ['acme-orders'], notFound: ['acme-ledger'], unnamed: 2 }));
    mount(fakeFoundryApi({ importPartnerCompany, partnerCompanies: listedAfter([lumen]) }));
    const partners = within(await zone());
    expect(importButton(partners).disabled).toBe(true);
    choose(partners, [file]);
    expect(partners.getByText('partner-lumen-bank.json')).not.toBeNull();
    fireEvent.click(importButton(partners));
    expect(importButton(partners).disabled).toBe(true);
    const result = within(await partners.findByRole('region', { name: 'Lumen Bank est importée' }));
    expect(document.activeElement).toBe(result.getByRole('heading'));
    expect(result.getAllByRole('listitem').map(line => line.textContent)).toEqual([
      'acme-payments : à confirmer par son équipe', 'acme-refunds : déjà tranchée', 'acme-orders : sans équipe', 'acme-ledger : introuvable', '2 API non reprises'
    ]);
    expect(importPartnerCompany).toHaveBeenCalledExactlyOnceWith(file);
    expect(await partners.findByRole('row', { name: /Lumen Bank/ })).not.toBeNull();
    expect(partners.getByText('Aucun fichier choisi')).not.toBeNull();
    expect(importButton(partners).disabled).toBe(true);
  });

  it('says an import is made when what became of its APIs cannot be read, and reads the companies again', async () => {
    mount(fakeFoundryApi({ importPartnerCompany: async () => ({ imported: null }), partnerCompanies: listedAfter([lumen]) }));
    const partners = within(await zone());
    choose(partners, [file]);
    fireEvent.click(importButton(partners));
    const result = within(await partners.findByRole('region', { name: 'L\'entreprise est importée' }));
    expect(result.getAllByRole('listitem').map(line => line.textContent)).toEqual(['Ce que deviennent ses API ne peut pas être lu']);
    expect(await partners.findByRole('row', { name: /Lumen Bank/ })).not.toBeNull();
  });

  it('shows the company of an import whose answer was lost on the way', async () => {
    mount(fakeFoundryApi({ importPartnerCompany: async () => { throw new TypeError('Failed to fetch'); }, partnerCompanies: listedAfter([lumen]) }));
    const partners = within(await zone());
    choose(partners, [file]);
    fireEvent.click(importButton(partners));
    expect((await partners.findByRole('alert')).textContent).toBe('Failed to fetch');
    expect(await partners.findByRole('row', { name: /Lumen Bank/ })).not.toBeNull();
  });

  it('keeps the result of an import, and says that the companies cannot be read again', async () => {
    const partnerCompanies = vi.fn(async (): Promise<PartnerCompanies> => { throw new FoundryRefusal('later', 'PartnerCompaniesUnavailable', []); }).mockResolvedValueOnce({ companies: [], decisions: [] });
    mount(fakeFoundryApi({ importPartnerCompany: async () => answer({}), partnerCompanies }));
    const partners = within(await zone());
    choose(partners, [file]);
    fireEvent.click(importButton(partners));
    expect((await partners.findByRole('alert')).textContent).toBe('Réessayez dans un instant');
    expect(partners.getByRole('region', { name: 'Lumen Bank est importée' })).not.toBeNull();
  });

  it('says that a file names no API, or counts only one, until another decision is made', async () => {
    const importPartnerCompany = vi.fn(async () => answer({ unnamed: 1 })).mockResolvedValueOnce(answer({}));
    mount(fakeFoundryApi({ importPartnerCompany }));
    const partners = within(await zone());
    choose(partners, [file]);
    fireEvent.submit(partners.getByRole('form', { name: 'Importer une entreprise exportée' }));
    expect(await partners.findByText('Le fichier ne nomme aucune API.')).not.toBeNull();
    choose(partners, [file]);
    fireEvent.click(importButton(partners));
    expect(await partners.findByText('1 API non reprise')).not.toBeNull();
    await declare('https://login.lumenbank.example');
    await vi.waitFor(() => expect(partners.queryByRole('region', { name: 'Lumen Bank est importée' })).toBeNull());
  });

  it('AC-05: a refusal stays with the file, which takes the focus, until another one is chosen; nothing is sent without a file', async () => {
    const importPartnerCompany = vi.fn(async (_file: Blob) => { throw new FoundryRefusal('damaged', 'PartnerFileUnreadable', []); });
    mount(fakeFoundryApi({ importPartnerCompany }));
    const partners = within(await zone());
    fireEvent.submit(partners.getByRole('form', { name: 'Importer une entreprise exportée' }));
    expect(importPartnerCompany).not.toHaveBeenCalled();
    choose(partners, [file]);
    fireEvent.click(importButton(partners));
    expect((await partners.findByRole('alert')).textContent).toBe('Ce fichier n\'est pas celui d\'une entreprise');
    const input = partners.getByLabelText(/^Fichier de l'entreprise/);
    expect(input.getAttribute('aria-describedby')!.split(' ').map(id => document.getElementById(id)!.textContent))
      .toEqual(['Ce fichier n\'est pas celui d\'une entreprise', 'Aucune API ne s\'ouvre.']);
    expect([input.getAttribute('aria-invalid'), document.activeElement]).toEqual(['true', input]);
    expect(importButton(partners).disabled).toBe(false);
    choose(partners, []);
    expect(partners.queryByRole('alert')).toBeNull();
    expect([input.getAttribute('aria-invalid'), importButton(partners).disabled]).toEqual([null, true]);
  });
});
