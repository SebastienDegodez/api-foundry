import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ContractScoreViewModel, CriterionDetail, FamilyDetail } from '../useContractScoreViewModel/useContractScoreViewModel';
import { ContractScoreView } from './ContractScoreView';

afterEach(cleanup);

const label = (key: string) => `[${key}]`;
const totals: NonNullable<ContractScoreViewModel['score']> = {
  totals: [{ key: 'agents', text: 'Agents : 26 / 55', status: 'Base, à confirmer · 47 %', grace: 'Gardé jusqu’au 2027-01-26.', limits: ['Un serveur est en http.'], width: '47%' }, { key: 'humans', text: 'Humains : 25 / 60', status: 'Base · 41 %', grace: null, limits: [], width: '41%' }],
  scored: 'Version 1.0, notée le 2026-12-27',
  start: [],
  moves: null,
  families: []
};

const criterion = (overrides: Partial<CriterionDetail>): CriterionDetail => ({
  criterion: 'conforming-examples', name: 'Exemples', state: 'todo', stateText: 'À faire', points: ['Agents 0 / 10', 'Humains 0 / 20'],
  why: 'Un exemple montre la forme.', toDo: null, madeUp: null, open: false, toggle: () => undefined, ...overrides
});
const family = (overrides: Partial<FamilyDetail>): FamilyDetail => ({
  family: 'understand', name: 'Comprendre', open: true, toggle: () => undefined, criteria: [criterion({})],
  points: [{ key: 'agents', audience: 'Agents', points: '26 / 55', bar: { width: '47%', full: false } }, { key: 'humans', audience: 'Humains', points: '25 / 25', bar: { width: '100%', full: true } }],
  ...overrides
});

describe('ContractScoreView', () => {
  it('shows both totals with their status, until when it is kept, what keeps it lower, and that the detail stays with the owner team', () => {
    render(<ContractScoreView viewModel={{ label, score: totals }} />);
    const card = within(screen.getByRole('region', { name: '[ui.score.title]' }));
    expect(card.getAllByRole('listitem').map(item => item.textContent)).toEqual(['Agents : 26 / 55Base, à confirmer · 47 %Gardé jusqu’au 2027-01-26.Un serveur est en http.', 'Humains : 25 / 60Base · 41 %']);
    expect(card.getByText('Version 1.0, notée le 2026-12-27')).toBeTruthy();
    expect(card.getByText('[ui.score.private]')).toBeTruthy();
    expect(card.queryByRole('group')).toBeNull();
  });

  it('shows each family with its points, and its criteria with their state, to the owner team', () => {
    render(<ContractScoreView viewModel={{ label, score: { ...totals, families: [
      family({}), family({ family: 'bonus', name: 'Bonus', open: false, points: [{ key: 'humans', audience: 'Humains', points: '+2', bar: null }], criteria: [] })] } }} />);
    const criteria = screen.getByRole('list', { name: 'Comprendre' });
    const opened = criteria.closest('details');
    expect(opened?.open).toBe(true);
    expect(opened?.querySelector('summary')?.textContent).toBe('ComprendreAgents 26 / 55Humains 25 / 25');
    expect(within(criteria).getByRole('listitem').textContent).toContain('À faireExemplesAgents 0 / 10Humains 0 / 20');
    expect(screen.getByRole('list', { name: 'Bonus', hidden: true }).closest('details')?.open).toBe(false);
    expect(screen.queryByText('[ui.score.private]')).toBeNull();
  });

  it('shows in an open criterion why it counts, what to do, where, and the screen that helps', () => {
    const open = vi.fn();
    render(<ContractScoreView viewModel={{ label, score: { ...totals, families: [family({ criteria: [criterion({ open: true, toDo: {
      text: 'Ajouter 8 exemples', gain: 'Agents +10', places: ['POST /claims › 201'], more: 'et 7 de plus', help: { note: 'Une aide de Foundry', text: 'Générer', open } } })] })] } }} />);
    expect(screen.getAllByRole('definition').map(one => one.textContent)).toEqual([
      'Un exemple montre la forme.', 'Ajouter 8 exemples Agents +10GénérerUne aide de Foundry', 'POST /claims › 201et 7 de plus'
    ]);
    screen.getByRole('button', { name: 'Générer' }).click();
    expect(open).toHaveBeenCalledOnce();
  });

  it('shows only why an earned criterion counts', () => {
    render(<ContractScoreView viewModel={{ label, score: { ...totals, families: [family({ criteria: [criterion({ open: true, state: 'earned', stateText: 'Acquis' })] })] } }} />);
    expect(screen.getAllByRole('definition').map(one => one.textContent)).toEqual(['Un exemple montre la forme.']);
  });

  it('says in a criterion without anything to do that the bonuses make up for its points', () => {
    render(<ContractScoreView viewModel={{ label, score: { ...totals, families: [family({ criteria: [criterion({ open: true, madeUp: 'Vos bonus compensent.' })] })] } }} />);
    expect(screen.getAllByRole('definition').map(one => one.textContent)).toEqual(['Un exemple montre la forme.', 'Vos bonus compensent.']);
  });

  it('tells which family and which criterion the person opens or closes', async () => {
    const ofFamily = vi.fn();
    const ofCriterion = vi.fn();
    render(<ContractScoreView viewModel={{ label, score: { ...totals, families: [family({ toggle: ofFamily, criteria: [criterion({ toggle: ofCriterion })] })] } }} />);
    screen.getByText('Exemples').click();
    await waitFor(() => expect(ofCriterion).toHaveBeenCalledWith(true));
    screen.getByText('Comprendre').click();
    await waitFor(() => expect(ofFamily).toHaveBeenLastCalledWith(false));
  });

  it('leads from where to start to the criterion, which takes the focus', async () => {
    const show = vi.fn();
    render(<ContractScoreView viewModel={{ label, score: { ...totals, families: [family({})],
      start: [{ criterion: 'conforming-examples', text: 'Ajouter 8 exemples', gain: 'Agents +10', show }] } }} />);
    within(screen.getByRole('list', { name: '[ui.score.improve]' })).getByRole('button', { name: 'Ajouter 8 exemples Agents +10' }).click();
    expect(show).toHaveBeenCalledOnce();
    await waitFor(() => expect(document.activeElement?.textContent).toBe('À faireExemplesAgents 0 / 10Humains 0 / 20'));
  });

  it('shows why the points moved to everyone, the older moves folded', () => {
    const line = (day: number) => ({ key: `${day}`, title: `2026-12-${day} · Contrat modifié`, short: 'Agents 51 → 60', totals: ['Agents : 62 → 72'], criteria: day === 28 ? ['Exemples : +10'] : [] });
    render(<ContractScoreView viewModel={{ label, score: { ...totals, moves: { first: [line(28)], others: { text: 'Voir l’autre', lines: [line(27)] } } } }} />);
    expect(screen.getByRole('list', { name: '[ui.score.moves]' }).textContent).toBe('2026-12-28 · Contrat modifié Agents 51 → 60Agents : 62 → 72Exemples : +10');
    const others = screen.getByRole('list', { name: 'Voir l’autre', hidden: true });
    expect([others.textContent, others.closest('details')?.open]).toEqual(['2026-12-27 · Contrat modifié Agents 51 → 60Agents : 62 → 72', false]);
    expect(screen.queryByRole('heading', { name: '[ui.score.criteria]' })).toBeNull();
  });

  it('shows nothing without points', () => {
    const { container } = render(<ContractScoreView viewModel={{ label, score: null }} />);
    expect(container.textContent).toBe('');
  });
});
