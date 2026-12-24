import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiRecetteViewModel } from '../useApiRecetteViewModel/useApiRecetteViewModel';
import { ApiRecetteView } from './ApiRecetteView';

const address = 'https://recette.acme-payments.example/v2';
const form = { typed: '', canSave: false, canWithdraw: false, busy: false, missingRight: null };
const viewModel = (overrides: Partial<ApiRecetteViewModel> = {}): ApiRecetteViewModel => ({
  label: key => `[${key}]`,
  shown: true, address: null, none: 'aucune recette',
  command: [{ text: 'foundry call acme-payments … ' }, { text: '--target recette', kind: 'option' }],
  secret: [{ text: 'secret : ' }, { text: 'X_SECRET', kind: 'variable' }, { text: '.' }],
  lead: [{ text: 'avec ' }, { text: '--target recette', kind: 'option' }], journal: [], form: null, done: '',
  type: vi.fn(), save: vi.fn(), withdraw: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('ApiRecetteView', () => {
  it('shows nothing until read', () => {
    const { container } = render(<ApiRecetteView viewModel={viewModel({ shown: false })} />);
    expect(container.firstChild).toBeNull();
  });

  it('says that no recette is declared, without a command to copy, and gives a person who may not change it no form', () => {
    render(<ApiRecetteView viewModel={viewModel()} />);
    const card = screen.getByRole('region', { name: '[ui.recette.title]' });
    expect(card.textContent).toContain('aucune recette');
    expect(card.textContent).toContain('avec --target recette');
    expect(card.textContent).not.toContain('foundry call');
    expect(screen.queryByRole('textbox')).toBeNull();
    expect(screen.queryByRole('button')).toBeNull();
    expect(screen.queryByRole('list')).toBeNull();
  });

  it('shows the address, the command, the variable of the secret and the journal', () => {
    render(<ApiRecetteView viewModel={viewModel({ address, journal: [{ at: '2', line: 'same' }, { at: '1', line: 'same' }] })} />);
    expect(screen.getByText(address)).toBeTruthy();
    const card = screen.getByRole('region', { name: '[ui.recette.title]' });
    expect(screen.getByText(/^foundry call/, { selector: 'code' }).textContent).toBe('foundry call acme-payments … --target recette');
    expect(card.textContent).toContain('secret : X_SECRET.');
    expect(screen.getByText('X_SECRET', { selector: 'code' })).toBeTruthy();
    expect(card.textContent).not.toContain('aucune recette');
    expect(screen.getByRole('list', { name: '[ui.recette.journal]' }).children).toHaveLength(2);
  });

  it('gives the owner team the field, described, and sends what is typed', () => {
    const vm = viewModel({ form: { ...form, typed: address, canSave: true } });
    render(<ApiRecetteView viewModel={vm} />);
    const field = screen.getByRole('textbox', { name: '[ui.recette.address]', description: '[ui.recette.address.hint]' });
    fireEvent.change(field, { target: { value: 'https://x' } });
    expect(vm.type).toHaveBeenCalledWith('https://x');
    fireEvent.click(screen.getByRole('button', { name: '[ui.recette.save]' }));
    expect(vm.save).toHaveBeenCalledOnce();
    expect(screen.queryByRole('button', { name: '[ui.recette.withdraw]' })).toBeNull();
  });

  it('shows a member who does not manage the API the field and the actions, disabled and described by the right missing', () => {
    const missingRight = 'Il vous manque « API : Gérer »';
    render(<ApiRecetteView viewModel={viewModel({ address, form: { ...form, typed: address, missingRight } })} />);
    const described = [
      screen.getByRole('textbox', { name: '[ui.recette.address]', description: `[ui.recette.address.hint] ${missingRight}` }),
      screen.getByRole('button', { name: '[ui.recette.save]', description: missingRight }),
      screen.getByRole('button', { name: '[ui.recette.withdraw]', description: missingRight })
    ];
    expect(described.map(control => (control as HTMLInputElement | HTMLButtonElement).disabled)).toEqual([true, true, true]);
  });

  it('withdraws the address and leaves the focus in the field, the button leaving the page', () => {
    const vm = viewModel({ address, done: '[done]', form: { ...form, typed: address, canWithdraw: true } });
    render(<ApiRecetteView viewModel={vm} />);
    expect((screen.getByRole('button', { name: '[ui.recette.save]' }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.click(screen.getByRole('button', { name: '[ui.recette.withdraw]' }));
    expect(vm.withdraw).toHaveBeenCalledOnce();
    expect(document.activeElement).toBe(screen.getByRole('textbox'));
    expect(screen.getByRole('status').textContent).toBe('[done]');
  });
});
