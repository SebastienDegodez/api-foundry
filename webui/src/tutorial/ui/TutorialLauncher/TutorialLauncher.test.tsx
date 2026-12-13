import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { TutorialLauncher } from './TutorialLauncher';
import type { TutorialLauncherViewModel } from '../useTutorialLauncherViewModel/useTutorialLauncherViewModel';

const viewModel = (over: Partial<TutorialLauncherViewModel> = {}): TutorialLauncherViewModel => ({
  label: key => `[${key}]`, open: true,
  page: { id: 'page:audit', title: 'Tour of the Audit', summary: 'Its zones', steps: '4 steps' },
  journeys: [{ id: 'deliver', title: 'Deliver examples', summary: 'Generate, review, deliver', steps: '8 steps' }],
  onToggle: vi.fn(), onDismiss: vi.fn(), onChoose: vi.fn(), ...over
});

afterEach(cleanup);

describe('TutorialLauncher', () => {
  it('opens its menu from the button', () => {
    const vm = viewModel({ open: false });
    render(<TutorialLauncher viewModel={vm} />);
    const button = screen.getByRole('button', { name: '[ui.tutorial.start]' });
    expect(button.getAttribute('aria-expanded')).toBe('false');
    expect(screen.queryByText('Tour of the Audit')).toBeNull();
    fireEvent.click(button);
    expect(vm.onToggle).toHaveBeenCalledOnce();
  });

  it('offers the tour of the page, then the main journeys, and starts the one chosen', () => {
    const vm = viewModel();
    render(<TutorialLauncher viewModel={vm} />);
    expect(screen.getByRole('region', { name: '[ui.tutorial.menu.page]' }).textContent).toContain('Tour of the Audit');
    expect(screen.getByRole('region', { name: '[ui.tutorial.menu.journeys]' }).textContent).toContain('8 steps');
    fireEvent.click(screen.getByRole('button', { name: /Deliver examples/ }));
    expect(vm.onChoose).toHaveBeenCalledWith('deliver');
  });

  it('offers only the journeys on a screen without its own tour', () => {
    render(<TutorialLauncher viewModel={viewModel({ page: null })} />);
    expect(screen.queryByRole('region', { name: '[ui.tutorial.menu.page]' })).toBeNull();
  });

  it('closes its menu on Escape', () => {
    const vm = viewModel();
    render(<TutorialLauncher viewModel={vm} />);
    fireEvent.keyDown(document, { key: 'Escape' });
    expect(vm.onDismiss).toHaveBeenCalledOnce();
  });
});
