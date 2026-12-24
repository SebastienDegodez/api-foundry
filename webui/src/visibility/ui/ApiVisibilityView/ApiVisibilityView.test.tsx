import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiVisibilityViewModel } from '../useApiVisibilityViewModel/useApiVisibilityViewModel';
import { ApiVisibilityView } from './ApiVisibilityView';

const viewModel = (overrides: Partial<ApiVisibilityViewModel> = {}): ApiVisibilityViewModel => ({
  label: key => `[${key}]`,
  shown: true,
  level: 'internal',
  levelText: 'Visibilité : Interne',
  helpOpen: false,
  toggleHelp: vi.fn(),
  help: [
    { level: 'public', text: 'Publique : tout le monde', current: false },
    { level: 'internal', text: 'Interne : toute personne connectée', current: true },
    { level: 'private', text: 'Privée : la seule équipe propriétaire', current: false }
  ],
  journal: [],
  form: null,
  choose: vi.fn(),
  save: vi.fn(),
  ...overrides
});

const form = {
  chosen: 'internal' as const, canSave: false, busy: false, missingRight: null,
  options: [{ value: 'public' as const, label: 'Publique' }, { value: 'internal' as const, label: 'Interne' }, { value: 'private' as const, label: 'Privée' }]
};

afterEach(cleanup);

describe('ApiVisibilityView', () => {
  it('shows nothing until read', () => {
    const { container } = render(<ApiVisibilityView viewModel={viewModel({ shown: false })} />);
    expect(container.firstChild).toBeNull();
  });

  it('writes the level beside the ⓘ button, closed, which opens the help (AC-01)', () => {
    const toggleHelp = vi.fn();
    render(<ApiVisibilityView viewModel={viewModel({ toggleHelp })} />);
    expect(screen.getByText('Visibilité : Interne')).toBeTruthy();
    const help = screen.getByRole('button', { name: '[ui.visibility.help]' });
    expect(help.getAttribute('aria-expanded')).toBe('false');
    expect(screen.queryByRole('region', { name: '[ui.visibility.help]' })).toBeNull();
    fireEvent.click(help);
    expect(toggleHelp).toHaveBeenCalled();
  });

  it('opened, explains the three levels, the one in force marked, and why only an administrator makes it public', () => {
    render(<ApiVisibilityView viewModel={viewModel({ helpOpen: true, journal: ['Inès · 2026-12-20 · visibilité : interne → publique'] })} />);
    const help = screen.getByRole('region', { name: '[ui.visibility.help]' });
    expect(screen.getByRole('button', { name: '[ui.visibility.help]' }).getAttribute('aria-expanded')).toBe('true');
    expect(help.querySelector('[aria-current="true"]')?.textContent).toBe('Interne : toute personne connectée');
    expect(screen.getByText('[ui.visibility.help.publicAdmin]')).toBeTruthy();
    expect(screen.getByRole('list', { name: '[ui.visibility.journal]' }).textContent).toBe('Inès · 2026-12-20 · visibilité : interne → publique');
    expect(screen.queryByRole('combobox')).toBeNull();
  });

  it('gives the owner team the new level and « Changer la visibilité », enabled once another level is chosen (AC-02)', () => {
    const choose = vi.fn();
    const save = vi.fn();
    const { rerender } = render(<ApiVisibilityView viewModel={viewModel({ helpOpen: true, form, choose, save })} />);
    expect((screen.getByRole('button', { name: '[ui.visibility.change]' }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.change(screen.getByLabelText('[ui.visibility.choose]'), { target: { value: 'private' } });
    expect(choose).toHaveBeenCalledWith('private');
    rerender(<ApiVisibilityView viewModel={viewModel({ helpOpen: true, form: { ...form, chosen: 'private', canSave: true }, choose, save })} />);
    fireEvent.click(screen.getByRole('button', { name: '[ui.visibility.change]' }));
    expect(save).toHaveBeenCalled();
  });

  it('shows a member who does not manage the API the choice, disabled and described by the right missing (#876, AC-02)', () => {
    render(<ApiVisibilityView viewModel={viewModel({ helpOpen: true, form: { ...form, missingRight: 'Il vous manque « API : Gérer »' } })} />);
    const why = { description: 'Il vous manque « API : Gérer »' };
    expect((screen.getByRole('combobox', { name: '[ui.visibility.choose]', ...why }) as HTMLSelectElement).disabled).toBe(true);
    expect((screen.getByRole('button', { name: '[ui.visibility.change]', ...why }) as HTMLButtonElement).disabled).toBe(true);
  });
});
