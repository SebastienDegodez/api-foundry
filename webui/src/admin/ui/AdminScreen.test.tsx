import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerCompanies, type PartnerCompany, type PartnerCompanyDeclaration, type PartnerCompanyDecision } from '../../shared/kernel/foundry';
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
  'ui.refusal.PartnerCompanyChanged': '{0} a changé depuis que vous l\'avez lue', 'ui.refusal.PartnerIssuerReserved': 'Cet émetteur est réservé à l\'interne'
};

const mount = (api: ReturnType<typeof fakeFoundryApi>) => render(<AdminScreen api={api} labels={labels} onBack={vi.fn()} onRefusal={vi.fn()} />);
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
      .toEqual(['https://login.lumenbank.example', 'marc.roy@lumenbank.example', '/#portal/lumen-bank', 'déclarée par Nadia le 2027-01-06', 'ModifierRetirer']);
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
