import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { NavigationView } from './NavigationView';
import type { NavigationViewModel } from './useNavigationViewModel';

const viewModel = (inOneRow: boolean, onScreen = vi.fn()): NavigationViewModel => ({
  label: key => `[${key}]`,
  inOneRow,
  onScreen,
  links: null,
  onConnect: vi.fn(),
  entries: [
    { screen: 'overview', text: 'Overview', current: true, disabled: false, count: null },
    { screen: 'generate', text: 'Generate', current: false, disabled: false, count: null },
    { screen: 'review', text: 'Review', current: false, disabled: true, count: 7 }
  ]
});

afterEach(cleanup);

describe('NavigationView', () => {
  it.each([false, true])('writes the entries in their order, the current screen marked, what waits beside its name (in one row: %s)', inOneRow => {
    render(<NavigationView viewModel={viewModel(inOneRow)} />);
    const entries = within(screen.getByRole('navigation', { name: '[ui.screens]' })).getAllByRole('button');
    expect(entries.map(entry => [entry.textContent, entry.getAttribute('aria-current')])).toEqual([['Overview', 'page'], ['Generate', null], ['Review7', null]]);
  });

  it('does not open an entry that is disabled', () => {
    const onScreen = vi.fn();
    render(<NavigationView viewModel={viewModel(false, onScreen)} />);
    fireEvent.click(screen.getByRole('button', { name: /Review/ }));
    expect(onScreen).not.toHaveBeenCalled();
  });

  it('opens the screen of the entry clicked', () => {
    const onScreen = vi.fn();
    render(<NavigationView viewModel={viewModel(false, onScreen)} />);
    fireEvent.click(screen.getByRole('button', { name: 'Generate' }));
    expect(onScreen).toHaveBeenCalledWith('generate');
  });

  it('standalone, shows the connections, and « Connect » of a space without Microcks opens its first launch', () => {
    const onConnect = vi.fn();
    const model = { ...viewModel(false), onConnect, links: { microcks: 'none', repository: 'acme/payments', forge: 'github', traffic: 'receiving' } };
    const { container } = render(<NavigationView viewModel={model} />);
    expect(container.querySelector('#connection-repository')?.textContent).toBe('✓ [ui.connections.repository]');
    expect(container.querySelector('#connection-traffic .live')).not.toBeNull();
    fireEvent.click(screen.getByRole('link', { name: '[ui.connections.connect]' }));
    expect(onConnect).toHaveBeenCalled();
  });
});
