import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type CreatedPersonalToken, type PersonalToken, type PersonalTokens } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { TokensScreen } from './TokensScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// jsdom has no showModal: the window opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
});
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const TOKEN = `foundry_pat_${'0123456789abcdef'.repeat(4)}`;
const laptop: PersonalToken = { id: 't1', name: 'poste de Karim', space: 'checkout', permission: 'reading', expiresOn: '2027-02-11', expired: false, asleep: false, lastUsedAt: '2027-01-14T12:00:00Z', lastUseUnknown: false, revoked: null };
const spaces = [{ id: 'paiements', text: 'paiements' }, { id: 'checkout', text: 'Équipe Checkout · checkout' }];
const created: CreatedPersonalToken = { token: TOKEN, tokens: [laptop], groupsReadAt: '2027-01-12T09:00:00Z' };

function mount(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<Parameters<typeof TokensScreen>[0]> = {}) {
  const copyText = vi.fn(async (_text: string) => undefined);
  const onRefusal = vi.fn();
  const view = render(<TokensScreen api={fakeFoundryApi(overrides)} labels={labels} spaces={spaces} teamSpace="checkout" onRefusal={onRefusal} copyText={copyText} {...input} />);
  return { ...view, copyText, onRefusal };
}

const form = () => within(screen.getByRole('form', { name: 'Créer un jeton' }));
const write = (name: string) => fireEvent.change(form().getByRole('textbox', { name: 'Nom' }), { target: { value: name } });
const choose = (field: string, value: string) => fireEvent.change(form().getByRole('combobox', { name: field }), { target: { value } });
const submit = () => fireEvent.click(form().getByRole('button', { name: 'Créer le jeton' }));
const shown = () => screen.findByRole('region', { name: 'Votre jeton « poste de Karim »' });
const rows = async () => (await screen.findAllByRole('row')).slice(1).map(row => [within(row).getByRole('rowheader'), ...within(row).getAllByRole('cell')].map(cell => cell.textContent));

describe('« Mes jetons »', () => {
  it('shows the token once, then only its name, its space, its permission and its last day (AC-01)', async () => {
    const createPersonalToken = vi.fn(async () => created);
    const { copyText } = mount({ createPersonalToken });
    expect(await screen.findByText('Vous n\'avez aucun jeton à montrer.')).toBeTruthy();
    write('  poste de Karim ');
    submit();

    const token = within(await shown());
    expect(token.getByText(TOKEN)).toBeTruthy();
    expect(createPersonalToken).toHaveBeenCalledExactlyOnceWith({ name: 'poste de Karim', space: 'checkout', permission: 'reading', days: 30 });
    expect(document.activeElement).toBe(token.getByRole('heading', { name: 'Votre jeton « poste de Karim »' }));
    fireEvent.click(token.getByRole('button', { name: 'Copier le jeton' }));
    await waitFor(() => expect(token.getByRole('status').textContent).toBe('Jeton copié'));
    expect(copyText).toHaveBeenCalledExactlyOnceWith(TOKEN);

    fireEvent.click(token.getByRole('button', { name: 'Masquer le jeton' }));
    expect(document.body.innerHTML).not.toContain(TOKEN);
    expect(document.activeElement).toBe(form().getByRole('heading', { name: 'Créer un jeton' }));
    expect(await rows()).toEqual([['poste de Karim', 'Équipe Checkout · checkout', 'Lecture', '2027-02-11', expect.stringMatching(/^2027-01-1\d à \d\d:00$/), 'Révoquer']]);
    expect(screen.getByText(/^Vos groupes ont été lus pour la dernière fois le 2027-01-12 à/)).toBeTruthy();
  });

  it('writes the token neither in the storage of the browser nor in its address, and loses it with the page', async () => {
    const { unmount } = mount({ createPersonalToken: async () => created });
    write('poste de Karim');
    submit();
    await shown();

    expect(JSON.stringify({ ...window.localStorage, ...window.sessionStorage })).not.toContain('foundry_pat_');
    expect(document.cookie + window.location.href + JSON.stringify(window.history.state)).not.toContain('foundry_pat_');
    unmount();
    mount({ personalTokens: async () => ({ tokens: [laptop], groupsReadAt: null }) });
    expect(await rows()).toHaveLength(1);
    expect(document.body.innerHTML).not.toContain('foundry_pat_');
  });

  it('creates it for the space, the permission and the duration chosen, and says what the permission allows', async () => {
    const createPersonalToken = vi.fn(async () => created);
    mount({ createPersonalToken });
    expect(form().getByRole('button', { name: 'Créer le jeton' }).hasAttribute('disabled')).toBe(true);
    const permission = form().getByRole('combobox', { name: 'Permission' });
    expect(within(permission).getAllByRole('option').map(option => option.textContent)).toEqual(['Lecture', 'Génération', 'Proposition']);
    const duration = form().getByRole('combobox', { name: 'Durée', description: /^90 jours au plus/ });
    expect(within(duration).getAllByRole('option').map(option => option.textContent)).toEqual(['7 jours', '30 jours', '60 jours', '90 jours']);
    write('intégration');
    choose('Espace', 'paiements');
    choose('Permission', 'generation');
    choose('Durée', '90');
    expect(form().getByText('Génère aussi des exemples. N\'ouvre aucune pull request.')).toBeTruthy();
    submit();

    await waitFor(() => expect(createPersonalToken).toHaveBeenCalledExactlyOnceWith({ name: 'intégration', space: 'paiements', permission: 'generation', days: 90 }));
    await screen.findByText(TOKEN);
  });

  it('says that a token sleeps, and what wakes it (A6.2)', async () => {
    mount({ personalTokens: async () => ({ tokens: [{ ...laptop, asleep: true }], groupsReadAt: '2027-01-12T09:00:00Z' }) });

    expect(await screen.findByRole('cell', { name: '2027-02-11, en sommeil' })).toBeTruthy();
    expect(screen.getByText(/^Vos jetons dorment quand vous ne vous êtes pas connecté à Foundry depuis plus de 30 jours/)).toBeTruthy();
  });

  it('writes why Foundry refused under the form, in the language of the page, and keeps what was typed', async () => {
    mount({ createPersonalToken: async () => { throw new FoundryRefusal('sent', 'TokenDurationRefused', ['1', '90']); } });
    write('poste de Karim');
    submit();

    expect((await form().findByRole('alert')).textContent).toBe('Un jeton dure 90 jours au plus et 1 au moins : il expire toujours');
    expect((form().getByRole('textbox', { name: 'Nom' }) as HTMLInputElement).value).toBe('poste de Karim');
    expect(form().getByRole('button', { name: 'Créer le jeton' }).hasAttribute('disabled')).toBe(false);
  });

  it('says so when the browser refuses the copy, and leaves the token to select', async () => {
    mount({ createPersonalToken: async () => created }, { copyText: async () => { throw new Error('denied'); } });
    write('poste de Karim');
    submit();
    const token = within(await shown());
    fireEvent.click(token.getByRole('button', { name: 'Copier le jeton' }));

    await waitFor(() => expect(token.getByRole('status').textContent).toBe('Le navigateur a refusé la copie : sélectionnez le jeton et copiez-le vous-même.'));
    expect(token.getByText(TOKEN)).toBeTruthy();
  });

  it('keeps the list of the creation when the first reading answers after it, and drops a token answered once the page is left', async () => {
    let answerList: (tokens: PersonalTokens) => void = () => undefined;
    let answerToken: (token: CreatedPersonalToken) => void = () => undefined;
    const { unmount } = mount({ personalTokens: () => new Promise(done => { answerList = done; }), createPersonalToken: () => new Promise(done => { answerToken = done; }) });
    write('poste de Karim');
    submit();
    submit();
    await act(async () => answerToken(created));
    await act(async () => answerList({ tokens: [], groupsReadAt: null }));
    expect(await rows()).toHaveLength(1);

    write('autre');
    submit();
    expect(document.body.innerHTML).not.toContain(TOKEN);
    unmount();
    await act(async () => answerToken(created));
    expect(document.body.innerHTML).not.toContain(TOKEN);
  });

  it('revokes a token once confirmed, says what that stops, and reads who revoked it (A6.4)', async () => {
    const revoked: PersonalToken = { ...laptop, revoked: { person: 'karim', at: '2027-01-15T12:00:00Z' } };
    const personalTokens = vi.fn().mockResolvedValueOnce({ tokens: [laptop], groupsReadAt: null }).mockResolvedValue({ tokens: [revoked], groupsReadAt: null });
    const revokePersonalToken = vi.fn(async (_id: string) => undefined);
    mount({ personalTokens, revokePersonalToken });
    const button = await screen.findByRole('button', { name: 'Révoquer « poste de Karim », espace Équipe Checkout · checkout' });
    fireEvent.click(button);
    const dialog = within(screen.getByRole('dialog', { name: 'Révoquer « poste de Karim », espace Équipe Checkout · checkout' }));
    expect(dialog.getByText('Un appel déjà commencé va à son terme. Une révocation ne s\'annule pas : il faudra créer un autre jeton.')).toBeTruthy();
    expect(document.activeElement).toBe(dialog.getByRole('button', { name: 'Garder le jeton' }));
    fireEvent.click(dialog.getByRole('button', { name: 'Garder le jeton' }));
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(document.activeElement).toBe(button);
    expect(revokePersonalToken).not.toHaveBeenCalled();

    fireEvent.click(button);
    const confirm = within(screen.getByRole('dialog')).getByRole('button', { name: 'Révoquer « poste de Karim », espace Équipe Checkout · checkout' });
    fireEvent.click(confirm);
    fireEvent.click(confirm);
    expect(await screen.findByText('Révoqué par karim le 2027-01-15')).toBeTruthy();
    expect(revokePersonalToken).toHaveBeenCalledExactlyOnceWith('t1');
    expect(screen.queryByRole('button', { name: /^Révoquer/ })).toBeNull();
    expect(screen.getByRole('status').textContent).toBe('Jeton « poste de Karim » révoqué');
    expect(document.activeElement).toBe(screen.getByRole('heading', { name: 'Jetons créés' }));
  });

  // Each answer waits until the test gives it: the page asks its list again after a revocation, and while a token is created.
  const waiting = () => {
    const answers: ((tokens: PersonalTokens) => void)[] = [];
    return { personalTokens: () => new Promise<PersonalTokens>(done => { answers.push(done); }), answer: (asked: number, tokens: PersonalToken[]) => act(async () => answers[asked]?.({ tokens, groupsReadAt: null })) };
  };
  const ci: PersonalToken = { ...laptop, id: 't2', name: 'ci' };
  const over = (token: PersonalToken): PersonalToken => ({ ...token, revoked: { person: 'karim', at: '2027-01-15T12:00:00Z' } });
  const revoke = async (name: RegExp) => {
    fireEvent.click(await screen.findByRole('button', { name }));
    fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name }));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  };

  it('keeps the list asked last when the one of a former revocation answers after it', async () => {
    const { personalTokens, answer } = waiting();
    mount({ personalTokens, revokePersonalToken: async () => undefined });
    await answer(0, [laptop, ci]);
    await revoke(/« poste de Karim »/);
    await revoke(/« ci »/);
    await answer(2, [over(laptop), over(ci)]);
    await answer(1, [over(laptop), ci]);

    expect(screen.queryByRole('button', { name: /^Révoquer/ })).toBeNull();
  });

  it('loses neither the token created while the list is read again nor the revocation made while it is created', async () => {
    const { personalTokens, answer } = waiting();
    let answerToken: (token: CreatedPersonalToken) => void = () => undefined;
    mount({ personalTokens, revokePersonalToken: async () => undefined, createPersonalToken: () => new Promise(done => { answerToken = done; }) });
    await answer(0, [laptop]);
    write('ci');
    submit();
    await revoke(/« poste de Karim »/);
    await act(async () => answerToken({ ...created, tokens: [ci, laptop] }));
    await answer(1, [over(laptop)]);
    expect(await rows()).toHaveLength(2);
    await answer(2, [ci, over(laptop)]);

    expect(screen.getAllByRole('button', { name: /^Révoquer/ })).toHaveLength(1);
    expect(screen.getByRole('button', { name: /^Révoquer « ci »/ })).toBeTruthy();
  });

  it('writes in the window why Foundry did not revoke, and lets the person try again', async () => {
    const revokePersonalToken = vi.fn().mockRejectedValueOnce(new FoundryRefusal('sent', 'PersonalTokensUnreadable', [])).mockResolvedValue(undefined);
    mount({ personalTokens: async () => ({ tokens: [laptop], groupsReadAt: null }), revokePersonalToken });
    fireEvent.click(await screen.findByRole('button', { name: 'Révoquer « poste de Karim », espace Équipe Checkout · checkout' }));
    const dialog = within(screen.getByRole('dialog'));
    fireEvent.click(dialog.getByRole('button', { name: 'Révoquer « poste de Karim », espace Équipe Checkout · checkout' }));

    expect((await dialog.findByRole('alert')).textContent).toMatch(/^Foundry ne peut pas lire les jetons personnels/);
    fireEvent.click(dialog.getByRole('button', { name: 'Révoquer « poste de Karim », espace Équipe Checkout · checkout' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    expect(revokePersonalToken).toHaveBeenCalledTimes(2);
  });

  it('shows why the tokens cannot be read, and tells a person without a space that a token needs one', async () => {
    const { onRefusal } = mount({ personalTokens: async () => { throw new FoundryRefusal('sent', 'PersonalTokensUnreadable', []); } }, { spaces: [], teamSpace: undefined });

    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith({ message: 'sent', reason: 'PersonalTokensUnreadable', parameters: [] }));
    expect(screen.queryByRole('form')).toBeNull();
    expect(screen.getByText(/^Vous n'avez de rôle dans aucun espace d'équipe/)).toBeTruthy();
  });
});
