import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ContractScoreViewModel } from '../useContractScoreViewModel/useContractScoreViewModel';
import { ContractScoreView } from './ContractScoreView';

afterEach(cleanup);

const label = (key: string) => `[${key}]`;
const totals: NonNullable<ContractScoreViewModel['score']> = {
  totals: [{ key: 'agents', text: 'Agents : 26 / 55', status: 'Base, à confirmer · 47 %', grace: 'Gardé jusqu’au 2027-01-26.', limits: ['Un serveur est en http.'], width: '47%' }, { key: 'humans', text: 'Humains : 25 / 60', status: 'Base · 41 %', grace: null, limits: [], width: '41%' }],
  scored: 'Version 1.0, notée le 2026-12-27',
  improvements: null,
  moves: null,
  families: []
};

describe('ContractScoreView', () => {
  it('shows both totals with their status, until when it is kept, what keeps it lower, and that the detail stays with the owner team', () => {
    render(<ContractScoreView viewModel={{ label, score: totals }} />);
    const card = within(screen.getByRole('region', { name: '[ui.score.title]' }));
    expect(card.getAllByRole('listitem').map(item => item.textContent)).toEqual(['Agents : 26 / 55Base, à confirmer · 47 %Gardé jusqu’au 2027-01-26.Un serveur est en http.', 'Humains : 25 / 60Base · 41 %']);
    expect(card.getByText('Version 1.0, notée le 2026-12-27')).toBeTruthy();
    expect(card.getByText('[ui.score.private]')).toBeTruthy();
    expect(card.queryByRole('table')).toBeNull();
  });

  it('shows the points of each criterion to the owner team, by family', () => {
    render(<ContractScoreView viewModel={{ label, score: { ...totals, families: [
      { family: 'understand', name: 'Comprendre', criteria: [{ criterion: 'presentation', name: 'API présentée', agents: 'non compté', humans: '10 / 10' }] },
      { family: 'recover', name: 'Se rattraper', criteria: [{ criterion: 'call-limit', name: 'Limite', agents: '0 / 5', humans: 'non compté' }] }] } }} />);
    const table = within(screen.getByRole('table', { name: '[ui.score.criteria]' }));
    expect(table.getAllByRole('rowgroup').slice(1).map(group => within(group).getAllByRole('rowheader').map(header => header.textContent)))
      .toEqual([['Comprendre', 'API présentée'], ['Se rattraper', 'Limite']]);
    expect(table.getAllByRole('cell').map(cell => cell.textContent)).toEqual(['non compté', '10 / 10', '0 / 5', 'non compté']);
    expect(screen.queryByText('[ui.score.private]')).toBeNull();
  });

  it('shows how to earn points, the others folded under the first ones, each with the screen that helps', () => {
    const open = vi.fn();
    render(<ContractScoreView viewModel={{ label, score: { ...totals, improvements: {
      first: [{ criterion: 'conforming-examples', text: 'Ajouter 8 exemples', gain: 'Agents +10 · Humains +20', where: 'POST /claims › 201', help: { note: 'Une aide de Foundry', text: 'Générer', open } }],
      others: { text: 'Voir l’autre', lines: [{ criterion: 'contact', text: 'Ajouter un contact', gain: 'Humains +2', where: null, help: null }] } } } }} />);
    const first = screen.getByRole('list', { name: '[ui.score.improve]' });
    const others = screen.getByRole('list', { name: 'Voir l’autre', hidden: true });
    expect(first.textContent).toBe('Ajouter 8 exemples Agents +10 · Humains +20POST /claims › 201GénérerUne aide de Foundry');
    expect(others.textContent).toBe('Ajouter un contact Humains +2');
    expect(others.closest('details')?.open).toBe(false);
    screen.getByRole('button', { name: 'Générer' }).click();
    expect(open).toHaveBeenCalledOnce();
  });

  it('shows why the points moved to everyone, the older moves folded', () => {
    const line = (day: number) => ({ key: `${day}`, title: `2026-12-${day} · Contrat modifié`, totals: ['Agents : 62 → 72'], criteria: day === 28 ? ['Exemples : +10'] : [] });
    render(<ContractScoreView viewModel={{ label, score: { ...totals, moves: { first: [line(28)], others: { text: 'Voir l’autre', lines: [line(27)] } } } }} />);
    expect(screen.getByRole('list', { name: '[ui.score.moves]' }).textContent).toBe('2026-12-28 · Contrat modifiéAgents : 62 → 72Exemples : +10');
    const others = screen.getByRole('list', { name: 'Voir l’autre', hidden: true });
    expect([others.textContent, others.closest('details')?.open]).toEqual(['2026-12-27 · Contrat modifiéAgents : 62 → 72', false]);
    expect(screen.queryByRole('heading', { name: '[ui.score.criteria]' })).toBeNull();
  });

  it('shows nothing without points', () => {
    const { container } = render(<ContractScoreView viewModel={{ label, score: null }} />);
    expect(container.textContent).toBe('');
  });
});
