import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { ContributionView } from './ContributionView';

afterEach(cleanup);

const label = (key: string) => `[${key}]`;
const title = 'Avec Foundry et Microcks : +5';
const outOf = 'Sur 40 points possibles.';

describe('ContributionView', () => {
  it('shows the total, that it is apart, and that the detail stays with the owner team (AC-01)', () => {
    render(<ContributionView viewModel={{ label, contribution: { title, outOf, compared: null, needs: null, moves: [] } }} />);
    const card = within(screen.getByRole('region', { name: title }));
    expect(card.getByRole('heading', { level: 3, name: title })).toBeTruthy();
    expect(card.getByText(outOf)).toBeTruthy();
    expect(card.getByText('[ui.contribution.apart]')).toBeTruthy();
    expect(card.getByText('[ui.contribution.private]')).toBeTruthy();
    expect(card.queryByRole('table')).toBeNull();
  });

  it('shows the points of each need to the owner team', () => {
    render(<ContributionView viewModel={{ label, contribution: { title, outOf, compared: null, needs: [{ need: 'owner', name: 'Équipe propriétaire connue', points: '5 / 5' }], moves: [] } }} />);
    const table = within(screen.getByRole('table', { name: '[ui.contribution.needs]' }));
    expect(table.getAllByRole('columnheader').map(header => header.textContent)).toEqual(['[ui.contribution.need]', '[ui.contribution.points]']);
    expect(table.getByRole('rowheader', { name: 'Équipe propriétaire connue' })).toBeTruthy();
    expect(table.getByRole('cell', { name: '5 / 5' })).toBeTruthy();
    expect(screen.queryByText('[ui.contribution.private]')).toBeNull();
  });

  it('shows when the traffic was last compared, to everyone', () => {
    const compared = 'Dernier trafic comparé au contrat : le 2026-12-26 à 09:00.';
    render(<ContributionView viewModel={{ label, contribution: { title, outOf, compared, needs: null, moves: [] } }} />);
    expect(screen.getByText(`${outOf} ${compared}`)).toBeTruthy();
  });

  it('shows why the total moved, folded', () => {
    const moves = [{ at: '2026-12-28T12:00:00Z', title: '2026-12-28 · Foundry ou Microcks', short: '+5 → +10', needs: ['Un mock répond : +5'] }];
    render(<ContributionView viewModel={{ label, contribution: { title, outOf, compared: null, needs: null, moves } }} />);
    const list = screen.getByRole('list', { name: '[ui.contribution.moves]', hidden: true });
    expect([list.textContent, list.closest('details')?.open]).toEqual(['2026-12-28 · Foundry ou Microcks +5 → +10Un mock répond : +5', false]);
  });

  it('shows nothing when there is nothing to read', () => {
    const { container } = render(<ContributionView viewModel={{ label, contribution: null }} />);
    expect(container.textContent).toBe('');
  });
});
