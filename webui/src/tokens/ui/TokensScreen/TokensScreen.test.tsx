import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type CreatedPersonalToken, type PersonalToken, type PersonalTokens } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { TokensScreen } from './TokensScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const TOKEN = `foundry_pat_${'0123456789abcdef'.repeat(4)}`;
const laptop: PersonalToken = { id: 't1', name: 'poste de Karim', space: 'checkout', permission: 'reading', expiresOn: '2027-02-11', expired: false };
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
    expect(await screen.findByText('Vous n\'avez pas encore de jeton.')).toBeTruthy();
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
    expect(await rows()).toEqual([['poste de Karim', 'Équipe Checkout · checkout', 'Lecture', '2027-02-11']]);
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
    write('intégration');
    choose('Espace', 'paiements');
    choose('Permission', 'generation');
    choose('Durée', '90');
    expect(form().getByText('Génère aussi des exemples. N\'ouvre aucune pull request.')).toBeTruthy();
    submit();

    await waitFor(() => expect(createPersonalToken).toHaveBeenCalledExactlyOnceWith({ name: 'intégration', space: 'paiements', permission: 'generation', days: 90 }));
    await screen.findByText(TOKEN);
  });

  it('writes why Foundry refused under the form, in the language of the page, and keeps what was typed', async () => {
    mount({ createPersonalToken: async () => { throw new FoundryRefusal('sent', 'TokenDurationRefused', ['1', '365']); } });
    write('poste de Karim');
    submit();

    expect((await form().findByRole('alert')).textContent).toBe('Un jeton dure de 1 à 365 jours : il expire toujours');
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

  it('shows why the tokens cannot be read, and tells a person without a space that a token needs one', async () => {
    const { onRefusal } = mount({ personalTokens: async () => { throw new FoundryRefusal('sent', 'PersonalTokensUnreadable', []); } }, { spaces: [], teamSpace: undefined });

    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith({ message: 'sent', reason: 'PersonalTokensUnreadable', parameters: [] }));
    expect(screen.queryByRole('form')).toBeNull();
    expect(screen.getByText(/^Vous n'avez de rôle dans aucun espace d'équipe/)).toBeTruthy();
  });
});
