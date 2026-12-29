// The tab « Agent » of the page of an API: there when an agent serves it, or its team has a card to correct, and only then.
import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { ApiAgentCard } from '../../shared/kernel/foundry';
import { anApiPage, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { CatalogueWithChanges } from './CatalogueWithChanges';

afterEach(cleanup);

const labels = { 'ui.api.tab.operations': 'Opérations', 'ui.api.tab.agent': 'Agent', 'ui.api.tab.examples': 'Exemples', 'ui.api.tabs': 'Onglets de {0}' };
const served: ApiAgentCard = {
  owner: { kind: 'team', teams: ['sinistres-team'] }, refused: null,
  card: { name: 'Agent sinistres', description: '', version: '1.0.0', skills: [], addresses: [], authentication: [], changedAt: null }
};

const open = async (apiAgentCard: () => Promise<ApiAgentCard>, page: 'operations' | 'agent' = 'operations') => {
  const api = fakeFoundryApi({ apiPage: async name => anApiPage({ name }), apiAgentCard });
  render(<CatalogueWithChanges api={api} labels={labels} onRefusal={refusal => { throw new Error(refusal?.reason); }} opening={{ page, name: 'claims', operation: null }} />);
  await act(async () => undefined);
};

describe('the tab « Agent »', () => {
  it('opens the card of the agent that serves the API', async () => {
    await open(async () => served);
    expect(screen.getAllByRole('tab').slice(0, 3).map(tab => tab.textContent)).toEqual(['Opérations', 'Agent', 'Exemples']);
    fireEvent.click(screen.getByRole('tab', { name: 'Agent' }));
    expect(screen.getByRole('article', { name: 'Agent sinistres' })).toBeTruthy();
  });

  it('is the one a skill found by the search opens, or the operations once the agent is gone', async () => {
    await open(async () => served, 'agent');
    expect(screen.getByRole('tab', { name: 'Agent', selected: true })).toBeTruthy();
    expect(screen.getByRole('article', { name: 'Agent sinistres' })).toBeTruthy();
    cleanup();
    await open(async () => ({ ...served, card: null }), 'agent');
    expect(screen.getByRole('tab', { name: 'Opérations', selected: true })).toBeTruthy();
  });

  it('is not there for an API without agent, nor when its card cannot be read, and the page stays', async () => {
    await open(async () => ({ ...served, card: null }));
    expect(screen.queryByRole('tab', { name: 'Agent' })).toBeNull();
    cleanup();
    await open(async () => { throw new Error('down'); });
    expect(screen.queryByRole('tab', { name: 'Agent' })).toBeNull();
    expect(screen.getByRole('tab', { name: 'Opérations' })).toBeTruthy();
  });
});
