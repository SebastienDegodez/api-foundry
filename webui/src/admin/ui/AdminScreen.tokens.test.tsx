import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type IssuedTokens, type PersonalToken } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';
import { AdminScreen } from './AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// jsdom has no showModal: the window opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
});
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const token = (id: string, person: string, space: string, changes: Partial<PersonalToken> = {}): IssuedTokens['tokens'][number] =>
  ({ person, token: { id, name: `poste de ${person}`, space, permission: 'reading', expiresOn: '2027-02-11', expired: false, asleep: false, lastUsedAt: null, lastUseUnknown: false, revoked: null, ...changes } });
const revoked = { person: 'Nadia', at: '2027-01-15T12:00:00Z' };

const mount = (overrides: Parameters<typeof fakeFoundryApi>[0]) =>
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onNamed={vi.fn()} onMembers={vi.fn()} onBack={vi.fn()} onRefusal={vi.fn()} />);
const zone = async () => within(await screen.findByRole('region', { name: 'Jetons personnels' }));
const rows = async () => (await zone()).getAllByRole('row').slice(1).map(row => [within(row).getByRole('rowheader'), ...within(row).getAllByRole('cell')].map(cell => cell.textContent));

describe('the zone « Jetons personnels » of the Administration (A6.4)', () => {
  it('AC-04: Nadia revokes the token Karim has in paiements, and the row says who revoked it', async () => {
    const instanceTokens = vi.fn().mockResolvedValueOnce({ tokens: [token('t2', 'karim', 'paiements'), token('t1', 'lina', 'checkout', { expired: true })] })
      .mockResolvedValue({ tokens: [token('t2', 'karim', 'paiements', { revoked }), token('t1', 'lina', 'checkout', { expired: true })] });
    const revokePersonalToken = vi.fn(async (_id: string) => undefined);
    mount({ instanceTokens, revokePersonalToken });
    expect(await rows()).toEqual([
      ['poste de karim', 'karim', 'paiements', 'Lecture', '2027-02-11', 'Aucun usage enregistré', 'Révoquer'],
      ['poste de lina', 'lina', 'checkout', 'Lecture', '2027-02-11, expiré', 'Aucun usage enregistré', '']
    ]);

    fireEvent.click((await zone()).getByRole('button', { name: 'Révoquer « poste de karim » de karim, espace paiements' }));
    fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Révoquer « poste de karim » de karim, espace paiements' }));

    expect(await screen.findByText('Révoqué par Nadia le 2027-01-15')).toBeTruthy();
    expect(revokePersonalToken).toHaveBeenCalledExactlyOnceWith('t2');
    expect((await zone()).queryByRole('button', { name: /^Révoquer/ })).toBeNull();
  });

  it('says which tokens sleep, what wakes them, and still lets Nadia revoke them (A6.2)', async () => {
    mount({ instanceTokens: async () => ({ tokens: [token('t2', 'karim', 'paiements', { asleep: true })] }) });

    expect(await rows()).toEqual([['poste de karim', 'karim', 'paiements', 'Lecture', '2027-02-11, en sommeil', 'Aucun usage enregistré', 'Révoquer']]);
    expect((await zone()).getByText(/^Un jeton dort quand sa personne ne s'est pas connectée à Foundry depuis plus de 30 jours/)).toBeTruthy();
  });

  it('is offered to no one who does not administer the instance, and says that the tokens cannot be read to who does', async () => {
    const refused = (reason: string) => vi.fn(async () => { throw new FoundryRefusal('sent', reason, []); });
    const notTheirs = refused('NotAnAdministrator');
    mount({ instanceTokens: notTheirs });
    await waitFor(() => expect(notTheirs).toHaveBeenCalled());
    await act(async () => undefined);
    expect(screen.queryByRole('region', { name: 'Jetons personnels' })).toBeNull();
    cleanup();

    mount({ instanceTokens: refused('PersonalTokensUnreadable') });
    expect((await zone()).getByRole('alert').textContent).toMatch(/^Foundry ne peut pas lire les jetons personnels/);
    expect((await zone()).queryByRole('table')).toBeNull();
  });
});
