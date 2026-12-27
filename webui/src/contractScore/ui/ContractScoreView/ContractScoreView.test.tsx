import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { ContractScoreViewModel } from '../useContractScoreViewModel/useContractScoreViewModel';
import { ContractScoreView } from './ContractScoreView';

afterEach(cleanup);

const label = (key: string) => `[${key}]`;
const totals: NonNullable<ContractScoreViewModel['score']> = {
  totals: [{ key: 'agents', text: 'Agents : 26 / 55', status: 'Base · 47 %', limits: ['Un serveur est en http.'], width: '47%' }, { key: 'humans', text: 'Humains : 25 / 60', status: 'Base · 41 %', limits: [], width: '41%' }],
  scored: 'Version 1.0, notée le 2026-12-27',
  families: []
};

describe('ContractScoreView', () => {
  it('shows both totals with their status, what keeps it lower, and that the detail stays with the owner team', () => {
    render(<ContractScoreView viewModel={{ label, score: totals }} />);
    const card = within(screen.getByRole('region', { name: '[ui.score.title]' }));
    expect(card.getAllByRole('listitem').map(item => item.textContent)).toEqual(['Agents : 26 / 55Base · 47 %Un serveur est en http.', 'Humains : 25 / 60Base · 41 %']);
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

  it('shows nothing without points', () => {
    const { container } = render(<ContractScoreView viewModel={{ label, score: null }} />);
    expect(container.textContent).toBe('');
  });
});
