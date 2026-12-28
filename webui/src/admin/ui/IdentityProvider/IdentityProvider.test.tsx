import { resolve } from 'node:path';
import { act, cleanup, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type IdentityProvider } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const ISSUER = 'https://id.acme.example/realms/acme';
const nadia = { id: '7c1e', name: 'Nadia Platform', email: 'nadia@acme.example', groups: ['foundry-admins', 'GRP-SEC-PAY-0042'] };
const OIDC: IdentityProvider = { provider: { kind: 'oidc', address: ISSUER, organisations: [] }, person: nadia };
const GITHUB: IdentityProvider = {
  provider: { kind: 'github', address: 'https://github.com/', organisations: ['acme', 'partners'] }, person: { ...nadia, groups: ['acme/platform', 'acme/payments'] }
};

const screenOf = (identityProvider: () => Promise<IdentityProvider>, inMicrocks = false) =>
  <AdminScreen api={fakeFoundryApi({ identityProvider })} saveFile={vi.fn()} labels={labels} inMicrocks={inMicrocks} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />;
const mount = (...input: Parameters<typeof screenOf>) => render(screenOf(...input));
const zone = async () => within(await screen.findByRole('region', { name: 'Fournisseur d\'identité' }));
const facts = (within_: Awaited<ReturnType<typeof zone>>) =>
  within_.getAllByRole('term').map((term, index) => `${term.textContent} : ${within_.getAllByRole('definition')[index]?.textContent}`);
const groups = (within_: Awaited<ReturnType<typeof zone>>) =>
  within(within_.getByRole('list', { name: 'Groupes' })).getAllByRole('listitem').map(group => group.textContent);

describe('the zone « Fournisseur d\'identité » of the Administration (A1.7)', () => {
  it('AC-01, AC-02: Nadia reads the provider and what it sends for her, and nothing changes it', async () => {
    mount(async () => OIDC);
    const read = await zone();
    expect(facts(read)).toEqual([
      'Type : OIDC', `Adresse : ${ISSUER}`, 'Identifiant : 7c1e', 'Nom : Nadia Platform', 'E-mail : nadia@acme.example'
    ]);
    expect(groups(read)).toEqual(['foundry-admins', 'GRP-SEC-PAY-0042']);
    expect([...read.queryAllByRole('button'), ...read.queryAllByRole('textbox')]).toEqual([]);
    expect(read.queryByText('Connexion gérée par Microcks')).toBeNull();
  });

  it('AC-03: at GitHub, she reads the admitted organisations and her teams', async () => {
    mount(async () => GITHUB);
    const read = await zone();
    expect(facts(read).slice(0, 3)).toEqual(['Type : GitHub', 'Adresse : https://github.com/', 'Organisations admises : acme, partners']);
    expect(groups(read)).toEqual(['acme/platform', 'acme/payments']);
  });

  it.each([
    [OIDC, 'Aucun groupe reçu dans la revendication groups'],
    [GITHUB, 'Aucune équipe reçue dans les organisations admises']
  ])('AC-04: without a group, the zone says so in place of an empty list', async (identity, said) => {
    mount(async () => ({ ...identity, person: { ...nadia, groups: [] } }));
    const read = await zone();
    expect(read.getByText(said)).toBeTruthy();
    expect(read.queryByRole('list')).toBeNull();
  });

  it('says what the provider did not send', async () => {
    mount(async () => ({ provider: { ...OIDC.provider, address: null }, person: { ...nadia, email: null } }));
    expect(facts(await zone())).toEqual(expect.arrayContaining(['Adresse : Le fournisseur ne l\'envoie pas', 'E-mail : Le fournisseur ne l\'envoie pas']));
  });

  it('drops the answer of an API it no longer reads from', async () => {
    let answerLate: (read: IdentityProvider) => void = () => {};
    const { rerender } = mount(() => new Promise(resolve => { answerLate = resolve; }));
    rerender(screenOf(async () => GITHUB));
    expect(facts(await zone())).toContain('Type : GitHub');
    await act(async () => answerLate(OIDC));
    expect(facts(await zone())).toContain('Type : GitHub');
  });

  it('Q1: inside Microcks, says that Microcks manages the sign-in', async () => {
    mount(async () => OIDC, true);
    expect((await zone()).getByText('Connexion gérée par Microcks')).toBeTruthy();
  });

  it('AC-05: Claire, who does not administer the instance, reads nothing of it', async () => {
    const identityProvider = vi.fn(async () => { throw new FoundryRefusal('sent', 'NotAnAdministrator', []); });
    mount(identityProvider);
    await screen.findByRole('region', { name: 'Forges de confiance' });
    await waitFor(() => expect(identityProvider).toHaveBeenCalled());
    expect(screen.queryByRole('region', { name: 'Fournisseur d\'identité' })).toBeNull();
  });

  it('says why it cannot be read, and leaves the other zones shown', async () => {
    mount(async () => { throw new FoundryRefusal('Foundry ne répond pas', undefined, []); });
    expect((await zone()).getByRole('alert').textContent).toBe('Foundry ne répond pas');
    expect(await screen.findByRole('region', { name: 'Forges de confiance' })).toBeTruthy();
  });
});
