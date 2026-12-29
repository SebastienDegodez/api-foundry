// The tab « Guides » of the page of an API: there when its team wrote some, and only then.
import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { ApiGuides } from '../../shared/kernel/foundry';
import { anApiPage, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { CatalogueWithChanges } from './CatalogueWithChanges';

afterEach(cleanup);

const labels = { 'ui.api.tab.operations': 'Opérations', 'ui.api.tab.guides': 'Guides', 'ui.api.tab.examples': 'Exemples', 'ui.api.tabs': 'Onglets de {0}' };
const owner = { kind: 'team' as const, teams: ['payments-team'] };
const written: ApiGuides = { owner, guides: [{ name: '01.md', title: 'Premier remboursement', changedAt: null }], leftOut: null, sharedWithPrivate: false };

const open = async (apiGuides: () => Promise<ApiGuides>) => {
  const api = fakeFoundryApi({
    apiPage: async name => anApiPage({ name }), apiGuides, apiGuide: async (_name, guide) => ({ owner, name: guide, title: 'Premier remboursement', changedAt: null, text: '# Premier remboursement' })
  });
  render(<CatalogueWithChanges api={api} labels={labels} onRefusal={refusal => { throw new Error(refusal?.reason); }} opening={{ name: 'acme-payments', operation: null }} />);
  await act(async () => undefined);
};

describe('the tab « Guides »', () => {
  it('opens the guides of the team, second after « Opérations »', async () => {
    await open(async () => written);
    expect(screen.getAllByRole('tab').slice(0, 3).map(tab => tab.textContent)).toEqual(['Opérations', 'Guides', 'Exemples']);
    fireEvent.click(screen.getByRole('tab', { name: 'Guides' }));
    expect(await screen.findByRole('heading', { name: 'Premier remboursement', level: 3 })).toBeTruthy();
  });

  it('is not there for an API without guide, nor when they cannot be read, and the page stays', async () => {
    await open(async () => ({ ...written, guides: [] }));
    expect(screen.queryByRole('tab', { name: 'Guides' })).toBeNull();
    cleanup();
    await open(async () => { throw new Error('down'); });
    expect(screen.queryByRole('tab', { name: 'Guides' })).toBeNull();
    expect(screen.getByRole('tab', { name: 'Opérations' })).toBeTruthy();
  });
});
