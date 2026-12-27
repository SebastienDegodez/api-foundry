import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { ContractScoreViewModel } from '../useContractScoreViewModel/useContractScoreViewModel';
import { ContractScoreView } from './ContractScoreView';

afterEach(cleanup);

const label = (key: string) => `[${key}]`;
const totals: NonNullable<ContractScoreViewModel['score']> = {
  totals: [{ key: 'agents', text: 'Agents : 26 / 55', width: '47%' }, { key: 'humans', text: 'Humains : 25 / 60', width: '41%' }],
  scored: 'Version 1.0, notée le 2026-12-27',
  criteria: []
};

describe('ContractScoreView', () => {
  it('shows both totals, that the grid is under construction and that the detail stays with the owner team', () => {
    render(<ContractScoreView viewModel={{ label, score: totals }} />);
    const card = within(screen.getByRole('region', { name: '[ui.score.title]' }));
    expect(card.getAllByRole('listitem').map(item => item.textContent)).toEqual(['Agents : 26 / 55', 'Humains : 25 / 60']);
    expect(card.getByText('Version 1.0, notée le 2026-12-27')).toBeTruthy();
    expect(card.getByText('[ui.score.building]')).toBeTruthy();
    expect(card.getByText('[ui.score.private]')).toBeTruthy();
    expect(card.queryByRole('table')).toBeNull();
  });

  it('shows the points of each criterion to the owner team', () => {
    render(<ContractScoreView viewModel={{ label, score: { ...totals, criteria: [
      { criterion: 'presentation', name: 'API présentée', agents: 'non compté', humans: '10 / 10' }] } }} />);
    const table = within(screen.getByRole('table', { name: '[ui.score.criteria]' }));
    expect(table.getByRole('rowheader', { name: 'API présentée' })).toBeTruthy();
    expect(table.getAllByRole('cell').map(cell => cell.textContent)).toEqual(['non compté', '10 / 10']);
    expect(screen.queryByText('[ui.score.private]')).toBeNull();
  });

  it('shows nothing without points', () => {
    const { container } = render(<ContractScoreView viewModel={{ label, score: null }} />);
    expect(container.textContent).toBe('');
  });
});
