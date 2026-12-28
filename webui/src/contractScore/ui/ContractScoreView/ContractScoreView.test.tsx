import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { AudienceBar, ContractScoreViewModel, CorrectionDetail, CriterionDetail, FamilyLine } from '../useContractScoreViewModel/useContractScoreViewModel';
import { ContractScoreView } from './ContractScoreView';

afterEach(cleanup);

const label = (key: string) => `[${key}]`;
const AGENTS = { audience: 'agents' as const, name: 'Agents' };
const HUMANS = { audience: 'humans' as const, name: 'Humains' };
const bars: AudienceBar[] = [{ ...AGENTS, points: '26 / 55', width: '47%' }, { ...HUMANS, points: '30 / 60', width: '50%' }];
const totals: NonNullable<ContractScoreViewModel['score']> = {
  standings: [{ ...AGENTS, status: 'Base, à confirmer', share: '51 % · 62 / 120', width: '51%' }, { ...HUMANS, status: 'Prête', share: '80 % · 84 / 105', width: '80%' }],
  reasons: [{ text: 'Gardé jusqu’au 2027-01-26.', audiences: [AGENTS] }, { text: 'Un serveur est en http.', audiences: [AGENTS, HUMANS] }],
  scored: 'Version 1.0, notée le 2026-12-27',
  first: null,
  overloads: null,
  moves: null,
  families: [{ family: 'understand', name: 'Comprendre', points: bars, detail: null }],
  withheld: true
};

const correction = (overrides: Partial<CorrectionDetail> = {}): CorrectionDetail => ({
  text: 'Ajouter 8 exemples', gains: [{ ...AGENTS, points: '+10' }, { ...HUMANS, points: '+20' }], unlocks: 'Débloque le statut', places: ['POST /claims › 201'], more: 'et 7 de plus', help: null, ...overrides
});
const criterion = (overrides: Partial<CriterionDetail> = {}): CriterionDetail => ({
  criterion: 'conforming-examples', name: 'Exemples', earned: false, stateText: 'À faire', points: [{ ...AGENTS, points: '0 / 10' }], why: 'Un exemple montre la forme.',
  proof: { text: 'Mesuré par une étude', source: { address: 'https://docs.example.test/preuves#added-examples', text: 'Voir la source', newWindow: '(nouvelle fenêtre)' } },
  correction: correction(), open: false, toggle: () => undefined, ...overrides
});
const family = (overrides: Partial<NonNullable<FamilyLine['detail']>> = {}): FamilyLine => ({
  family: 'understand', name: 'Comprendre', points: bars,
  detail: { summary: '1 à corriger', earned: false, criteria: [criterion()], open: true, toggle: () => undefined, ...overrides }
});
const title = () => undefined;
const shown = (...families: FamilyLine[]): Pick<ContractScoreViewModel, 'label' | 'score'> => ({ label, score: { ...totals, withheld: false, families } });

describe('ContractScoreView', () => {
  it('shows to everyone where each audience stands, what holds its status, the points of each family, and that what to correct stays with the owner team', () => {
    render(<ContractScoreView viewModel={{ label, score: totals }} />);
    const card = within(screen.getByRole('region', { name: '[ui.score.title]' }));
    expect(within(card.getByRole('list', { name: '[ui.score.title]' })).getAllByRole('listitem').map(item => item.textContent))
      .toEqual(['🤖 Agents Base, à confirmer 51 % · 62 / 120', '👤 Humains Prête 80 % · 84 / 105']);
    expect(within(card.getByText('Un serveur est en http.')).getAllByRole('img').map(mark => mark.getAttribute('aria-label'))).toEqual(['Agents', 'Humains']);
    for (const text of ['Gardé jusqu’au 2027-01-26.', 'Version 1.0, notée le 2026-12-27', '[ui.score.private]']) {
      expect(card.getByText(text)).toBeTruthy();
    }
    expect(within(card.getByRole('list', { name: '[ui.score.criteria]' })).getAllByRole('listitem').map(item => item.textContent)).toEqual(['Comprendre 🤖 26 / 55👤 30 / 60']);
    expect(card.queryByRole('group')).toBeNull();
  });

  it('shows to the owner team what is left in each family, opened each criterion with how it stands', () => {
    render(<ContractScoreView viewModel={shown(family(), { ...family({ open: false, earned: true, summary: 'Acquis' }), family: 'follow', name: 'Suivre' })} />);
    const criteria = screen.getByRole('list', { name: 'Comprendre' });
    const opened = criteria.closest('details');
    expect(opened?.open).toBe(true);
    expect(opened?.querySelector('summary')?.textContent).toBe('Comprendre 1 à corriger🤖 26 / 55👤 30 / 60');
    expect(criteria.querySelector('summary')?.textContent).toBe('Exemples À faire 🤖 0 / 10');
    expect(screen.getByText('Suivre').closest('details')?.open).toBe(false);
    expect(screen.queryByText('[ui.score.private]')).toBeNull();
  });

  it('shows in an open criterion why it counts, what to do, what it brings, where, and the screen that helps', () => {
    const open = vi.fn();
    render(<ContractScoreView viewModel={shown(family({ criteria: [criterion({ open: true, correction: correction({ help: { note: 'Une aide de Foundry', text: 'Générer', open } }) })] }))} />);
    for (const text of ['Un exemple montre la forme.', 'Ajouter 8 exemples', '+10', '+20', 'Débloque le statut', 'Une aide de Foundry']) {
      expect(screen.getByText(text)).toBeTruthy();
    }
    expect(screen.getByRole('link', { name: 'Voir la source (nouvelle fenêtre)' }).getAttribute('href')).toBe('https://docs.example.test/preuves#added-examples');
    expect(screen.getByRole('link', { name: 'Voir la source (nouvelle fenêtre)' }).parentElement?.textContent).toBe('Mesuré par une étude · Voir la source (nouvelle fenêtre)');
    expect(within(screen.getByText('POST /claims › 201').closest('ul') as HTMLElement).getAllByRole('listitem').map(one => one.textContent)).toEqual(['POST /claims › 201', 'et 7 de plus']);
    screen.getByRole('button', { name: 'Générer' }).click();
    expect(open).toHaveBeenCalledOnce();
  });

  it('shows neither place nor screen without any, and nothing to do on an earned criterion', () => {
    render(<ContractScoreView viewModel={shown(family({ criteria: [
      criterion({ open: true, correction: correction({ places: [], more: null, unlocks: null }) }),
      criterion({ criterion: 'paths-without-verb', why: 'Le chemin nomme la ressource.', proof: { text: 'Usage', source: null }, earned: true, stateText: 'Acquis', correction: null })
    ] }))} />);
    expect(within(screen.getByRole('list', { name: 'Comprendre' })).queryByRole('list')).toBeNull();
    expect(screen.queryByRole('button')).toBeNull();
    expect(screen.getByText('Le chemin nomme la ressource.').parentElement?.childElementCount).toBe(2);
    expect(within(screen.getByText('Le chemin nomme la ressource.').parentElement as HTMLElement).queryByRole('link')).toBeNull();
  });

  it('tells which family and which criterion the person opens or closes', async () => {
    const ofFamily = vi.fn();
    const ofCriterion = vi.fn();
    render(<ContractScoreView viewModel={shown(family({ toggle: ofFamily, criteria: [criterion({ toggle: ofCriterion })] }))} />);
    screen.getByText('Exemples').click();
    await waitFor(() => expect(ofCriterion).toHaveBeenCalledWith(true));
    screen.getByText('Comprendre').click();
    await waitFor(() => expect(ofFamily).toHaveBeenLastCalledWith(false));
  });

  it('leads from what to correct first to that correction, which takes the focus', async () => {
    const show = vi.fn();
    const viewModel = shown(family());
    render(<ContractScoreView viewModel={{ label, score: viewModel.score && { ...viewModel.score, first: { criterion: 'conforming-examples', text: 'Ajouter 8 exemples', gains: [{ ...AGENTS, points: '+10' }, { ...HUMANS, points: '+20' }], unlocks: null, show } } }} />);
    screen.getByRole('button', { name: 'Ajouter 8 exemples Agents +10 Humains +20' }).click();
    expect(show).toHaveBeenCalledOnce();
    await waitFor(() => expect(document.activeElement?.closest('li')?.textContent).toContain('Un exemple montre la forme.'));
  });

  it('shows under what to correct first what is too heavy for an agent, each correction folded (#1021 AC-05)', () => {
    const line = { correction: 'write-maximum', sent: false, text: 'Écrire le maximum', count: '6 opérations', why: 'Un appel peut tout renvoyer.', more: 'et 5 de plus',
      operations: [{ operation: 'GET /payments', weight: 'Environ 490 tokens', fix: 'Par exemple 20' }] };
    const heavy = { ...line, correction: 'lighten-sends', sent: true, text: 'Alléger les envois', count: '1 opération', more: null, operations: [{ operation: 'POST /payments', weight: '307 champs', fix: null }] };
    render(<ContractScoreView viewModel={{ label, score: { ...totals, overloads: [heavy, line] } }} />);
    expect(screen.getByRole('heading', { name: '[ui.score.load]' })).toBeTruthy();
    expect(screen.getByText('[ui.score.load.note]')).toBeTruthy();
    const operations = (name: string) => screen.getByRole('list', { name, hidden: true });
    expect(within(operations('Alléger les envois')).getAllByRole('listitem', { hidden: true }).map(one => one.textContent)).toEqual(['POST /payments307 champs']);
    expect(within(operations('Écrire le maximum')).getAllByRole('listitem', { hidden: true }).map(one => one.textContent)).toEqual(['GET /paymentsEnviron 490 tokensPar exemple 20', 'et 5 de plus']);
    expect(operations('Écrire le maximum').closest('details')?.open).toBe(false);
  });

  it('shows no alert when nothing is too heavy, nor to who does not own the API (#1021 AC-06, AC-09)', () => {
    render(<ContractScoreView viewModel={{ label, score: totals }} />);
    expect(screen.queryByRole('heading', { name: '[ui.score.load]' })).toBeNull();
  });

  it('shows why the points moved to everyone, the older moves folded', () => {
    const line = (day: number) => ({ key: `${day}`, title: `2026-12-${day} · Contrat modifié`,
      sides: [{ ...AGENTS, short: '51 → 60', total: '62 → 72', criteria: day === 28 ? ['Exemples : +10'] : [] }] });
    render(<ContractScoreView viewModel={{ label, score: { ...totals, moves: { first: [line(28)], others: { text: 'Voir l’autre', lines: [line(27)] } } } }} />);
    const moves = screen.getByRole('list', { name: '[ui.score.moves]', hidden: true });
    expect([moves.textContent, moves.closest('details')?.open]).toEqual(['2026-12-28 · Contrat modifié 🤖 51 → 60🤖 62 → 72Exemples : +10', false]);
    const others = screen.getByRole('list', { name: 'Voir l’autre', hidden: true });
    expect([others.textContent, others.closest('details')?.open]).toEqual(['2026-12-27 · Contrat modifié 🤖 51 → 60🤖 62 → 72', false]);
  });

  it('shows nothing without points', () => {
    const { container } = render(<ContractScoreView viewModel={{ label, score: null }} />);
    expect(container.textContent).toBe('');
  });

  it('says above the points that they are not up to date, with their date, and has them counted again (#1014 AC-04)', () => {
    const act = vi.fn();
    const scoring = { node: () => undefined, text: '5 essais.', last: 'Dernière note connue :', refusal: null,
      failed: { outdated: 'Pas à jour', none: 'Pas calculée', owner: null, restart: { text: 'Relancer', busy: false, act } } };
    const { rerender } = render(<ContractScoreView viewModel={{ label, score: totals }} scoring={{ title, note: scoring }} />);
    expect(screen.getByRole('status').textContent).toBe('Pas à jour5 essais.Dernière note connue : Version 1.0, notée le 2026-12-27');
    expect(screen.getAllByText(/Version 1.0, notée le/)).toHaveLength(1);
    screen.getByRole('button', { name: 'Relancer' }).click();
    expect(act).toHaveBeenCalledOnce();

    rerender(<ContractScoreView viewModel={{ label, score: null }} scoring={{ title, note: { ...scoring, failed: { ...scoring.failed, owner: 'Demandez.', restart: null }, refusal: 'Refusé.' } }} />);
    expect(screen.getByRole('region', { name: '[ui.score.title]' })).toBeTruthy();
    expect(screen.getByRole('status').textContent).toBe('Pas calculée5 essais.Demandez.');
    expect(screen.getByRole('alert').textContent).toBe('Refusé.');
    expect(screen.queryByRole('button')).toBeNull();
  });

  it('says that the points of the last contract arrive, above the last ones or alone (#1014)', () => {
    const scoring = { node: () => undefined, text: 'La note arrive.', last: 'Dernière note connue :', failed: null, refusal: null };
    render(<ContractScoreView viewModel={{ label, score: null }} scoring={{ title, note: scoring }} />);
    expect(screen.getByRole('status').textContent).toBe('La note arrive.');
  });
});
