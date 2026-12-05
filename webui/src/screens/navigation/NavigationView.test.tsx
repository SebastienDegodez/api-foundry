import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { NavigationView } from './NavigationView';
import type { NavigationViewModel } from './useNavigationViewModel';

const viewModel = (grouped: boolean, onScreen = vi.fn()): NavigationViewModel => ({
  label: key => `[${key}]`,
  grouped,
  onScreen,
  home: { screen: 'overview', text: 'Overview', current: true },
  groups: grouped
    ? [{ key: 'build', heading: 'Build', entries: [{ screen: 'generate', text: 'Generate', current: false }] }]
    : [{ key: 'all', heading: null, entries: [{ screen: 'generate', text: 'Generate', current: false }] }]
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

  it('opens the screen of the entry clicked', () => {
    const onScreen = vi.fn();
    render(<NavigationView viewModel={viewModel(true, onScreen)} />);
    fireEvent.click(screen.getByRole('button', { name: 'Generate' }));
    expect(onScreen).toHaveBeenCalledWith('generate');
  });
});
