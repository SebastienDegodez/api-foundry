import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { NavigationView } from './NavigationView';
import type { NavigationViewModel } from './useNavigationViewModel';

const viewModel = (grouped: boolean, onScreen = vi.fn()): NavigationViewModel => ({
  label: key => `[${key}]`,
  grouped,
  onScreen,
  links: null,
  onConnect: vi.fn(),
  home: { screen: 'overview', text: 'Overview', current: true, disabled: false, count: null },
  groups: grouped
    ? [{ key: 'build', heading: 'Build', entries: [{ screen: 'generate', text: 'Generate', current: false, disabled: false, count: null }] }]
    : [{ key: 'all', heading: null, entries: [{ screen: 'generate', text: 'Generate', current: false, disabled: false, count: null }] }]
});

afterEach(cleanup);

describe('NavigationView', () => {
  it('writes the Overview then the groups, the current screen marked', () => {
    const { container } = render(<NavigationView viewModel={viewModel(true)} />);
    expect(screen.getByRole('navigation', { name: '[ui.screens]' }).classList.contains('grouped')).toBe(true);
    expect(screen.getByRole('button', { name: 'Overview' }).getAttribute('aria-current')).toBe('page');
    expect(screen.getByRole('button', { name: 'Generate' }).getAttribute('aria-current')).toBeNull();
    expect(container.querySelector('section.group h2#group-build')?.textContent).toBe('Build');
  });

  it('writes one row of tabs without group headings inside a host page', () => {
    const { container } = render(<NavigationView viewModel={viewModel(false)} />);
    expect(container.querySelector('.group')).toBeNull();
    expect(screen.getAllByRole('button').map(button => button.textContent)).toEqual(['Overview', 'Generate']);
  });

  it('shows the figure beside an entry and does not open an entry that is disabled', () => {
    const onScreen = vi.fn();
    const model = viewModel(true, onScreen);
    model.groups = [{ key: 'build', heading: 'Build', entries: [{ screen: 'review', text: 'Review', current: false, disabled: true, count: 7 }] }];
    render(<NavigationView viewModel={model} />);
    const entry = screen.getByRole('button', { name: /Review/ });
    expect(entry.querySelector('.count')?.textContent).toBe('7');
    expect((entry as HTMLButtonElement).disabled).toBe(true);
    fireEvent.click(entry);
    expect(onScreen).not.toHaveBeenCalled();
  });

  it('opens the screen of the entry clicked', () => {
    const onScreen = vi.fn();
    render(<NavigationView viewModel={viewModel(true, onScreen)} />);
    fireEvent.click(screen.getByRole('button', { name: 'Generate' }));
    expect(onScreen).toHaveBeenCalledWith('generate');
  });

  it('standalone, shows the connections, and « Connect » of a space without Microcks opens its first launch', () => {
    const onConnect = vi.fn();
    const model = { ...viewModel(true), onConnect, links: { microcks: 'none', repository: 'acme/payments', forge: 'github', traffic: 'receiving' } };
    const { container } = render(<NavigationView viewModel={model} />);
    expect(container.querySelector('#connection-repository')?.textContent).toBe('✓ [ui.connections.repository]');
    expect(container.querySelector('#connection-traffic .live')).not.toBeNull();
    fireEvent.click(screen.getByRole('link', { name: '[ui.connections.connect]' }));
    expect(onConnect).toHaveBeenCalled();
  });
});
