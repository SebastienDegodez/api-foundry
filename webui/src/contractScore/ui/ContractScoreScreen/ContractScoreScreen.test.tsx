import { render, screen, waitFor } from '@testing-library/react';
import { expect, it, vi } from 'vitest';
import type { ContractScore, Scoring } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { ContractScoreScreen } from './ContractScoreScreen';

const labels = { 'ui.score.title': 'Points du contrat', 'ui.score.scored': 'Version {0}', 'ui.score.scoring.restart': 'Relancer', 'ui.score.scoring.failed': 'Pas à jour' };
const side = { earned: 1, possible: 2, percent: 50, status: 'basic' as const, limits: [], grace: null, families: [] };
const scoreOf = (version: string) => ({ version, scoredAt: '2026-12-27T10:00:00Z', agents: side, humans: side, improvements: null, moves: [] }) as unknown as ContractScore;

// Another replica, or a colleague, scored the contract meanwhile: the note goes, with the button that had the focus.
it('reads the points again once a scoring was asked again, and keeps the focus on their title', async () => {
  let scoring: Scoring = { version: '1.1', state: 'failed', canRestart: true };
  const contractScore = vi.fn().mockResolvedValueOnce(scoreOf('1.0')).mockResolvedValue(scoreOf('1.1'));
  const api = fakeFoundryApi({
    contractScore,
    scoring: async () => scoring,
    restartScoring: async () => {
      scoring = { version: '1.1', state: 'verified', canRestart: false };
    }
  });
  render(<ContractScoreScreen api={api} name="claims-api" labels={labels} />);
  const button = await screen.findByRole('button', { name: 'Relancer' });
  await screen.findByText(/Version 1.0/);
  button.focus();
  button.click();

  await screen.findByText('Version 1.1');
  expect(screen.queryByRole('status')).toBeNull();
  await waitFor(() => expect(document.activeElement).toBe(screen.getByRole('heading', { name: 'Points du contrat' })));
});
