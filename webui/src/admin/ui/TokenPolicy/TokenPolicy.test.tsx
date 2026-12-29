import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type TokenPolicy, type TokenPolicyChange, type TokenPolicyJournal } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// jsdom has no showModal: the window opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
});
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const undecided: TokenPolicy = { open: true, longestDays: 90, permissions: ['reading', 'generation', 'proposal'] };
const left = (changes: Partial<TokenPolicy>): TokenPolicyJournal => {
  const policy = { ...undecided, ...changes };
  return { policy, decisions: [{ person: 'Nadia', at: '2027-01-12T12:00:00Z', policy }] };
};

const mount = (overrides: Parameters<typeof fakeFoundryApi>[0]) =>
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onNamed={vi.fn()} onMembers={vi.fn()} onBack={vi.fn()} onRefusal={vi.fn()} />);
const tokens = () => within(screen.getByRole('region', { name: 'Jetons personnels' }));
const zone = async () => within(await screen.findByRole('group', { name: 'Ce que permettent les jetons personnels' }));
const longest = async () => (await zone()).getByRole<HTMLInputElement>('spinbutton', { name: 'Durée maximale, en jours' });
const strongest = async () => (await zone()).getByRole<HTMLSelectElement>('combobox', { name: 'Permissions autorisées' });
const save = async () => (await zone()).getByRole('button', { name: 'Enregistrer les limites' });
const button = async (name: string) => (await zone()).getByRole('button', { name });
const dialog = () => within(screen.getByRole('dialog', { name: 'Désactiver les jetons personnels' }));
const decisions = async () => within((await zone()).getByRole('list', { name: 'Décisions' })).getAllByRole('listitem').map(item => item.textContent);

describe('what the personal tokens allow, in the Administration (A6.2)', () => {
  it('AC-01: Nadia lowers the longest duration to 30 days, and the journal keeps who and when', async () => {
    const changeTokenPolicy = vi.fn(async (_change: TokenPolicyChange) => left({ longestDays: 30 }));
    mount({ changeTokenPolicy });
    expect((await longest()).value).toBe('90');
    expect((await save()).hasAttribute('disabled')).toBe(true);
    fireEvent.change(await longest(), { target: { value: '30' } });
    fireEvent.click(await save());
    fireEvent.click(await save());

    expect(await (await zone()).findByText('Limites enregistrées')).toBeTruthy();
    expect(changeTokenPolicy).toHaveBeenCalledExactlyOnceWith({ longestDays: 30 });
    expect((await longest()).value).toBe('30');
    expect(await decisions()).toEqual(['Activés, 30 jours au plus, Lecture, Génération, Proposition Nadia, 2027-01-12']);
    expect(document.activeElement).toBe((await zone()).getByRole('heading', { name: 'Ce que permettent les jetons personnels' }));
  });

  it('#1108: Nadia allows the administration, after the three others and once told that it is discouraged', async () => {
    const changeTokenPolicy = vi.fn(async (_change: TokenPolicyChange) => left({ permissions: [...undecided.permissions, 'administration'] }));
    mount({ changeTokenPolicy });
    expect((await strongest()).value).toBe('proposal');
    expect(within(await strongest()).getAllByRole('option').at(-1)?.textContent).toBe('Lecture, Génération, Proposition, Administration');
    expect((await zone()).getByRole('combobox', { name: 'Permissions autorisées', description: /Administration est déconseillée/ })).toBeTruthy();
    fireEvent.change(await strongest(), { target: { value: 'administration' } });
    fireEvent.click(await save());

    expect(await (await zone()).findByText('Limites enregistrées')).toBeTruthy();
    expect(changeTokenPolicy).toHaveBeenCalledExactlyOnceWith({ strongestPermission: 'administration' });
  });

  it('keeps what Nadia changes while Foundry saves the rest', async () => {
    let answer: (journal: TokenPolicyJournal) => void = () => undefined;
    mount({ changeTokenPolicy: () => new Promise(done => { answer = done; }) });
    fireEvent.change(await longest(), { target: { value: '30' } });
    fireEvent.click(await save());
    fireEvent.change(await strongest(), { target: { value: 'generation' } });
    await act(async () => answer(left({ longestDays: 30 })));

    expect((await strongest()).value).toBe('generation');
    expect((await longest()).value).toBe('30');
    expect((await save()).hasAttribute('disabled')).toBe(false);
  });

  it('AC-02: Nadia withdraws Proposition, and with it no other limit', async () => {
    const changeTokenPolicy = vi.fn(async (_change: TokenPolicyChange) => left({ permissions: ['reading', 'generation'] }));
    mount({ changeTokenPolicy });
    expect(within(await strongest()).getAllByRole('option').map(option => option.textContent)).toEqual(['Lecture', 'Lecture, Génération', 'Lecture, Génération, Proposition', 'Lecture, Génération, Proposition, Administration']);
    fireEvent.change(await strongest(), { target: { value: 'generation' } });
    fireEvent.click(await save());

    await (await zone()).findByText('Limites enregistrées');
    expect(changeTokenPolicy).toHaveBeenCalledExactlyOnceWith({ strongestPermission: 'generation' });
    expect((await strongest()).value).toBe('generation');
  });

  it('AC-03: Nadia disables them once warned, then enables them again', async () => {
    const changeTokenPolicy = vi.fn(async ({ open }: TokenPolicyChange) => left({ open }));
    mount({ changeTokenPolicy });
    expect((await zone()).getByText('Les jetons personnels sont activés.')).toBeTruthy();
    fireEvent.click(await button('Désactiver les jetons personnels'));
    expect(dialog().getByText(/^Tous les jetons personnels de l'instance sont refusés dès leur prochain appel/)).toBeTruthy();
    fireEvent.click(dialog().getByRole('button', { name: 'Les garder activés' }));
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(changeTokenPolicy).not.toHaveBeenCalled();
    expect(document.activeElement).toBe(await button('Désactiver les jetons personnels'));

    fireEvent.click(await button('Désactiver les jetons personnels'));
    const confirm = dialog().getByRole('button', { name: 'Désactiver les jetons personnels' });
    fireEvent.click(confirm);
    fireEvent.click(confirm);
    expect(await (await zone()).findByText('Jetons personnels désactivés')).toBeTruthy();
    expect(changeTokenPolicy).toHaveBeenCalledExactlyOnceWith({ open: false });
    expect(screen.queryByRole('dialog')).toBeNull();
    expect((await zone()).getByText('Les jetons personnels sont désactivés : Foundry les refuse tous.')).toBeTruthy();
    expect(await decisions()).toEqual(['Désactivés, 90 jours au plus, Lecture, Génération, Proposition Nadia, 2027-01-12']);

    fireEvent.click(await button('Réactiver les jetons personnels'));
    expect(await (await zone()).findByText('Jetons personnels réactivés')).toBeTruthy();
    expect(changeTokenPolicy).toHaveBeenLastCalledWith({ open: true });
  });

  it('writes why Foundry refused beside the duration, keeps what was typed, and reads the policy again', async () => {
    const tokenPolicy = vi.fn(async () => left({}));
    mount({ tokenPolicy, changeTokenPolicy: async () => { throw new FoundryRefusal('sent', 'TokenDurationRefused', ['1', '90']); } });
    fireEvent.change(await longest(), { target: { value: '365' } });
    fireEvent.click(await save());

    expect((await (await zone()).findByRole('alert')).textContent).toBe('Un jeton dure 90 jours au plus et 1 au moins : il expire toujours');
    expect((await longest()).value).toBe('365');
    expect((await longest()).getAttribute('aria-invalid')).toBe('true');
    await waitFor(() => expect(tokenPolicy).toHaveBeenCalledTimes(2));
    fireEvent.change(await longest(), { target: { value: '60' } });
    expect((await zone()).queryByRole('alert')).toBeNull();
  });

  it.each(['', '1.5', '90'])('saves nothing for « %s » days, unread or unchanged', async days => {
    mount({});
    fireEvent.change(await longest(), { target: { value: '10' } });
    expect((await save()).hasAttribute('disabled')).toBe(false);
    fireEvent.change(await longest(), { target: { value: days } });

    expect((await save()).hasAttribute('disabled')).toBe(true);
  });

  it('writes in the window why Foundry did not disable them, and lets Nadia try again', async () => {
    const changeTokenPolicy = vi.fn().mockRejectedValueOnce(new FoundryRefusal('sent', 'TokenPolicyNotKept', [])).mockResolvedValue(left({ open: false }));
    mount({ changeTokenPolicy });
    fireEvent.click(await button('Désactiver les jetons personnels'));
    fireEvent.click(dialog().getByRole('button', { name: 'Désactiver les jetons personnels' }));

    expect((await dialog().findByRole('alert')).textContent).toMatch(/^Foundry n'a pas pu enregistrer cette décision : rien n'a changé/);
    fireEvent.click(dialog().getByRole('button', { name: 'Désactiver les jetons personnels' }));
    expect(await (await zone()).findByText('Jetons personnels désactivés')).toBeTruthy();
  });

  it('decides nothing while the policy cannot be read, and says why', async () => {
    mount({ tokenPolicy: async () => { throw new FoundryRefusal('sent', 'PersonalTokensUnreadable', []); } });

    expect((await (await zone()).findByRole('alert')).textContent).toMatch(/^Foundry ne peut pas lire les jetons personnels/);
    expect((await zone()).queryByRole('button')).toBeNull();
  });

  it('is not shown to who does not administer the instance', async () => {
    const tokenPolicy = vi.fn(async () => { throw new FoundryRefusal('sent', 'NotAnAdministrator', []); });
    mount({ tokenPolicy });
    await waitFor(() => expect(tokenPolicy).toHaveBeenCalled());
    await act(async () => undefined);

    expect(tokens().queryByRole('group')).toBeNull();
  });
});
