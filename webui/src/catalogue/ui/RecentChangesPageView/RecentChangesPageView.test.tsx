import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RecentChangesPageView } from './RecentChangesPageView';
import type { RecentChangesViewModel } from '../useRecentChangesViewModel/useRecentChangesViewModel';

afterEach(cleanup);

const viewModel = (overrides: Partial<RecentChangesViewModel> = {}): RecentChangesViewModel => ({
  title: 'Changements', panel: 'Changements récents', divergences: null, empty: null, openChanges: () => {},
  lines: [{ key: '0 acme-payments 3.0.0', api: 'acme-payments', text: 'acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09', breaking: true, verdict: 'cassant', said: null }],
  ...overrides
});

describe('RecentChangesPageView', () => {
  it('titles the page « Changements », then lists the recent changes, each opening the « Changements » page of its API', () => {
    const openChanges = vi.fn();
    const { container } = render(<RecentChangesPageView viewModel={viewModel({ openChanges })} />);
    expect(screen.getByRole('heading', { level: 2 }).textContent).toBe('Changements');
    expect(screen.getByRole('region', { name: 'Changements' })).not.toBeNull();
    expect(container.querySelector('#recent-changes h3')?.textContent).toBe('Changements récents');
    fireEvent.click(screen.getByRole('button', { name: 'acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09' }));
    expect(openChanges).toHaveBeenCalledWith('acme-payments');
  });

  it('lists the recent divergences under the changes, each opening the « Changements » page of its API', () => {
    const openChanges = vi.fn();
    render(<RecentChangesPageView viewModel={viewModel({ openChanges, divergences: [{ key: '0 acme-orders', api: 'acme-orders', text: 'acme-orders · GET /orders/{id}', verdict: 'écart' }] })} />);
    fireEvent.click(screen.getByRole('button', { name: 'acme-orders · GET /orders/{id}' }));
    expect(openChanges).toHaveBeenCalledWith('acme-orders');
  });

  it('says so when Foundry kept no comparison', () => {
    const { container } = render(<RecentChangesPageView viewModel={viewModel({ lines: [], empty: 'Aucune version proposée.' })} />);
    expect(container.querySelector('#recent-changes .none')?.textContent).toBe('Aucune version proposée.');
  });
});
