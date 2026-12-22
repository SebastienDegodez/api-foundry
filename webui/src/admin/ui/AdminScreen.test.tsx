import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerCompanyDeclaration } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { AdminScreen } from './AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.partners.title': 'Entreprises partenaires', 'ui.admin.partners.company': 'Entreprise', 'ui.admin.partners.issuer': 'Émetteur d\'identité',
  'ui.admin.partners.administrator': 'Administrateur', 'ui.admin.partners.portal': 'Adresse du portail', 'ui.admin.partners.declaration': 'Déclaration',
  'ui.admin.partners.declared': 'déclarée par {0} le {1}', 'ui.admin.partners.none': 'Aucune entreprise partenaire déclarée pour l\'instant',
  'ui.admin.partners.field.name': 'Nom de l\'entreprise', 'ui.admin.partners.field.issuer': 'Adresse de l\'émetteur',
  'ui.admin.partners.field.administrator': 'E-mail de l\'administrateur', 'ui.admin.partners.declare': 'Déclarer l\'entreprise',
  'ui.refusal.PartnerIssuerReserved': 'Cet émetteur est réservé à l\'interne'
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
      .toEqual(['Entreprise', 'Émetteur d\'identité', 'Administrateur', 'Adresse du portail', 'Déclaration']);
    const row = within(table.getByRole('row', { name: /^Lumen Bank/ }));
    expect(row.getAllByRole('cell').map(cell => cell.textContent))
      .toEqual(['https://login.lumenbank.example', 'marc.roy@lumenbank.example', '/#portal/lumen-bank', 'déclarée par Nadia le 2027-01-06']);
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
