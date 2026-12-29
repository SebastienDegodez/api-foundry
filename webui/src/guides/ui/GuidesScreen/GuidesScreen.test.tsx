import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { resolve } from 'node:path';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiGuide, type ApiGuides } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { GuidesScreen } from './GuidesScreen';

afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '../src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const owner = { kind: 'team' as const, teams: ['payments-team'] };
const first = { name: '01-premier.md', title: 'Premier remboursement', changedAt: '2026-12-20T12:00:00Z' };
const second = { name: '02-partiel.md', title: 'Remboursement partiel', changedAt: null };
const both: ApiGuides = { owner, guides: [first, second], leftOut: null, sharedWithPrivate: false };
const textOf = (guide: string): ApiGuide => ({ owner, ...(guide === first.name ? first : second), text: `Texte de ${guide}` });

const shown = (guides: ApiGuides, apiGuide = vi.fn(async (_api: string, guide: string) => textOf(guide)), onRefusal = vi.fn()) => {
  render(<GuidesScreen api={fakeFoundryApi({ apiGuide })} name="acme-payments" guides={guides} labels={labels} onRefusal={onRefusal} />);
  return { apiGuide, onRefusal };
};

describe('GuidesScreen', () => {
  it('opens the first guide, says who wrote it, that nothing verified it, and when it changed', async () => {
    shown(both);
    const guide = screen.getByRole('article', { name: 'Premier remboursement' });
    expect(within(guide).getByText('Lecture du guide…')).toBeTruthy();
    expect(await within(guide).findByText('Texte de 01-premier.md')).toBeTruthy();
    expect(guide.textContent).toContain('Écrit par l\'équipe payments-team. Non vérifié par Microcks ni par le trafic. Modifié le 2026-12-20.');
  });

  it('lists the guides in the order of the team, opens the one chosen and reads each text once', async () => {
    const { apiGuide } = shown(both);
    await screen.findByText('Texte de 01-premier.md');
    const list = within(screen.getByRole('navigation', { name: 'Guides de acme-payments' }));
    expect(list.getAllByRole('button').map(entry => [entry.textContent, entry.getAttribute('aria-current')])).toEqual([['Premier remboursement', 'page'], ['Remboursement partiel', null]]);
    fireEvent.click(list.getByRole('button', { name: 'Remboursement partiel' }));
    expect(await screen.findByText('Texte de 02-partiel.md')).toBeTruthy();
    expect(screen.getByText('Écrit par l\'équipe payments-team. Non vérifié par Microcks ni par le trafic.')).toBeTruthy();
    fireEvent.click(list.getByRole('button', { name: 'Premier remboursement' }));
    expect(screen.getByText('Texte de 01-premier.md')).toBeTruthy();
    expect(apiGuide.mock.calls).toEqual([['acme-payments', '01-premier.md'], ['acme-payments', '02-partiel.md']]);
  });

  it('drops the text of a guide that is no longer the one chosen, and reads it again when it is', async () => {
    const answers: Record<string, (guide: ApiGuide) => void> = {};
    shown(both, vi.fn((_api: string, guide: string) => new Promise<ApiGuide>(answer => { answers[guide] = answer; })));
    fireEvent.click(screen.getByRole('button', { name: 'Remboursement partiel' }));
    await act(async () => answers['01-premier.md']?.(textOf('01-premier.md')));
    expect(screen.queryByText('Texte de 01-premier.md')).toBeNull();
    await act(async () => answers['02-partiel.md']?.(textOf('02-partiel.md')));
    expect(screen.getByText('Texte de 02-partiel.md')).toBeTruthy();
  });

  it('lists nothing beside a single guide', async () => {
    shown({ ...both, guides: [first] });
    await screen.findByText('Texte de 01-premier.md');
    expect(screen.queryByRole('navigation')).toBeNull();
  });

  it('tells the owner team which guides are not shown, even when none is', () => {
    const { apiGuide } = shown({ owner, guides: [], leftOut: { tooLong: ['long.md'], tooMany: 2, most: 50, longestKilobytes: 200 }, sharedWithPrivate: false });
    const told = within(screen.getByRole('region', { name: 'Guides non affichés' }));
    expect(told.getByText('2 de plus que la limite de 50 guides : les derniers par nom de fichier ne sont pas affichés.')).toBeTruthy();
    expect(told.getByText('Plus longs que 200 Ko : long.md.')).toBeTruthy();
    expect(screen.queryByRole('article')).toBeNull();
    expect(apiGuide).not.toHaveBeenCalled();
  });

  it('tells the owner team that a private API keeps the guides from the other teams, and nobody else', () => {
    shown({ ...both, sharedWithPrivate: true });
    expect(within(screen.getByRole('region', { name: 'Guides cachés aux autres équipes' })).getByText(/^Une autre API de ce dossier est privée/)).toBeTruthy();
    expect(screen.queryByRole('region', { name: 'Guides non affichés' })).toBeNull();
    cleanup();
    shown(both);
    expect(screen.queryByRole('region')).toBeNull();
  });

  it('says that a guide could not be read, and reads it again when asked', async () => {
    const apiGuide = vi.fn(async (_api: string, guide: string) => textOf(guide)).mockRejectedValueOnce(new Error('no answer'));
    shown(both, apiGuide);
    expect(await screen.findByText(/^Ce guide n'a pas pu être lu\.$/)).toBeTruthy();
    expect(screen.queryByText('Lecture du guide…')).toBeNull();
    expect(screen.getByRole('article').getAttribute('aria-busy')).toBe('false');
    fireEvent.click(screen.getByRole('button', { name: 'Réessayer' }));
    expect(await screen.findByText('Texte de 01-premier.md')).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Réessayer' })).toBeNull();
  });

  it('gives the refusal of Foundry to the shell', async () => {
    const { onRefusal } = shown(both, vi.fn(async () => { throw new FoundryRefusal('gone', 'ApiGuideNotFound', ['acme-payments', '01-premier.md']); }));
    await vi.waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'ApiGuideNotFound' })));
  });
});
